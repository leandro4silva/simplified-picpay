# PicPaySimplificado Platform Project

Production-oriented portfolio project built on top of an existing .NET 10 API, now extended with:

- Terraform-based local platform provisioning
- Kind local Kubernetes cluster
- Local Docker registry
- Argo CD GitOps
- Prometheus + Grafana observability
- OpenTelemetry (metrics + traces) and health checks

## Project structure

```text
PicPaySimplificado/
├── run/
│  ├── terraform/
│  │  ├── main.tf
│  │  ├── variables.tf
│  │  ├── outputs.tf
│  │  └── helm-values/
│  ├── gitops/
│  │  ├── apps/
│  │  │  └── picpay-service/
│  │  │     ├── base/
│  │  │     └── overlays/
│  │  │        ├── dev/
│  │  │        └── prod/
│  │  └── monitoring/
│  └── scripts/
│     └── bootstrap.sh
├── src/
├── Makefile
└── README.md
```

## Prerequisites

- Docker
- `kubectl`
- `kind`
- Terraform >= 1.7
- Helm 3
- GNU Make
- .NET SDK 10

## API observability features

The API now includes:

- `/health/live` and `/health/ready`
- `/metrics` (Prometheus scraping endpoint)
- OpenTelemetry instrumentation:
  - ASP.NET Core
  - HttpClient
  - EF Core
  - Runtime + Process metrics
- Structured JSON logging

## API error responses

Errors from controllers (exceptions and invalid model state) return a single JSON object:

```json
{ "mensagem": "Transferência não autorizada pelo serviço externo." }
```

HTTP status codes are unchanged (e.g. **400** for binding/validation, **422** for business/domain validation, **404**, **409**, **500**). Health endpoints are not wrapped in this format.

## Quick start

### 1) Full bootstrap

Run these from the **repository root** (`PicPaySimplificado/`), where the `Makefile` lives — not from `run/terraform`.

```bash
cd PicPaySimplificado   # if you are elsewhere
export TF_VAR_kind_worker_count=0   # optional: single-node Kind (less RAM)
make bootstrap
```

From `run/terraform` you can instead run: `make -f ../../Makefile bootstrap`.

**`kubectl` must use the Kind kubeconfig.** If you see validation errors pointing at `http://localhost:8080`, your shell is still using the default `~/.kube/config`. Either run `kubectl` via the Makefile targets (they set `KUBECONFIG`) or:

```bash
export KUBECONFIG="$HOME/.kube/picpay-kind-config"   # same default as Terraform
kubectl get nodes
```

`bootstrap` sets this path automatically (it avoids `terraform output kubeconfig_path` because partial applies with **`-target`** often do not persist that output in state).

This runs:

1. Terraform init
2. Kind + local registry provisioning
3. Argo CD installation
4. Prometheus + Grafana installation
5. API image build/push to local registry
6. GitOps manifests apply

**Postgres no cluster:** use o Secret (`ConnectionStrings__DefaultConnection`). O arquivo local `src/PicPaySimplificado.Api/secret.json` é só para desenvolvimento na máquina; ele era carregado **depois** das env vars e acabava apontando para `localhost` dentro do pod. O `Program.cs` chama `AddEnvironmentVariables()` por último para o Kubernetes ganhar precedência, e `secret.json` **não entra** no `publish`/imagem Docker (`.dockerignore` + `CopyToPublishDirectory=Never`).

### 2) Step-by-step

```bash
make create-cluster
make deploy-argo
make deploy-monitoring
make push-image
make deploy-app
make deploy-monitoring-manifests
```

### 3) Start over (destroy everything and rebuild)

From `PicPaySimplificado/`:

```bash
make teardown    # same as: make reset — terraform destroy + Kind/registry cleanup
make bootstrap
```

If `terraform destroy` fails (e.g. cluster already removed outside Terraform), try `kind delete cluster --name picpay-platform`, remove the `kind-registry` container, then run `make teardown` or `cd run/terraform && terraform destroy` again.

