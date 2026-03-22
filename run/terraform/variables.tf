variable "cluster_name" {
  description = "Name of the local Kind cluster"
  type        = string
  default     = "picpay-platform"
}

variable "kubeconfig_path" {
  description = "Path where Kind writes kubeconfig"
  type        = string
  default     = "~/.kube/picpay-kind-config"
}

variable "registry_name" {
  description = "Docker container name for local registry"
  type        = string
  default     = "kind-registry"
}

variable "registry_port" {
  description = "Host port used by the local Docker registry"
  type        = number
  default     = 5001
}

variable "kind_node_image" {
  description = "KinD node image (pin to avoid mismatch between Kind CLI and cluster; see https://github.com/kubernetes-sigs/kind/releases)"
  type        = string
  default     = "kindest/node:v1.31.2"
}

variable "kind_worker_count" {
  description = "Number of worker nodes (0 = single-node cluster; use on Docker Desktop with limited RAM)"
  type        = number
  default     = 1

  validation {
    condition     = var.kind_worker_count >= 0 && var.kind_worker_count <= 5
    error_message = "kind_worker_count must be between 0 and 5."
  }
}

variable "kind_enable_registry_mirror" {
  description = "Inject containerd registry mirror for localhost:registry_port (disable with false to debug kubeadm/containerd issues)"
  type        = bool
  default     = true
}

variable "argocd_chart_version" {
  description = "Argo CD Helm chart version"
  type        = string
  default     = "7.7.16"
}

variable "kube_prometheus_stack_chart_version" {
  description = "kube-prometheus-stack Helm chart version"
  type        = string
  default     = "65.8.1"
}

variable "grafana_chart_version" {
  description = "Grafana Helm chart version"
  type        = string
  default     = "8.6.4"
}

variable "argocd_admin_password" {
  description = "Initial Argo CD admin password (BCrypt hash recommended in real environments)"
  type        = string
  default     = "admin123"
  sensitive   = true
}

variable "grafana_admin_password" {
  description = "Grafana admin password"
  type        = string
  default     = "grafana123"
  sensitive   = true
}
