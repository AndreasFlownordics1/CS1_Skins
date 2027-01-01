# Builds and tests, then copies the two files of the mod to the game's local mods folder. Close the game first.
$ErrorActionPreference = 'Stop'
function Assert-Closed { if (Get-Process Cities -ErrorAction SilentlyContinue) { throw 'Close Cities: Skylines first. Nothing was installed.' } }
Assert-Closed
& "$PSScriptRoot\build.ps1"
& powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\test.ps1"
if ($LASTEXITCODE -ne 0) { throw 'The tests failed. Nothing was installed.' }
$source = Join-Path $PSScriptRoot 'bin\CS1_Skins'
$target = Join-Path $env:LOCALAPPDATA 'Colossal Order\Cities_Skylines\Addons\Mods\CS1_Skins'
Assert-Closed
New-Item -ItemType Directory -Force $target | Out-Null
foreach ($file in 'NetworkSkins.dll', 'CS1_Skins.dll') {
    Copy-Item "$source\$file" "$target\$file" -Force
    if ((Get-FileHash "$source\$file").Hash -ne (Get-FileHash "$target\$file").Hash) { throw "$target\$file differs from the build." }
}
Write-Output "INSTALLED $target"
