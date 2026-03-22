SHELL := /bin/bash
TF_DIR := run/terraform
APP_DIR := run/gitops/apps/picpay-service
MON_DIR := run/gitops/monitoring
REGISTRY := localhost:5001
IMAGE := $(REGISTRY)/picpay-service
export KUBECONFIG ?= $(HOME)/.kube/picpay-kind-config

.PHONY: terraform-init create-cluster deploy-argo deploy-monitoring build-image push-image build-image-nocache docker-prune-builder deploy-app deploy-monitoring-manifests port-forward-argo port-forward-grafana port-forward-api bootstrap destroy teardown reset

terraform-init:
	cd $(TF_DIR) && terraform init

create-cluster: terraform-init
	cd $(TF_DIR) && terraform apply -auto-approve \
		-target=docker_container.registry \
		-target=kind_cluster.platform \
		-target=null_resource.connect_registry_to_kind_network

deploy-argo: terraform-init
	cd $(TF_DIR) && terraform apply -auto-approve -target=helm_release.argocd

deploy-monitoring: terraform-init
	cd $(TF_DIR) && terraform apply -auto-approve -target=helm_release.kube_prometheus_stack -target=helm_release.grafana

build-image:
	docker build -t $(IMAGE):dev -f src/PicPaySimplificado.Api/Dockerfile .

# Quando o BuildKit falha com "parent snapshot ... does not exist" (cache corrompido no Docker Desktop).
docker-prune-builder:
	docker builder prune -af

build-image-nocache:
	docker build --no-cache -t $(IMAGE):dev -f src/PicPaySimplificado.Api/Dockerfile .

push-image: build-image
	docker push $(IMAGE):dev

deploy-app:
	kubectl apply -f $(APP_DIR)/argocd-application-dev.yaml
	kubectl apply -k $(APP_DIR)/overlays/dev

deploy-monitoring-manifests:
	kubectl apply -k $(MON_DIR)

port-forward-argo:
	kubectl -n argocd port-forward svc/argocd-server 8081:80

port-forward-grafana:
	kubectl -n monitoring port-forward svc/grafana 3000:80

port-forward-api:
	kubectl -n apps port-forward svc/picpay-service 5080:80

bootstrap:
	bash run/scripts/bootstrap.sh

destroy:
	cd $(TF_DIR) && terraform destroy -auto-approve

teardown reset:
	bash run/scripts/teardown.sh
