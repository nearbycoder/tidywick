#!/usr/bin/env bash
# The standalone QA build does not load or save a player's journal.
set -euo pipefail
cd "$(dirname "$0")/.."
./tools/build.sh verify-mac
log="$PWD/.work/logs/player-mac.log"
app="$PWD/.work/players/macOS/Tidywick.app/Contents/MacOS/Tidywick"
"$app" -screen-fullscreen 0 -screen-width 1512 -screen-height 958 -logFile "$log"
grep 'TIDYWICK PLAYER PASS' "$log"
proofs="$(sed -n 's|^TIDYWICK FRAMES / ||p' "$log" | head -1)"
if [[ -d "$proofs" ]]; then
  mkdir -p .work/mac-frames
  cp "$proofs"/*.png .work/mac-frames/
fi
