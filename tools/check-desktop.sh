#!/usr/bin/env bash
# Exercise each player's own compiled rules under Unity's bundled Mono.
# Run the packaged players on their target systems to cover native UI and audio.
set -euo pipefail
cd "$(dirname "$0")/.."
version="$(awk '/^m_EditorVersion:/{ print $2 }' Game/ProjectSettings/ProjectVersion.txt)"
editor="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
mono="$(dirname "$(dirname "$editor")")/Resources/Scripting/MonoBleedingEdge"
test -x "$mono/bin/mcs"
temp="$(mktemp -d)"
trap 'rm -rf "$temp"' EXIT
if [[ $# -eq 0 ]]; then set -- macOS Linux Windows; fi
for os in "$@"; do
    case "$os" in
        macOS) managed=Builds/macOS/Tidywick.app/Contents/Resources/Data/Managed ;;
        Windows|Linux) managed=Builds/$os/Tidywick_Data/Managed ;;
        *) echo "Unknown platform $os" >&2; exit 2 ;;
    esac
    dir="$temp/$os"
    mkdir "$dir"
    cp "$managed/Assembly-CSharp.dll" "$managed"/UnityEngine*.dll "$dir/"
    "$mono/bin/mcs" -r:System.Web.Extensions -r:"$mono/lib/mono/4.5/Facades/netstandard.dll" \
        -r:"$dir/Assembly-CSharp.dll" -out:"$dir/CheckCompiled.exe" tools/qa/CheckCompiled.cs
    "$mono/bin/mono" "$dir/CheckCompiled.exe" Game/Assets/Resources/Content/island.json "$os"
done
