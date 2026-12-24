#!/usr/bin/env bash
# Compiles the engine-free rules together with Balance.cs using the compiler that ships with Unity, then runs it.
# Usage: UNITY=/d/Unity/Editors/6000.3.15f1/Editor tools/balance/run.sh [rounds]
set -e
cd "$(dirname "$0")/../.."
UNITY="${UNITY:-/d/Unity/Editors/6000.3.15f1/Editor}"
RT="$UNITY/Data/NetCoreRuntime"
FX="$(ls -d "$RT"/shared/Microsoft.NETCore.App/*/ | tail -1)"
mkdir -p out
RSP=out/balance.rsp
: > "$RSP"
for f in "$FX"System*.dll "$FX"mscorlib.dll "$FX"netstandard.dll; do
  case "$f" in *Native*) ;; *) echo "-r:\"$(cygpath -m "$f" 2>/dev/null || echo "$f")\"" >> "$RSP" ;; esac
done
"$RT/dotnet" "$UNITY/Data/DotNetSdkRoslyn/csc.dll" -nologo -noconfig -nostdlib -optimize -langversion:9 -nowarn:CS1701 \
  -out:out/balance.dll "@$RSP" tools/balance/Balance.cs Game/Assets/Glanceline/Scripts/Core/*.cs
V="$(basename "$FX")"
echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > out/balance.runtimeconfig.json
"$RT/dotnet" out/balance.dll "$@"
