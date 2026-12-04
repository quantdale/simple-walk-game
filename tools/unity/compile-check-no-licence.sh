#!/usr/bin/env bash
# Usage: tools/unity/compile-check-no-licence.sh [repo-root] [scratch-dir]
# Compile-only check of the Unity C# (Shell, Shell.Editor, EditMode + PlayMode tests) against the real
# Unity 6000.3.26f1 reference assemblies, for when the editor licence is unavailable. NOT a Unity run.
set -euo pipefail
WT="$(cd "${1:-$(git rev-parse --show-toplevel)}" && pwd)"; OUT="${2:-$(mktemp -d)}"; cd "$OUT"; U=$HOME/Unity/Hub/Editor/6000.3.26f1/Editor/Data/Managed
A="$WT/src/WalkGame.Unity/Assets"; L="$WT/src/WalkGame.Unity/Library"
NUNIT=$(find "$L/PackageCache" -path '*com.unity.ext.nunit*' -name nunit.framework.dll | head -1)
refs() { for f in "$@"; do echo "    <Reference Include=\"$(basename "$f" .dll)\"><HintPath>$f</HintPath><Private>false</Private></Reference>"; done; }
eng=$(ls $U/UnityEngine/*.dll); edt=""
plug=$(ls $A/Plugins/WalkGame/*.dll)
mk() { # name, compile globs, extra refs, defines
cat > "$1.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><Nullable>enable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems><NoWarn>CS1591;CS0618;CS8632;CS0414;CS0169;CS0649</NoWarn>
    <DefineConstants>UNITY_EDITOR;UNITY_INCLUDE_TESTS;UNITY_6000_0_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2020_1_OR_NEWER;$4</DefineConstants>
    <AssemblyName>$1</AssemblyName><DisableImplicitFrameworkReferences>false</DisableImplicitFrameworkReferences></PropertyGroup>
  <ItemGroup>$2</ItemGroup>
  <ItemGroup>
$(refs $eng $plug)
$3
  </ItemGroup>
</Project>
P
}
mk WalkGame.Shell "<Compile Include=\"$A/Shell/**/*.cs\" Exclude=\"$A/Shell/Editor/**\" />" "" ""
SH="    <ProjectReference Include=\"WalkGame.Shell.csproj\" />"
mk WalkGame.Shell.Editor "<Compile Include=\"$A/Shell/Editor/**/*.cs\" />" "$SH
$(refs $edt $L/ScriptAssemblies/Unity.2D.Animation.Editor.dll $L/ScriptAssemblies/Unity.2D.Animation.Runtime.dll $L/ScriptAssemblies/Unity.2D.Psdimporter.Editor.dll $L/ScriptAssemblies/Unity.2D.Sprite.Editor.dll $L/ScriptAssemblies/Unity.2D.Common.Runtime.dll $L/ScriptAssemblies/PsdPlugin.dll)" ""
mk WalkGame.Shell.Tests "<Compile Include=\"$A/Tests/EditMode/**/*.cs\" />" "$SH
$(refs $edt $NUNIT $L/ScriptAssemblies/UnityEngine.TestRunner.dll $L/ScriptAssemblies/UnityEditor.TestRunner.dll $L/ScriptAssemblies/Unity.2D.Animation.Runtime.dll $L/ScriptAssemblies/Unity.2D.Common.Runtime.dll)" ""
mk WalkGame.Shell.PlayModeTests "<Compile Include=\"$A/Tests/PlayMode/**/*.cs\" />" "$SH
$(refs $NUNIT $L/ScriptAssemblies/UnityEngine.TestRunner.dll)" ""
for p in WalkGame.Shell WalkGame.Shell.Editor WalkGame.Shell.Tests WalkGame.Shell.PlayModeTests; do
  echo "== $p"; dotnet build "$p.csproj" -nologo -v q -clp:ErrorsOnly || { echo "COMPILE CHECK: FAIL ($p)"; exit 1; }
done
echo "COMPILE CHECK: PASS (compile only; NOT a Unity run)"
