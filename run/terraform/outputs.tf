output "cluster_name" {
  description = "Kind cluster name"
  value       = kind_cluster.platform.name
}

output "kubeconfig_path" {
  description = "Kubeconfig path for kubectl access"
  value       = pathexpand(var.kubeconfig_path)
}

output "local_registry" {
  description = "Local Docker registry endpoint"
  value       = "localhost:${var.registry_port}"
}

output "argocd_namespace" {
  description = "Argo CD namespace"
  value       = kubernetes_namespace.argocd.metadata[0].name
}

output "monitoring_namespace" {
  description = "Monitoring namespace"
  value       = kubernetes_namespace.monitoring.metadata[0].name
}