## Accessing Argo CD and Grafana

### Argo CD

```bash
make port-forward-argo
```

- URL: [http://localhost:8081](http://localhost:8081)
- User: `admin`
- Password: configured in Terraform variable `argocd_admin_password`

### Grafana

```bash
make port-forward-grafana
```

- URL: [http://localhost:3000](http://localhost:3000)
- User: `admin`
- Password: configured in Terraform variable `grafana_admin_password`

### PicPay API and Swagger

The dev overlay enables Swagger (`Development` + `Swagger__Enabled`). The Deployment image is **`localhost:5001/picpay-service:dev`** so Kind’s **containerd registry mirror** (configured in Terraform) can pull from your local registry.

**`make bootstrap` does not open port 5080 on the host.** The Service is `ClusterIP`; you must run port-forward in **another terminal** while you use the browser:

```bash
export KUBECONFIG="$HOME/.kube/picpay-kind-config"   # if needed
make port-forward-api
```

Then open:

- **Swagger UI:** [http://localhost:5080/swagger](http://localhost:5080/swagger)
- **OpenAPI JSON:** [http://localhost:5080/swagger/v1/swagger.json](http://localhost:5080/swagger/v1/swagger.json)

After changing the dev ConfigMap, re-apply and restart pods:

```bash
kubectl apply -k run/gitops/apps/picpay-service/overlays/dev
kubectl -n apps rollout restart deployment/picpay-service
```

## GitOps flow

- App manifests live under `run/gitops/apps/picpay-service`.
- `base` contains deployment/service/ingress/config/secret.
- `overlays/dev` and `overlays/prod` customize replicas/resources/tags.
- Argo CD Application manifests are included for both dev and prod.

## Security considerations

- Container runs as non-root user.
- Pod/container security context set (no privilege escalation, capabilities dropped).
- Secrets are modeled as Kubernetes `Secret` objects (for local simulation only).
- Resource requests/limits and probes are configured.
- For real production:
  - Use external secret manager (Vault / GCP Secret Manager / AWS Secrets Manager)
  - Enforce NetworkPolicies and PodSecurity admission
  - Use TLS everywhere and private registries with auth
  - Use signed images and admission controls

## How to adapt this to GKE

1. Replace `kind` Terraform resources with GKE resources (`google_container_cluster`, `google_container_node_pool`).
2. Replace local registry with Artifact Registry.
3. Keep Argo CD via Helm (or use Google Config Sync, if preferred).
4. Use Managed Prometheus/Grafana or keep kube-prometheus-stack in-cluster.
5. Migrate secrets to GCP Secret Manager + CSI Driver.
6. Add workload identity, IAM least-privilege, and ingress with managed certificates.

## Useful commands

```bash
make terraform-init
make create-cluster
make deploy-argo
make deploy-monitoring
make deploy-app
make destroy
make docker-prune-builder   # só quando o build Docker quebrar (ver abaixo)
```

## Troubleshooting Docker build (`parent snapshot ... does not exist`)

Esse erro vem do **BuildKit** quando o **cache de build** fica inconsistente (atualização do Docker Desktop, WSL2, disco cheio, etc.). **Não é problema do Dockerfile.**

O `bootstrap.sh` tenta **detectar** essa mensagem, rodar `docker builder prune -af` e **repetir o build uma vez** automaticamente. Se ainda falhar, siga os passos abaixo.

1. Limpar o cache do builder e tentar de novo:

   ```bash
   docker builder prune -af
   make bootstrap
   ```

   Ou em um comando: `PICPAY_DOCKER_BUILD_CLEAN=1 make bootstrap`

2. Se ainda falhar, build **sem cache** de camadas:

   ```bash
   PICPAY_DOCKER_BUILD_NO_CACHE=1 make bootstrap
   ```

   Ou: `make build-image-nocache && docker push localhost:5001/picpay-service:dev` e depois aplique os manifests.

3. Último recurso: reiniciar o **Docker Desktop** e repetir o passo 1.

## Troubleshooting Kind (e.g. `kubeadm init` exit status 1)

If cluster creation hangs and fails with `failed to init node with kubeadm`:

1. **Inspect the control-plane** (real error is usually here):

   ```bash
   docker logs picpay-platform-control-plane 2>&1 | tail -80
   ```

   Or export full diagnostics: `kind export logs --name picpay-platform` (if `kind` CLI sees the cluster).

2. **Clean up a failed/partial cluster** before re-running Terraform:

   ```bash
   kind delete cluster --name picpay-platform
   docker rm -f kind-registry 2>/dev/null || true
   cd run/terraform && terraform destroy -auto-approve
   ```

3. **Docker Desktop (Windows/macOS)**:
   - Allocate at least **4 GB RAM** (Settings → Resources).
   - Prefer **WSL2 backend** on Windows.
   - Ensure no VPN/firewall is blocking local Docker networking.

4. **Reduce load** (single-node cluster, no worker):

   ```bash
   export TF_VAR_kind_worker_count=0
   make create-cluster
   ```

5. **Disable the registry mirror** (isolates containerd patch issues):

   ```bash
   export TF_VAR_kind_enable_registry_mirror=false
   make create-cluster
   ```

6. **Align node image with your `kind` version** if you still see image/runtime errors:

   ```bash
   kind version
   # Pick a matching kindest/node tag from the Kind release notes, then:
   export TF_VAR_kind_node_image=kindest/node:v1.XX.Y
   ```

### API pod `CrashLoopBackOff` / exit code **139**

**139 = 128 + 11 (SIGSEGV)** — the .NET process crashed inside the container. This is **not** caused by missing Ingress or a gateway; the app never stays up long enough to serve HTTP.

Typical causes addressed in this repo:

- **Seccomp `RuntimeDefault`** on the pod (removed): can block syscalls the CLR needs on Kind/containerd.
- **`OpenTelemetry.Instrumentation.Process` (beta)** / `AddProcessInstrumentation()` (removed): heavy `/proc` usage has triggered native crashes in restricted containers.
- **OpenTelemetry** on Kind/Docker Desktop: the dev overlay sets **`PICPAY_OBSERVABILITY_DISABLED=true`** (and `Observability__Disabled`) so OTEL **assemblies are not loaded** (code lives in `OpenTelemetryBootstrap.cs`, only called when enabled). Remove or set `false` when you want metrics/traces again outside Kind.
- **Low memory** (dev overlay uses **1Gi** limit / **512Mi** request).
- **JIT + W^X** in some kernels/containerd setups: dev ConfigMap sets **`DOTNET_EnableWriteXorExecute=0`** (mitigação comum para SIGSEGV no runtime em container).
- **OpenSSL / Npgsql**: connection string no Secret usa **`SSL Mode=Disable`** para Postgres interno ao cluster (evita handshake TLS desnecessário).
- **Diagnóstico**: defina **`PICPAY_SKIP_DATABASE_MIGRATE=true`** no ConfigMap para ver se o pod sobe sem tocar no banco (se subir, o problema está em **Migrate**/conexão). O Deployment usa **`startupProbe`** porque as migrations rodam **antes** de `app.Run()` (Kestrel ainda não escuta nesse intervalo).
- **`Last State: Completed`, exit 0** no `describe` do pod: costuma ser **`StopApplication()`** após erro tratado (não é sucesso). O código agora usa **`Environment.Exit(1)`** em falha de migration e grava em **`Console.Error`** para aparecer em `kubectl logs`.

If it still happens, check logs:

```bash
kubectl -n apps logs deploy/picpay-service --previous
```

A **gateway / Ingress** only routes traffic **after** the pod is healthy; it does not fix process crashes.
