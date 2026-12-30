#!/bin/sh
# Starts RAOT with the RaotRifle mod. Can be added to Steam as a non-Steam game.
cd "$(dirname "$0")" || exit 1
HERE=$(pwd -P)
[ -x ./raot ] || chmod +x ./raot

export DOORSTOP_ENABLED=1
export DOORSTOP_TARGET_ASSEMBLY="$HERE/BepInEx/core/BepInEx.Unity.IL2CPP.dll"
export DOORSTOP_IGNORE_DISABLED_ENV=0
export DOORSTOP_CLR_RUNTIME_CORECLR_PATH="$HERE/dotnet/libcoreclr.so"
export DOORSTOP_CLR_CORLIB_DIR="$HERE/dotnet"
# The mod needs no language data, so the ICU package does not have to be installed.
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
export DOTNET_EnableDiagnostics=0

export LD_LIBRARY_PATH="$HERE:$HERE/dotnet${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export LD_PRELOAD="libdoorstop.so${LD_PRELOAD:+:$LD_PRELOAD}"
exec ./raot "$@"
