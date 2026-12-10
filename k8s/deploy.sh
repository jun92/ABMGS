#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"

NAMESPACE="${NAMESPACE:-abmgs}"
REGISTRY="${REGISTRY:-}"
TAG="${TAG:-$(git -C "${ROOT_DIR}" rev-parse --short HEAD 2>/dev/null || echo latest)}"
PLATFORM="${PLATFORM:-linux/arm64}"

if [[ -n "${REGISTRY}" ]]; then
  SILO_IMAGE="${REGISTRY%/}/abmgs-silo:${TAG}"
  FRONT_IMAGE="${REGISTRY%/}/abmgs-front:${TAG}"
else
  SILO_IMAGE="abmgs-silo:${TAG}"
  FRONT_IMAGE="abmgs-front:${TAG}"
fi

SKIP_BUILD=false
DRY_RUN=false
WITH_INGRESS=false

usage() {
  cat <<EOF
Usage: $(basename "$0") [options]

Options:
  --skip-build     Docker 빌드를 건너뛰고 K8s 매니페스트만 적용
  --dry-run        실제 클러스터에 반영하지 않고 kubectl --dry-run=client 검증만 실행
  --with-ingress   k8s/optional/30-ingress.yaml 도 함께 적용
  -h, --help       도움말 출력

Environment variables:
  REGISTRY    컨테이너 레지스트리 prefix (선택: 지정 시 --push, 미지정 시 로컬 --load)
  TAG         이미지 태그 (기본값: git short SHA)
  PLATFORM    빌드 타겟 플랫폼 (기본값: linux/arm64)
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --skip-build)   SKIP_BUILD=true; shift ;;
    --dry-run)      DRY_RUN=true; shift ;;
    --with-ingress) WITH_INGRESS=true; shift ;;
    -h|--help)      usage; exit 0 ;;
    *)              echo "Unknown option: $1" >&2; usage; exit 1 ;;
  esac
done

command -v kubectl >/dev/null 2>&1 || { echo "Error: kubectl not found" >&2; exit 1; }

# 1. 클러스터 CNI/DNS 상태 사전 점검
if [[ "${DRY_RUN}" == "false" ]]; then
  echo "[0/4] Checking cluster health..."
  UNHEALTHY_CNI=$(kubectl get pods -n kube-flannel --no-headers 2>/dev/null | awk '$2 != "1/1" {print $1 " (" $3 ")"}' || true)
  if [[ -n "${UNHEALTHY_CNI}" ]]; then
    echo "WARNING: kube-flannel Pod가 정상 상태가 아닙니다:" >&2
    echo "${UNHEALTHY_CNI}" >&2
    echo "Pod 네트워킹(Orleans 클러스터 통신 및 DNS)이 동작하려면 모든 노드에서 br_netfilter 설정이 필요합니다." >&2
    echo "자세한 해결 방법은 k8s/README.md 를 참고하세요." >&2
    exit 1
  fi
fi

# 2. Docker 이미지 빌드 (linux/arm64)
if [[ "${SKIP_BUILD}" == "false" && "${DRY_RUN}" == "false" ]]; then
  command -v docker >/dev/null 2>&1 || { echo "Error: docker not found" >&2; exit 1; }

  BUILD_OUTPUT_FLAG="--load"
  if [[ -n "${REGISTRY}" ]]; then
    BUILD_OUTPUT_FLAG="--push"
  fi

  echo "[1/4] Building ${SILO_IMAGE} (${PLATFORM}, ${BUILD_OUTPUT_FLAG})..."
  docker buildx build \
    --platform "${PLATFORM}" \
    -f "${ROOT_DIR}/Source/Silo/Dockerfile" \
    -t "${SILO_IMAGE}" \
    "${BUILD_OUTPUT_FLAG}" \
    "${ROOT_DIR}/Source"

  echo "[2/4] Building ${FRONT_IMAGE} (${PLATFORM}, ${BUILD_OUTPUT_FLAG})..."
  docker buildx build \
    --platform "${PLATFORM}" \
    -f "${ROOT_DIR}/Source/Front/Dockerfile" \
    -t "${FRONT_IMAGE}" \
    "${BUILD_OUTPUT_FLAG}" \
    "${ROOT_DIR}/Source"
else
  echo "[1-2/4] Skipping Docker build (SILO=${SILO_IMAGE}, FRONT=${FRONT_IMAGE})"
fi

KUBECTL_APPLY_ARGS=()
if [[ "${DRY_RUN}" == "true" ]]; then
  KUBECTL_APPLY_ARGS+=(--dry-run=client)
fi

# 3. Namespace, ConfigMap, Secret 적용
echo "[3/4] Applying Namespace, ConfigMap, and Secret..."
kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f "${SCRIPT_DIR}/00-namespace-config.yaml"

SECRET_FILE="${SCRIPT_DIR}/01-secret.yaml"
if [[ -f "${SECRET_FILE}" ]]; then
  kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f "${SECRET_FILE}"
elif [[ "${DRY_RUN}" == "true" ]]; then
  echo "  (dry-run) Validating 01-secret.example.yaml instead of missing 01-secret.yaml"
  kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f "${SCRIPT_DIR}/01-secret.example.yaml"
elif ! kubectl get secret abmgs-secret -n "${NAMESPACE}" >/dev/null 2>&1; then
  echo "Error: ${SECRET_FILE} 파일이 없고 클러스터에 abmgs-secret도 존재하지 않습니다." >&2
  echo "  cp k8s/01-secret.example.yaml k8s/01-secret.yaml" >&2
  echo "위 명령으로 복사한 뒤 외부 Postgres/Redis 접속 문자열과 JWT SecretKey를 입력해주세요." >&2
  exit 1
else
  echo "  Using existing abmgs-secret in namespace ${NAMESPACE}."
fi

# 4. Silo -> Front 순차 배포
echo "[4/4] Applying Silo and Front deployments..."
sed "s|__SILO_IMAGE__|${SILO_IMAGE}|g" "${SCRIPT_DIR}/10-silo.yaml" \
  | kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f -

if [[ "${DRY_RUN}" == "false" ]]; then
  echo "Waiting for Silo rollout..."
  kubectl rollout status deployment/silo -n "${NAMESPACE}" --timeout=180s
fi

sed "s|__FRONT_IMAGE__|${FRONT_IMAGE}|g" "${SCRIPT_DIR}/20-front.yaml" \
  | kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f -

if [[ "${WITH_INGRESS}" == "true" ]]; then
  kubectl apply "${KUBECTL_APPLY_ARGS[@]}" -f "${SCRIPT_DIR}/optional/30-ingress.yaml"
fi

if [[ "${DRY_RUN}" == "false" ]]; then
  echo "Waiting for Front rollout..."
  kubectl rollout status deployment/front -n "${NAMESPACE}" --timeout=180s

  echo ""
  echo "=== Deployment Complete ==="
  kubectl get pods,svc -n "${NAMESPACE}" -o wide
  echo ""
  echo "Front NodePort 확인: http://<VPS_IP>:30080/api/healthy"
  echo "WebSocket 엔드포인트: ws://<VPS_IP>:30080/ws/gamesession"
fi
