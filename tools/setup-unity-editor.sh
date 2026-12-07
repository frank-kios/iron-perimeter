#!/usr/bin/env bash
# Download and extract the pinned Unity editor on a Linux machine/VM (for license-free compile checks,
# and for licensed local builds once Unity_lic.ulf is placed - see docs/PIPELINE.md).
# Usage: tools/setup-unity-editor.sh [install_dir]   (default: ~/unity)
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(sed -n 's/^m_EditorVersion: //p' "$ROOT/ProjectSettings/ProjectVersion.txt")"
REVISION="$(sed -n 's/^m_EditorVersionWithRevision: .*(\(.*\))$/\1/p' "$ROOT/ProjectSettings/ProjectVersion.txt")"
DEST="${1:-$HOME/unity}"
TARBALL="$DEST/Unity-$VERSION.tar.xz"

mkdir -p "$DEST/editor"
if [ ! -x "$DEST/editor/Editor/Unity" ]; then
  echo "Downloading Unity $VERSION ($REVISION), ~4.5 GB..."
  curl -L -C - -o "$TARBALL" "https://download.unity3d.com/download_unity/$REVISION/LinuxEditorInstaller/Unity-$VERSION.tar.xz"
  tar -xJf "$TARBALL" -C "$DEST/editor"
fi

echo "Unity editor at: $DEST/editor/Editor/Unity"
echo "Compile check:   UNITY_EDITOR_DIR=$DEST/editor/Editor dotnet build $ROOT/tools/compile-check"
echo "Android module (optional, needs a license to be useful): the 'android' module .pkg is listed at"
echo "  https://services.api.unity.com/unity/editor/release/v1/releases?version=$VERSION  (payload is a cpio archive that"
echo "  extracts into Editor/Data/PlaybackEngines/AndroidPlayer)."
