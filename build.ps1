# Builds the mod with the .NET 3.5 compiler in Windows, against the game's own assemblies.
# Two files: the mod itself, and a small one with the names other mods look for.
# -ToShare builds them with the versions for the Workshop, in bin\share\Content.
param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines',
    [string]$Workshop = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\255710',
    [switch]$ToShare
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'Cities_Data\Managed'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$refs = 'mscorlib', 'System', 'System.Core', 'System.Xml', 'UnityEngine', 'ICities', 'ColossalManaged', 'Assembly-CSharp', 'Assembly-CSharp-firstpass' |
    ForEach-Object { "/reference:$managed\$_.dll" }
$harmonyDll = Join-Path $Workshop '2040656402\CitiesHarmony.Harmony.dll'
if (-not (Test-Path $harmonyDll)) { throw "Harmony is missing at $harmonyDll" }
$harmony = "/reference:$harmonyDll"
$out = Join-Path $PSScriptRoot 'bin\CS1_Skins'
if ($ToShare) { $out = Join-Path $PSScriptRoot 'bin\share\Content'; $refs = @($refs) + '/define:WORKSHOP' }
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ /warn:4 $refs $harmony "/out:$out\CS1_Skins.dll" "$PSScriptRoot\src\Skins\*.cs"
if ($LASTEXITCODE -ne 0) { throw "CS1_Skins.dll did not build, exit code $LASTEXITCODE" }
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ /warn:4 $refs "/reference:$out\CS1_Skins.dll" "/out:$out\NetworkSkins.dll" "$PSScriptRoot\src\Names\*.cs"
if ($LASTEXITCODE -ne 0) { throw "NetworkSkins.dll did not build, exit code $LASTEXITCODE" }
Get-ChildItem $out -Filter *.dll | Select-Object Name, Length
