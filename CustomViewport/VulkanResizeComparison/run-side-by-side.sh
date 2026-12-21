#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

DRIVER="${1:-x11}"
echo "Building both apps with nuget.wsl.config..."
dotnet restore --configfile nuget.wsl.config Before_3_8_6_1/Before_3_8_6_1.csproj
dotnet restore --configfile nuget.wsl.config After_3_8_7_Local20/After_3_8_7_Local20.csproj
dotnet build --no-restore -c Release Before_3_8_6_1/Before_3_8_6_1.csproj
dotnet build --no-restore -c Release After_3_8_7_Local20/After_3_8_7_Local20.csproj

echo "Launching Before (3.8.6.1) and After (3.8.7-local.20) side by side with SDL_VIDEODRIVER=$DRIVER"
echo "Controls: Drag window borders to resize, press SPACE to toggle ApplyChanges (1000x700 <-> 1120x740), ESC to exit."

SDL_VIDEODRIVER="$DRIVER" dotnet run --no-build -c Release --project Before_3_8_6_1/Before_3_8_6_1.csproj -- --label "Before 3.8.6.1" &
PID_BEFORE=$!

SDL_VIDEODRIVER="$DRIVER" dotnet run --no-build -c Release --project After_3_8_7_Local20/After_3_8_7_Local20.csproj -- --label "After 3.8.7-local.20" &
PID_AFTER=$!

trap 'kill "$PID_BEFORE" "$PID_AFTER" 2>/dev/null || true' EXIT INT TERM
wait "$PID_BEFORE" "$PID_AFTER"
