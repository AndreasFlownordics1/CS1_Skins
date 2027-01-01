# Runs the checks that need no running game: first the mod's own logic, then the finished mod against the game's assemblies.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
$panel = Get-Content "$PSScriptRoot\src\Skins\Panel.cs" -Raw
if ($panel -match 'while\s*\(\s*_list\.components\.Count') { throw 'The panel still waits for Unity to destroy a child, and that never finishes in the same frame.' }
if ($panel -notmatch 'RemoveUIComponent') { throw 'The panel does not take a child off the list before it is destroyed.' }
$controller = Get-Content "$PSScriptRoot\src\Skins\Controller.cs" -Raw
if ($controller -match 'CurrentTool = _tool') { throw 'Skins still takes the road tools away from the player.' }
if ($controller -notmatch 'SetActive') { throw 'A chosen look is not kept for the next upgrade or new segment.' }
if ($panel -notmatch 'eventMouseWheel') { throw 'The list in the panel cannot be scrolled.' }
if ($panel -notmatch 'm_Thumbnail') { throw 'The list does not show the picture that comes with the asset.' }
if ($panel -notmatch '_kit\.Field\(_root, Text\.Search') { throw 'The search field has no look of its own, so the player cannot see it.' }
if ($panel -notmatch 'UISlider') { throw 'The panel cannot set the distance of lights and trees.' }
if ($controller -notmatch 'SetDistance') { throw 'A chosen distance is not kept on the skin.' }
if ($panel -notmatch 'Distance\(PartKind\.Tree') { throw 'A new tree still forgets the distance that was set.' }
$manager = Get-Content "$PSScriptRoot\src\Skins\Manager.cs" -Raw
if ($manager -notmatch 'Applied\.Count == 0') { throw 'A city with no skins still walks every node.' }
$compat = Get-Content "$PSScriptRoot\src\Names\NetworkSkinManager.cs" -Raw
if ($compat -match 'public void Heard[\s\S]*Take\(\);') { throw 'One changed segment still rebuilds every skin in the city.' }
$draw = Get-Content "$PSScriptRoot\src\Skins\Draw.cs" -Raw
if ($draw -match 'info\.m_lanes\s*=') { throw 'A draw still writes the road type lanes.' }
$patches = Get-Content "$PSScriptRoot\src\Skins\Patches.cs" -Raw
if ($patches -match 'info\.m_segments\s*=') { throw 'RenderSegments still writes the road type pieces.' }
if ($patches -notmatch 'AfterDrawFinal') { throw 'A draw that throws does not put the thread back.' }
if ($patches -notmatch 'UseLook') { throw 'The draw does not read the skin through the road type.' }
if ($patches -notmatch 'BeforeUpgradeLook') { throw 'A road of the same kind cannot take a new look without being built again.' }
if ($patches -notmatch 'CannotUpgrade') { throw 'The game still refuses a new look on a road of the same kind.' }
if ($manager -notmatch 'Kinds\.Family') { throw 'A look chosen for a road does not reach its elevated pieces, bridges and tunnels.' }
if ($controller -notmatch 'CopyFrom') { throw 'The pipette does not copy the look of a segment.' }
if ($patches -notmatch 'NodeMaterialOf') { throw 'Hidden intersection markings are still drawn.' }
if ($patches -match 'm_nodeMesh') { throw 'Hiding the markings takes the surface of the junction away, and leaves a white hole.' }
if ($panel -notmatch 'ToggleFavourite') { throw 'The list cannot keep a favourite.' }
if ($manager -notmatch 'CS1_Skins_ACTIVE') { throw 'The last choice for a road is not kept in the city.' }
$pure = "$PSScriptRoot\src\Skins\Store.cs", "$PSScriptRoot\src\Skins\Text.cs", "$PSScriptRoot\src\Skins\Keep.cs"
$managed = Join-Path $Game 'Cities_Data\Managed'
& $csc /nologo /optimize+ /warn:4 "/reference:$managed\ColossalManaged.dll" "/out:$PSScriptRoot\bin\Tests.exe" $pure "$PSScriptRoot\tests\Tests.cs"
if ($LASTEXITCODE -ne 0) { throw 'The tests did not build.' }
& "$PSScriptRoot\bin\Tests.exe"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\tests\game\game.ps1" -Game $Game
exit $LASTEXITCODE
