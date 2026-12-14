#!/usr/bin/env bash
# Exercise the real Unity canvas with a throwaway journal, including a short
# phone, portrait tablet, compact desktop window and wide landscape display.
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ "${1:-}" == '--reuse' ]]; then shift; else ./tools/build.sh verify-mac; fi
if [[ $# == 0 ]]; then set -- 320x568 390x844 768x1024 844x390 1440x900 1512x850; fi
app="$PWD/.work/players/macOS/Tidywick.app/Contents/MacOS/Tidywick"
for size in "$@"; do
  [[ "$size" =~ ^[0-9]+x[0-9]+$ ]] || exit 2
  log="$PWD/.work/logs/screen-$size.log"
  "$app" -screen-fullscreen 0 -screen-width "${size%x*}" -screen-height "${size#*x}" \
    -tidyScreens -logFile "$log" >"$log.startup" 2>&1 || {
      grep -E 'Exception|Error|failed' "$log" | tail -15
      exit 1
    }
  grep -q 'TIDYWICK SCREENS PASS' "$log"
  proofs="$(sed -n 's|^TIDYWICK FRAMES / ||p' "$log" | head -1)"
  test -d "$proofs"
  dir=".work/scr-$size"
  mkdir -p "$dir"
  for name in cover settings atlas music music-key locked-tune books chapters intro game inspect clue \
    menu guide restart progress zoom saved error clear found complete finale finished memory letter last; do
    cp "$proofs/$name.png" "$dir/"
  done
  printf '%s\n' "Tidywick layout passed at $size"
done
