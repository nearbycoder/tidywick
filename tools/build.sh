#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
job="${1:-test}"
extra=()
case "$job" in
  setup) method=BuildGame.Setup ;;
  test) method=Checks.Run ;;
  touch) method=TouchChecks.Run ;;
  web) target=WebGL ;;
  mac) target=OSXUniversal ;;
  verify-mac) target=OSXUniversal; extra+=(-tidyVerifyPlayer) ;;
  linux) target=Linux64 ;;
  windows) target=Win64 ;;
  android) target=Android ;;
  bundle) target=Android; extra+=(-tidyBundle) ;;
  ios) target=iOS ;;
  simulator) target=iOS; extra+=(-tidySimulator) ;;
  verify-simulator) target=iOS; extra+=(-tidySimulator -tidyVerifyPlayer) ;;
  *) echo 'Use test, touch, setup, web, mac, verify-mac, windows, linux, android, bundle, ios, simulator or verify-simulator.' >&2; exit 2 ;;
esac
if [ -n "${target:-}" ]; then
  extra+=(-buildTarget "$target")
  method=BuildGame.Build
fi
log="$PWD/.work/logs/$job.log"
if ! tools/unity.sh -logFile "$log" -executeMethod "Tidywick.Editor.$method" ${extra[@]+"${extra[@]}"}; then
   grep -E 'error CS|BuildFailed|Exception:|: error |[Ee]rror building' "$log" | tail -50 || true
   tail -25 "$log"
   exit 1
fi
grep -E 'TIDYWICK TOUCH PASS|TIDYWICK PASS|TIDYWICK BUILT|Exiting batchmode' "$log"
