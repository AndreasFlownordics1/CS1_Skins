# Shows the real panel with the game's own interface code in the Unity 5.6.7 editor, uses it with a mouse of its own and saves pictures in
# bin\panel-test\Out. The list has made-up pillars, and the pictures of assets need the game itself.
# -Shots takes a picture of every function instead, with the game's own things in the lists, and puts them in bin\screenshots.
param([switch]$Shots, [string]$Unity = 'C:\Program Files\Unity\Editor\Unity.exe', [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
New-Item -ItemType Directory -Force "$root\bin\panel-parts" | Out-Null
$managed = "$Game\Cities_Data\Managed\ColossalManaged.dll"
$copy = "$root\bin\panel-parts\ColossalManaged.dll"
# Unity needs several seconds to read a new one, so it is only made when the game or this file has changed.
$made = Get-Item $copy -ErrorAction SilentlyContinue
if (-not $made -or $made.LastWriteTime -lt (Get-Item $managed).LastWriteTime -or $made.LastWriteTime -lt (Get-Item $PSCommandPath).LastWriteTime) {
    Add-Type -Path "$(Split-Path $Unity)\Data\Managed\Mono.Cecil.dll"
    $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($managed)
    foreach ($method in $assembly.MainModule.GetType('ColossalFramework.PlatformServices.PlatformService').Methods | Where-Object { $_.IsInternalCall }) {
        $method.IsInternalCall = $false
        $method.Body = New-Object Mono.Cecil.Cil.MethodBody $method
        $method.Body.InitLocals = $true
        $il = $method.Body.GetILProcessor()
        if ($method.ReturnType.FullName -ne 'System.Void') {
            $method.Body.Variables.Add((New-Object Mono.Cecil.Cil.VariableDefinition $method.ReturnType))
            $il.Append($il.Create([Mono.Cecil.Cil.OpCodes]::Ldloc_0))
        }
        $il.Append($il.Create([Mono.Cecil.Cil.OpCodes]::Ret))
    }
    $assembly.Write($copy)
}
$dll = "$root\bin\panel-parts\PanelTest.dll"
$mod = 'Panel', 'Preview', 'UiKit', 'Mixer', 'Text', 'Store', 'Keep', 'Marks' | ForEach-Object { "$root\src\Skins\$_.cs" }
$editor = "$(Split-Path $Unity)\Data\Managed"
& "$env:WINDIR\Microsoft.NET\Framework64\v3.5\csc.exe" /nologo /target:library /optimize+ "/out:$dll" "/reference:$editor\UnityEngine.dll" "/reference:$editor\UnityEditor.dll" "/reference:$copy" "$PSScriptRoot\*.cs" $mod
if ($LASTEXITCODE -ne 0) { throw 'The panel test did not build.' }
$project = "$root\bin\panel-test"
New-Item -ItemType Directory -Force "$project\Assets\Shaders", "$project\Assets\Plugins", "$project\Assets\Fonts", "$project\Out" | Out-Null
if (-not (Test-Path "$project\Assets\Fonts\OpenSans.ttf")) {
    python -I "$PSScriptRoot\fonts.py" $Game "$project\Assets\Fonts"
    if ($LASTEXITCODE -ne 0) { throw 'The game''s fonts were not found.' }
}
Copy-Item $dll, $copy, "$Game\Cities_Data\Managed\ICSharpCode.SharpZipLib.dll" "$project\Assets\Plugins" -Force
Copy-Item "$PSScriptRoot\*.shader" "$project\Assets\Shaders" -Force
Remove-Item "$project\test.txt", "$project\Out\*.png" -ErrorAction SilentlyContinue
Remove-Item "$project\shots.txt" -ErrorAction SilentlyContinue
if ($Shots) {
    python -I "$PSScriptRoot\pictures.py" $Game "$root\bin\panel-parts"
    if ($LASTEXITCODE -ne 0) { throw 'The game''s pictures were not found.' }
    Set-Content "$project\shots.txt" 'yes'
}
$process = Start-Process $Unity -ArgumentList "-batchmode -projectPath `"$project`" -executeMethod CS1Skins.PanelTest.Run -logFile `"$project\test.log`"" -PassThru
if (-not $process.WaitForExit(240000)) { $process.Kill(); throw 'Unity took too long and was stopped.' }
if (-not (Test-Path "$project\test.txt")) { throw "The test did not run. See $project\test.log" }
Get-Content "$project\test.txt"
if ($Shots -and $process.ExitCode -eq 0) {
    New-Item -ItemType Directory -Force "$root\bin\screenshots" | Out-Null
    Copy-Item "$project\Out\*.png" "$root\bin\screenshots" -Force
}
exit $process.ExitCode
