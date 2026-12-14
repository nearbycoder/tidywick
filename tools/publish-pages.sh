#!/usr/bin/env bash
# Publish only the static site and staged Unity Web build. The temporary
# index leaves the working branch, staging area and Unity project alone.
set -euo pipefail
cd "$(dirname "$0")/.."
for file in index.html .nojekyll play/Build/Tidywick.loader.js play/Build/Tidywick.wasm.unityweb \
            play/Build/Tidywick.data.unityweb play/Build/Tidywick.framework.js.unityweb \
            play/StreamingAssets/rooms/hall.jpg play/StreamingAssets/sheets/light.png; do
  test -f "site/$file" || { echo "Missing site/$file. Build and stage the Web player first." >&2; exit 1; }
done
node tools/qa/verify-site.cjs
git rev-parse --is-inside-work-tree >/dev/null
source_commit="$(git rev-parse --short HEAD)"
head="$(git ls-remote --heads origin refs/heads/gh-pages | cut -f1)"
parents=()
if [[ -n "$head" ]]; then
  git fetch origin gh-pages
  head="$(git rev-parse FETCH_HEAD)"
  parents=(-p "$head")
fi
temp="$(mktemp -d)"
trap 'rm -f "$temp/index" "$temp/index.lock"; rmdir "$temp"' EXIT
export GIT_DIR="$(git rev-parse --absolute-git-dir)"
export GIT_INDEX_FILE="$temp/index"
export GIT_WORK_TREE="$PWD/site"
cd site
git read-tree --empty
git add --force -- .nojekyll *.html *.css *.js *.vtt *.mp3 *.mp4 fonts images notes play/index.html play/game.webmanifest play/play.js play/start.css play/Build play/StreamingAssets
tree="$(git write-tree)"
if [[ -n "$head" && "$tree" == "$(git rev-parse "$head^{tree}")" ]]; then
  echo "Pages already matches this build."
  exit 0
fi
commit="$(git commit-tree "$tree" ${parents[@]+"${parents[@]}"} -m "Publish Tidywick Web from $source_commit")"
git push origin "$commit:refs/heads/gh-pages"
