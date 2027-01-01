# Lets the finished mod work in the game's own code. The game is only read and never started. Run build.ps1 first.
param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines',
    [string]$Mono = 'C:\Program Files\Unity\Editor\Data\Mono\bin\mono.exe'
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'Cities_Data\Managed'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$refs = 'UnityEngine', 'ICities', 'ColossalManaged', 'Assembly-CSharp' |
    ForEach-Object { "/reference:$managed\$_.dll" }
$harmony = Join-Path $Game '..\..\workshop\content\255710\2040656402\CitiesHarmony.Harmony.dll'
$mod = Join-Path $PSScriptRoot '..\..\bin\CS1_Skins'
$out = Join-Path $PSScriptRoot '..\..\bin\GameTests.exe'
& $csc /nologo /optimize+ /warn:4 /platform:x64 $refs "/reference:$mod\CS1_Skins.dll" "/reference:$harmony" "/out:$out" "$PSScriptRoot\GameTests.cs"
if ($LASTEXITCODE -ne 0) { throw 'The game tests did not build.' }
$bin = Split-Path $out
Copy-Item $harmony $bin -Force
Copy-Item (Join-Path $managed 'UnityEngine.dll') $bin -Force
Copy-Item (Join-Path $managed 'Assembly-CSharp.dll') $bin -Force
Copy-Item (Join-Path $managed 'ColossalManaged.dll') $bin -Force
Copy-Item (Join-Path $managed 'ICities.dll') $bin -Force
if (Test-Path $Mono) {
    $env:MONO_PATH = "$managed;$bin;$mod"
    & $Mono $out
} else {
    & $out
}
exit $LASTEXITCODE
