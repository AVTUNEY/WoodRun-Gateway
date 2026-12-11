#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

NETWORK="woodrun-bench-$$"
GATEWAY_CPUS="${GATEWAY_CPUS:-2}"
GATEWAY_CPUSET="${GATEWAY_CPUSET:-2-3}"
UPSTREAM_CPUSET="${UPSTREAM_CPUSET:-4-5}"
WRK_CPUSET="${WRK_CPUSET:-6-9}"
DURATION="${DURATION:-20s}"
CONNECTIONS="${CONNECTIONS:-128}"
RUNS="${RUNS:-3}"
WOODRUN_IMAGE="${WOODRUN_IMAGE:-woodrun}"
SCENARIO="${SCENARIO:-bare}"
case "$SCENARIO" in
  bare) CONFIG=bare.yml ;;
  key-auth|key-auth-rate-log) CONFIG="$SCENARIO.yml" ;;
  *) echo "Unknown scenario $SCENARIO" >&2; exit 2 ;;
esac
RESULTS="results/$SCENARIO-$(date +%Y%m%d-%H%M%S).txt"

mkdir -p results

cleanup() {
  docker rm -f "$NETWORK-upstream" "$NETWORK-woodrun" >/dev/null 2>&1 || true
  docker network rm "$NETWORK" >/dev/null 2>&1 || true
}
docker network create "$NETWORK" >/dev/null
trap cleanup EXIT

docker run -d --name "$NETWORK-upstream" --network-alias bench-upstream --network "$NETWORK" --cpuset-cpus "$UPSTREAM_CPUSET" \
  -v "$PWD/nginx.conf:/etc/nginx/nginx.conf:ro" nginx:1.27-alpine >/dev/null

docker run -d --name "$NETWORK-woodrun" --network-alias bench-woodrun --network "$NETWORK" --cpuset-cpus "$GATEWAY_CPUSET" \
  -e DOTNET_gcServer="${GC_SERVER:-1}" -e DOTNET_GCDynamicAdaptationMode="${GC_DATAS:-1}" \
  -e DOTNET_PROCESSOR_COUNT="$GATEWAY_CPUS" -v "$PWD/$CONFIG:/woodrun.yml:ro" "$WOODRUN_IMAGE" >/dev/null

wrk_run() {
  local options=(-t4 -c"$CONNECTIONS" -d"$1" --latency -s /percentiles.lua)
  if [[ "$SCENARIO" != bare && "$2" != http://bench-upstream:* ]]; then
    options+=(-H "apikey: bench-key")
  fi
  docker run --rm --network "$NETWORK" --cpuset-cpus "$WRK_CPUSET" \
    -v "$PWD/percentiles.lua:/percentiles.lua:ro" woodrun-wrk \
    "${options[@]}" "$2"
}

wait_ready() {
  for _ in $(seq 1 60); do
    if docker run --rm --network "$NETWORK" --entrypoint wget woodrun-wrk -q --header="apikey: bench-key" -O /dev/null "$1" 2>/dev/null; then
      return 0
    fi
    sleep 1
  done
  echo "not ready: $1" >&2
  exit 1
}

summarize() {
  awk '/Requests\/sec/ {rps=$2} / 50%/ {p50=$2} / 90%/ {p90=$2} / 99%/ {p99=$2} /^p99.9 / {tail=$2} /Non-2xx/ {err=$NF} /Socket errors/ {sockets=1}
       END {printf "rps=%s p50=%s p90=%s p99=%s p99.9=%s non2xx=%d socket_errors=%d\n", rps, p50, p90, p99, tail, err, sockets; if (!rps || !tail || err || sockets) exit 1}'
}

{
  echo "date=$(date -u +%FT%TZ) scenario=$SCENARIO woodrun_image=$WOODRUN_IMAGE gc_server=${GC_SERVER:-1} datas=${GC_DATAS:-1} gateway_cpus=$GATEWAY_CPUS gateway_cpuset=$GATEWAY_CPUSET connections=$CONNECTIONS duration=$DURATION runs=$RUNS"
  for target in upstream-direct:http://bench-upstream:80/ woodrun:http://bench-woodrun:8000/; do
    name="${target%%:*}"
    url="${target#*:}"
    wait_ready "$url"
    if [[ "$SCENARIO" == key-auth-rate-log && "$name" != upstream-direct ]]; then
      before=$(docker exec "$NETWORK-upstream" sh -c 'wc -l < /tmp/bench-log-receipts')
    fi
    wrk_run 10s "$url" >/dev/null
    for run in $(seq 1 "$RUNS"); do
      result=$(wrk_run "$DURATION" "$url" | summarize) || { echo "$name run$run $result"; exit 1; }
      echo "$name run$run $result"
    done
    if [[ "$SCENARIO" == key-auth-rate-log && "$name" != upstream-direct ]]; then
      after=$(docker exec "$NETWORK-upstream" sh -c 'wc -l < /tmp/bench-log-receipts')
      (( after > before )) || { echo "No HTTP log batches from $name" >&2; exit 1; }
      echo "$name log_batches=$((after-before))"
    fi
  done
} | tee "$RESULTS"
