#!/usr/bin/env bash
# Smoke test for OrderProcess: starts CheckoutService and PaymentService with `dapr run -f`,
# restocks the inventory, runs the README's checkout request and waits for COMPLETED.
# Exits non-zero on any failure. Always stops what it started.
#
# Run from the repo root. Needs the Redis container from `dapr init` on localhost:6379.
# In CI the shared helper scripts are checked out in .ci-shared/. Locally, copy them there
# or point CI_SHARED at a folder that contains ci/wait-for-http.sh and ci/wait-for-workflow.sh.
set -euo pipefail

# Job control puts the background `dapr run` in its own process group, so the EXIT trap
# can kill the group (dapr, daprd and the apps) even when `dapr stop` can't.
set -m

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
ci_dir="${CI_SHARED:-.ci-shared}/ci"
for helper in wait-for-http.sh wait-for-workflow.sh; do
  if [[ ! -x "$ci_dir/$helper" ]]; then
    echo "Missing $ci_dir/$helper. See the header of $0." >&2
    exit 2
  fi
done

app_dir=OrderProcess
port=3500
log="$root/smoke-orderprocess.log"
instance="smoke-$$-$(date +%s)"
run_pid=""

cleanup() {
  local code=$?
  trap - EXIT
  dapr stop -f "$app_dir/dapr.yaml" >/dev/null 2>&1 || true
  if [[ -n "$run_pid" ]]; then
    kill -TERM -- "-$run_pid" 2>/dev/null || true
    for _ in 1 2 3 4 5 6 7 8 9 10; do
      kill -0 "$run_pid" 2>/dev/null || break
      sleep 1
    done
    kill -KILL -- "-$run_pid" 2>/dev/null || true
    wait "$run_pid" 2>/dev/null || true
  fi
  if [[ $code -ne 0 && -f "$log" ]]; then
    echo "--- dapr run output (last 200 lines) ---" >&2
    tail -n 200 "$log" >&2 || true
  fi
  exit $code
}
trap cleanup EXIT
trap 'exit 143' TERM INT

if curl -s -o /dev/null --max-time 2 "http://localhost:${port}/v1.0/healthz"; then
  echo "Something already listens on port ${port}. Stop it first (dapr stop -f $app_dir/dapr.yaml)." >&2
  exit 1
fi

dotnet build "$app_dir/OrderProcess.sln" --nologo -v q

dapr run -f "$app_dir/dapr.yaml" >"$log" 2>&1 &
run_pid=$!

"$ci_dir/wait-for-http.sh" "http://localhost:3500/v1.0/healthz" 120
"$ci_dir/wait-for-http.sh" "http://localhost:3501/v1.0/healthz" 120

# The inventory state is in Redis from `dapr init`; make sure it has stock.
curl -fsS -X POST http://localhost:5064/inventory/restock -o /dev/null

curl -fsS -X POST "http://localhost:${port}/v1.0/workflows/dapr/CheckoutWorkflow/start?instanceID=$instance" \
  -H "Content-Type: application/json" -d '{"Name": "Paperclips", "Quantity": 25}'
echo
"$ci_dir/wait-for-workflow.sh" "$port" "$instance" 120 COMPLETED

output="$(curl -fsS "http://localhost:${port}/v1.0/workflows/dapr/$instance")"
if [[ "$output" != *'processed\":true'* ]]; then
  echo "Expected the order to be processed. Workflow response: $output" >&2
  exit 1
fi

echo "smoke-orderprocess OK"
