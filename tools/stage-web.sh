#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
build="Builds/Web/Tidywick"
test -f "$build/Build/Tidywick.loader.js" || { echo "Build the web player first." >&2; exit 1; }
mkdir -p site/play/Build
cp "$build"/Build/Tidywick.* site/play/Build/
if [ -d "$build/StreamingAssets" ]; then
  mkdir -p site/play/StreamingAssets
  cp -R "$build"/StreamingAssets/. site/play/StreamingAssets/
fi
