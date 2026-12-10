# ABMGS Kubernetes 배포 가이드 (Oracle ARM64 kubeadm 3노드 기준)

현재 클러스터 구성(`richardjeon` control-plane, `pdsjeon` / `snowynight` worker, `linux/arm64`) 및 **외부 VPS에 별도 설치된 PostgreSQL / Redis** 환경을 기준으로 작성되었습니다.

---

## 0. 배포 전 필수: 현재 클러스터 `kube-flannel` 오류 복구

`kubectl get pods -A` 확인 결과, 현재 3개 노드 모두 `br_netfilter` 커널 모듈이 로드되지 않아 `kube-flannel`이 `CrashLoopBackOff` 상태이고 `coredns`가 `ContainerCreating`에 머물러 있습니다.

```text
Failed to check br_netfilter: stat /proc/sys/net/bridge/bridge-nf-call-iptables: no such file or directory
```

**3개 VPS 노드(`richardjeon`, `pdsjeon`, `snowynight`) 모두**에서 아래 명령을 실행해 주세요.

```bash
cat <<EOF | sudo tee /etc/modules-load.d/k8s.conf
overlay
br_netfilter
EOF

sudo modprobe overlay
sudo modprobe br_netfilter

cat <<EOF | sudo tee /etc/sysctl.d/k8s.conf
net.bridge.bridge-nf-call-iptables  = 1
net.bridge.bridge-nf-call-ip6tables = 1
net.ipv4.ip_forward                 = 1
EOF

sudo sysctl --system
```

적용 후 로컬에서 아래 명령으로 `kube-flannel`과 `coredns`가 모두 `Running (1/1)`인지 확인하세요.

```bash
kubectl get pods -n kube-flannel
kubectl get pods -n kube-system
```

> 또한 Oracle Cloud VPS 방화벽(OS `iptables`/`ufw` 및 OCI Security List)에서 노드 간 Flannel VXLAN(`UDP 8472`), 외부 접근용 NodePort(`TCP 30080`), 그리고 워커 노드 -> 외부 Postgres(`5432`) / Redis(`6379`) 트래픽이 허용되어 있어야 합니다.

---

## 1. Secret 설정 (외부 PostgreSQL / Redis / JWT)

```bash
cp k8s/01-secret.example.yaml k8s/01-secret.yaml
```

`k8s/01-secret.yaml`을 열어 외부 VPS의 PostgreSQL / Redis 접속 문자열과 JWT `SecretKey`를 입력합니다. (`k8s/01-secret.yaml`은 `.gitignore`에 포함되어 커밋되지 않습니다.)

- 외부 Redis가 자체 서명 TLS 인증서를 사용하는 경우 `k8s/00-namespace-config.yaml`의 `REDIS_ALLOW_INVALID_CERT`를 `"true"`로 설정하세요.
- 로컬 `AppHost` 개발 환경과 동일한 Redis 인스턴스를 공유하는 경우, 기본 설정(`ORLEANS_CLUSTER_ID: "SyncnetPlatformCluster-k8s"`)으로 멤버십이 격리됩니다.

---

## 2. 빌드 및 배포 실행

### A. 레지스트리 사용 시 (예: Docker Hub 또는 자체 레지스트리)
```bash
export REGISTRY="<your-registry-or-dockerhub-id>"
export TAG="v1.0.0"   # 생략 시 현재 git short SHA 사용

./k8s/deploy.sh
```

### B. 레지스트리 없이 워커 노드에 직접 이미지 적재 시
`REGISTRY`를 지정하지 않으면 로컬에 `abmgs-silo:<TAG>`, `abmgs-front:<TAG>` (`linux/arm64`) 이미지를 빌드합니다. 각 워커 노드(`pdsjeon`, `snowynight`)의 `containerd`에 이미지를 가져온 뒤 `--skip-build`로 배포하세요.

```bash
# 1) 로컬에서 이미지 빌드
TAG=v1.0.0 docker buildx build --platform linux/arm64 -f Source/Silo/Dockerfile -t abmgs-silo:v1.0.0 --load Source
TAG=v1.0.0 docker buildx build --platform linux/arm64 -f Source/Front/Dockerfile -t abmgs-front:v1.0.0 --load Source

# 2) 각 워커 노드(pdsjeon, snowynight)로 전송 후 containerd(k8s.io 네임스페이스)에 임포트
docker save abmgs-silo:v1.0.0 abmgs-front:v1.0.0 | ssh <USER>@<WORKER_IP> "sudo ctr -n k8s.io images import -"

# 3) 매니페스트 적용
TAG=v1.0.0 ./k8s/deploy.sh --skip-build
```

### 주요 옵션
- `./k8s/deploy.sh --dry-run`: 빌드/적용 없이 매니페스트 문법만 검증
- `./k8s/deploy.sh --skip-build`: 이미지 빌드를 건너뛰고 매니페스트만 재적용
- `./k8s/deploy.sh --with-ingress`: 추후 `ingress-nginx` 설치 후 `k8s/optional/30-ingress.yaml` 함께 적용

---

## 3. 동작 확인

```bash
# Pod / Service 상태 확인
kubectl get pods,svc -n abmgs -o wide

# Front 헬스체크 (NodePort 30080)
curl http://<VPS_PUBLIC_OR_INTERNAL_IP>:30080/api/healthy

# Silo / Front 로그 확인
kubectl logs -n abmgs -l app=silo --tail=100 -f
kubectl logs -n abmgs -l app=front --tail=100 -f
```
