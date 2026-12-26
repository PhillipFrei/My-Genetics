#!/usr/bin/env bash
# Read-only game inputs, writes confined to a new temporary directory.
# Requires a complete .NET 10 SDK/runtime (including Reflection.Emit etc.).
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
dotnet="${DOTNET:-dotnet}"
RW="${RW:-$HOME/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Contents/MacOS}"
HARMONY="${HARMONY:-$HOME/Library/Application Support/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies}"
MOD_DLL="${MOD_DLL:-$root/MH_Pawn_Genetics/1.7/Assemblies/MH_Pawn_Genetics.dll}"
sdk_line="$("$dotnet" --list-sdks | grep '^10\.' | tail -1)"
sdk_version="${sdk_line%% *}"
sdk_root="$(printf '%s' "$sdk_line" | sed -E 's/.*\[(.*)\]/\1/')"
sdk_dir="${SDK_DIR:-$sdk_root/$sdk_version}"
runtime_line="$("$dotnet" --list-runtimes | grep '^Microsoft.NETCore.App 10\.' | tail -1)"
runtime_version="$(printf '%s' "$runtime_line" | cut -d' ' -f2)"
runtime_root="$(printf '%s' "$runtime_line" | sed -E 's/.*\[(.*)\]/\1/')"
runtime_dir="${RUNTIME_DIR:-$runtime_root/$runtime_version}"
work="$(mktemp -d "${TMPDIR:-/tmp}/mh-ap1211.XXXXXX")"
trap 'rm -rf "$work"' EXIT
export DOTNET_CLI_HOME="$work/home"
cd "$work"
mkdir writer reader hook
refs=(); for f in "$runtime_dir"/*.dll; do refs+=("-r:$f"); done
for test in writer reader hook; do
 cp "$RW/Assembly-CSharp.dll" "$RW/UnityStubs.dll" "$test/"
 printf '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}\n' "$runtime_version" > "$test/test.runtimeconfig.json"
done
cp "$MOD_DLL" writer/MH_Pawn_Genetics.dll
cp "$MOD_DLL" hook/MH_Pawn_Genetics.dll
cp "$HARMONY/0Harmony.dll" hook/
for test in reader hook; do
 cp "$RW"/Brutal.*.dll "$RW"/Waylith*.dll "$RW"/Microsoft.Extensions*.dll "$RW/com.rlabrecque.steamworks.net.dll" "$test/"
done
compile(){ "$dotnet" "$sdk_dir/Roslyn/bincore/csc.dll" -nologo "${refs[@]}" "$@"; }
compile -out:writer/test.dll -r:writer/Assembly-CSharp.dll -r:writer/MH_Pawn_Genetics.dll "$root/Checks/NativeGenePersistenceWrite.cs"
compile -out:reader/test.dll -r:reader/Assembly-CSharp.dll "$root/Checks/NativeGenePersistenceRead.cs"
compile -out:hook/test.dll -r:hook/Assembly-CSharp.dll -r:hook/MH_Pawn_Genetics.dll -r:hook/0Harmony.dll "$root/Checks/HookInstallCheck.cs"
"$dotnet" writer/test.dll "$work/writer"
"$dotnet" reader/test.dll "$work/writer/prepared.rws"
"$dotnet" hook/test.dll
compile -out:hook/catalog.dll -r:hook/Assembly-CSharp.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/CatalogRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/catalog.runtimeconfig.json
"$dotnet" hook/catalog.dll
compile -out:hook/combat.dll -r:hook/Assembly-CSharp.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/CombatCatalogRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/combat.runtimeconfig.json
"$dotnet" hook/combat.dll "$root/MH_Pawn_Genetics/1.7/Defs/GeneDefs/MH_CombatGenes.xml"
compile -out:hook/body.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/BodyRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/body.runtimeconfig.json
"$dotnet" hook/body.dll
compile -out:hook/carry.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/CarryRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/carry.runtimeconfig.json
"$dotnet" hook/carry.dll
compile -out:hook/super.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/SuperRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/super.runtimeconfig.json
"$dotnet" hook/super.dll
compile -out:hook/damage.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/DamageRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/damage.runtimeconfig.json
"$dotnet" hook/damage.dll
compile -out:hook/conditional.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/ConditionalRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/conditional.runtimeconfig.json
"$dotnet" hook/conditional.dll
compile -out:hook/group.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/GroupRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/group.runtimeconfig.json
"$dotnet" hook/group.dll
compile -out:hook/power.dll -r:hook/Assembly-CSharp.dll -r:hook/UnityStubs.dll -r:hook/0Harmony.dll -r:hook/MH_Pawn_Genetics.dll "$root/Checks/PowerRuntimeCheck.cs"
cp hook/test.runtimeconfig.json hook/power.runtimeconfig.json
"$dotnet" hook/power.dll
if [ "$#" -gt 0 ]; then
 # Only approved caller-selected real saves, never rewritten.
 compile -out:writer/audit.dll -r:writer/MH_Pawn_Genetics.dll "$root/Checks/RealSaveCompatibilityCheck.cs"
 cp writer/test.runtimeconfig.json writer/audit.runtimeconfig.json
 "$dotnet" writer/audit.dll "$@"
fi
