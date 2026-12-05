#!/usr/bin/env bash
# Builds every screen saver into dist/ from WSL, using the C# compiler that ships with
# Windows. Each one is the shared engine in src/Core plus its own folder.
# Usage: ./build.sh [Folder ...]   (default: all of them)
set -euo pipefail
cd "$(dirname "$0")"

CSC="/mnt/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
[ -x "$CSC" ] || { echo "csc.exe not found at $CSC" >&2; exit 1; }

declare -A NAMES=([Toasters]="Toaster Flock" [Aquarium]="Aquarium" [Mower]="Mowing Day")
FOLDERS=("$@")
[ ${#FOLDERS[@]} -gt 0 ] || FOLDERS=(Toasters Aquarium Mower)

mkdir -p dist build

compile() { # compile <folder> <output> [extra csc options...]
  local folder=$1 out=$2; shift 2
  local sources=()
  for f in src/Core/*.cs "src/$folder"/*.cs; do sources+=("$(wslpath -w "$f")"); done
  "$CSC" /nologo /target:winexe /optimize+ /platform:anycpu /unsafe /warnaserror+ \
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll \
    "/out:$(wslpath -w "$out")" "$@" "${sources[@]}"
  chmod +x "$out"
}

for folder in "${FOLDERS[@]}"; do
  name=${NAMES[$folder]:?"unknown folder $folder"}
  # The icon is drawn by the program itself, so build once without it, ask that build
  # for the icon, then build the real thing with the icon embedded.
  compile "$folder" "build/$folder-bootstrap.exe"
  "./build/$folder-bootstrap.exe" /icon "$(wslpath -w build)\\$folder.ico"
  compile "$folder" "dist/$name.scr" "/win32icon:$(wslpath -w "build/$folder.ico")"
  echo "Built dist/$name.scr"
done
