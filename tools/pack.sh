#!/usr/bin/env bash
# Package existing Unity outputs without editor caches, symbols or signing material.
set -euo pipefail
cd "$(dirname "$0")/.."
project_version="$(awk '/^  bundleVersion:/{print $2}' Game/ProjectSettings/ProjectSettings.asset)"
[[ "$project_version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || exit 2
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
package() {
  local target="$1"
  local version="$project_version" build="" app=""
  if [[ "$target" == Simulator ]]; then
    app="${SIMULATOR_APP:-.work/sim-data/Build/Products/Release-iphonesimulator/Tidywick.app}"
    test -x "$app/Tidywick"
    [[ "$(plutil -extract CFBundleSupportedPlatforms.0 raw "$app/Info.plist")" == iPhoneSimulator ]]
    [[ "$(plutil -extract CFBundleIdentifier raw "$app/Info.plist")" == com.nearbycoder.tidywick ]]
    version="$(plutil -extract CFBundleShortVersionString raw "$app/Info.plist")"
    build="$(plutil -extract CFBundleVersion raw "$app/Info.plist")"
    [[ "$version" =~ ^[0-9]+\.[0-9]+(\.[0-9]+)?$ && "$build" =~ ^[0-9]+$ ]] || exit 2
  fi
  local dest="$PWD/Builds/Packages/$version"
  mkdir -p "$dest"
  echo "$version" >>"$tmp/versions"
  local name="Tidywick-$version-$target"
  case "$target" in
    macOS)
      ditto -c -k --keepParent Builds/macOS/Tidywick.app "$tmp/$name.zip"
      ;;
    Windows)
      (cd Builds/Windows && zip -qr "$tmp/$name.zip" Tidywick.exe Tidywick_Data MonoBleedingEdge D3D12 \
        UnityPlayer.dll UnityCrashHandler64.exe -x '*.pdb' '*.mdb' '*/.DS_Store' '*.log')
      ;;
    Linux)
      test -x Builds/Linux/Tidywick.x86_64
      mkdir "$tmp/Tidywick"
      cp -R Builds/Linux/{Tidywick.x86_64,Tidywick_Data,UnityPlayer.so,libdecor-0.so.0,libdecor-cairo.so} "$tmp/Tidywick/"
      COPYFILE_DISABLE=1 tar --exclude='*.pdb' --exclude='*.mdb' --exclude='.DS_Store' \
        -czf "$tmp/$name.tar.gz" -C "$tmp" Tidywick
      ;;
    Android)
      cp Builds/Android/Tidywick.apk "$tmp/$name-arm64-test.apk"
      ;;
    Simulator)
      name="$name-$build"
      ditto -c -k --keepParent "$app" "$tmp/$name.zip"
      ;;
    Web)
      node tools/qa/verify-site.cjs
      (cd site && zip -qr "$tmp/$name.zip" .nojekyll *.html *.css *.js *.vtt *.mp3 *.mp4 fonts images notes \
        play/index.html play/game.webmanifest play/play.js play/start.css play/Build play/StreamingAssets \
        -x '*/.DS_Store' '*/._*')
      ;;
    *) echo "Unknown platform $target" >&2; exit 2 ;;
  esac
  for file in "$tmp/$name"*; do
    mv "$file" "$dest/"
  done
}
if [[ $# -eq 0 ]]; then set -- macOS Windows Linux Android; fi
for platform in "$@"; do package "$platform"; done
while read -r version; do
  dest="$PWD/Builds/Packages/$version"
  (
    cd "$dest"
    for file in Tidywick-"$version"-*; do
      case "$file" in
        *.zip|*.apk) unzip -tq "$file" >/dev/null ;;
        *.tar.gz) tar -tzf "$file" >/dev/null ;;
        *) exit 2 ;;
      esac
    done
    shasum -a 256 Tidywick-"$version"-* > SHA256SUMS
    shasum -a 256 -c SHA256SUMS
  )
  echo "$dest"
done < <(sort -u "$tmp/versions")
