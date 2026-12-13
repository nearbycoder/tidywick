#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
VERSION="$(awk '/^m_EditorVersion:/{ print $2 }' Game/ProjectSettings/ProjectVersion.txt)"
EDITOR="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
mkdir -p .work/logs
if [ ! -x "$EDITOR" ]; then
  echo "Set UNITY_EDITOR to the Unity $VERSION executable." >&2
  exit 1
fi
"$EDITOR" -batchmode -nographics -quit -projectPath "$PWD/Game" "$@"
