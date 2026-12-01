#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
if command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks | grep -q '^10\.'; then
  DOTNET=dotnet
else
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
  bash dotnet-install.sh --channel 10.0 --install-dir "$PWD/.dotnet"
  DOTNET="$PWD/.dotnet/dotnet"
fi
"$DOTNET" --version
"$DOTNET" publish Sonora.csproj -c Release -o output
test -f output/wwwroot/index.html
test -f output/wwwroot/_framework/blazor.webassembly.js
