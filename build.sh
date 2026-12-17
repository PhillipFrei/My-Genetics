set -eu
base="$HOME/Library/Application Support/Steam/steamapps"
export RW="${RW:-$base/common/RimWorld/RimWorld.app/Contents/MacOS}"
export HARMONY="${HARMONY:-$base/workshop/content/294100/2009463077/1.7/Assemblies}"
dotnet build Source/MH.csproj -c Release --nologo
mkdir -p MH_Pawn_Genetics/1.7/Assemblies
cp Source/bin/Release/net10.0/MH_Pawn_Genetics.dll MH_Pawn_Genetics/1.7/Assemblies/
