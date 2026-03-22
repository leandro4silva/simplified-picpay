#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
TF_DIR="${ROOT_DIR}/run/terraform"

echo "[1/6] Initializing Terraform..."
cd "${TF_DIR}"
terraform init

echo "[2/6] Provisioning Kind cluster + local registry..."
terraform apply -auto-approve \
  -target=docker_container.registry \
  -target=kind_cluster.platform \
  -target=null_resource.connect_registry_to_kind_network

echo "[3/6] Installing Argo CD..."
terraform apply -auto-approve -target=helm_release.argocd

echo "[4/6] Installing Prometheus and Grafana..."
terraform apply -auto-approve -target=helm_release.kube_prometheus_stack -target=helm_release.grafana

echo "[5/6] Building and pushing API image to local registry..."
cd "${ROOT_DIR}"
if [[ "${PICPAY_DOCKER_BUILD_CLEAN:-}" == "1" ]]; then
  echo "PICPAY_DOCKER_BUILD_CLEAN=1: docker builder prune -af"
  docker builder prune -af
fi
BUILD_ARGS=()
if [[ "${PICPAY_DOCKER_BUILD_NO_CACHE:-}" == "1" ]]; then
  BUILD_ARGS+=(--no-cache)
  echo "PICPAY_DOCKER_BUILD_NO_CACHE=1: building without layer cache"
fi

DOCKER_BUILD_LOG="${TMPDIR:-/tmp}/picpay-docker-build-$$.log"
do_docker_build() {
  docker build "${BUILD_ARGS[@]}" -t localhost:5001/picpay-service:dev -f src/PicPaySimplificado.Api/Dockerfile . 2>&1 | tee "${DOCKER_BUILD_LOG}"
  return "${PIPESTATUS[0]}"
}

if ! do_docker_build; then
  if grep -qE 'parent snapshot|does not exist: not found' "${DOCKER_BUILD_LOG}" 2>/dev/null; then
    echo ""
    echo "BuildKit: cache/snapshot inconsistente. Executando 'docker builder prune -af' e repetindo o build uma vez..."
    docker builder prune -af
    if ! do_docker_build; then
      echo ""
      echo "Build falhou novamente. Tente: PICPAY_DOCKER_BUILD_NO_CACHE=1 make bootstrap"
      rm -f "${DOCKER_BUILD_LOG}"
      exit 1
    fi
  else
    rm -f "${DOCKER_BUILD_LOG}"
    exit 1
  fi
fi
rm -f "${DOCKER_BUILD_LOG}"

docker push localhost:5001/picpay-service:dev

echo "[6/6] Applying app and monitoring manifests..."
if [[ -n "${TF_VAR_kubeconfig_path:-}" ]]; then
  export KUBECONFIG="${TF_VAR_kubeconfig_path/#\~/${HOME}}"
else
  export KUBECONFIG="${HOME}/.kube/picpay-kind-config"
fi
cd "${ROOT_DIR}"
kubectl apply -f run/gitops/apps/picpay-service/argocd-application-dev.yaml
kubectl apply -k run/gitops/apps/picpay-service/overlays/dev
kubectl apply -k run/gitops/monitoring

echo ""
echo "Waiting for Postgres and API (dev)..."
kubectl rollout status deployment/postgres -n apps --timeout=180s
if ! kubectl rollout status deployment/picpay-service -n apps --timeout=400s; then
  echo ""
  echo "picpay-service rollout failed. Debug:"
  kubectl -n apps get pods -l app=picpay-service -o wide || true
  kubectl -n apps describe pod -l app=picpay-service 2>/dev/null | tail -60 || true
  exit 1
fi

echo ""
echo "Bootstrap completed."
echo "Use this cluster with: export KUBECONFIG=\"${KUBECONFIG}\""
echo ""
echo "API + Swagger (dev): open a SECOND terminal and run:"
echo "  make port-forward-api"
echo "Then in the browser: http://localhost:5080/swagger"
echo "(Port-forward is required — the Service is ClusterIP; Kind has no Ingress NGINX by default.)"
echo ""
echo "Argo CD UI: kubectl -n argocd port-forward svc/argocd-server 8081:80"
echo "Grafana UI: kubectl -n monitoring port-forward svc/grafana 3000:80"
