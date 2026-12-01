#!/usr/bin/env bash
# Smoke test for BasicWorkflowSamples: starts the app with `dapr run -f`, starts each of the
# 7 workflows through the Dapr workflow HTTP API (as the README does) and waits for the
# expected status. Exits non-zero on any failure. Always stops what it started.
#
# Run from the repo root. In CI the shared helper scripts are checked out in .ci-shared/.
# Locally, copy them there (cp -R <diagrid-labs/.github clone>/ci .ci-shared/ci) or point
# CI_SHARED at a folder that contains ci/wait-for-http.sh and ci/wait-for-workflow.sh.
set -euo pipefail

# Job control puts the background `dapr run` in its own process group, so the EXIT trap
# can kill the group (dapr, daprd and the app) even when `dapr stop` can't.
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

app_dir=BasicWorkflowSamples
port=3500
log="$root/smoke-basic.log"
base="http://localhost:${port}/v1.0/workflows/dapr"
run_id="smoke-$$-$(date +%s)"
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

dotnet build "$app_dir/BasicWorkflowSamples.csproj" --nologo -v q

dapr run -f "$app_dir/dapr.yaml" >"$log" 2>&1 &
run_pid=$!

"$ci_dir/wait-for-http.sh" "http://localhost:${port}/v1.0/healthz" 120

start() { # <workflow> <instance> <content-type> <body>
  curl -fsS -X POST "$base/$1/start?instanceID=$2" -H "Content-Type: $3" -d "$4"
  echo
}
wait_for() { # <instance> <timeout> [status]
  "$ci_dir/wait-for-workflow.sh" "$port" "$@"
}

start HelloWorldWorkflow "$run_id-hello" application/json '"World"'
start ChainingWorkflow "$run_id-chaining" application/json '"World"'
start FanOutFanInWorkflow "$run_id-fanout" application/json '["Amsterdam", "Chicago", "New York"]'
start TimerWorkflow "$run_id-timer" application/json '{"DateTime": "2023-05-29T13:44:00+00:00","Name":"World"}'
start ChildWorkflows "$run_id-child" application/json '"World"'

wait_for "$run_id-hello" 60
wait_for "$run_id-chaining" 60
wait_for "$run_id-fanout" 60
wait_for "$run_id-timer" 60
wait_for "$run_id-child" 120

# Monitor loops with a one second timer until its counter reaches 10. It must be running
# after its first iteration. Terminate it instead of waiting for the loop to end.
start MonitorWorkflow "$run_id-monitor" application/json '0'
wait_for "$run_id-monitor" 30 RUNNING
curl -fsS -X POST "$base/$run_id-monitor/terminate" -o /dev/null
wait_for "$run_id-monitor" 30 TERMINATED

# ExternalInteraction waits up to 20 seconds for the approval event, so raise it right away.
start ExternalInteractionWorkflow "$run_id-external" application/json '"World"'
wait_for "$run_id-external" 15 RUNNING
curl -fsS -X POST "$base/$run_id-external/raiseEvent/approval-event" \
  -H "Content-Type: application/json" -d '{"IsApproved":true}'
wait_for "$run_id-external" 60

echo "smoke-basic OK"
