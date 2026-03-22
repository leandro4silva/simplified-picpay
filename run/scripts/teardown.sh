#!/usr/bin/env bash
# Destroys all local platform resources (Kind, registry, Helm releases, etc.).
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
TF_DIR="${ROOT_DIR}/run/terraform"
CLUSTER_NAME="${TF_VAR_cluster_name:-picpay-platform}"
REGISTRY_NAME="${TF_VAR_registry_name:-kind-registry}"

echo "[teardown] Terraform destroy (full stack)..."
cd "${TF_DIR}"
terraform init -input=false
terraform destroy -auto-approve

echo "[teardown] Best-effort cleanup (orphan containers / Kind CLI)..."
kind delete cluster --name "${CLUSTER_NAME}" 2>/dev/null || true
docker rm -f "${REGISTRY_NAME}" 2>/dev/null || true

echo ""
echo "[teardown] Concluído. Para subir de novo: make bootstrap (na raiz PicPaySimplificado/)"
