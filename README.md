# CS1_Skins

A mod for Cities: Skylines 1 that changes the look of one road at a time. Pick a stretch of a road, a track or a path and give it other pillars, lights, trees, wires, ground or color. The rest of the city keeps the look it had.

[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865344199)

![Skins](workshop/PreviewImage.png)

## What is here

This is the source code of version 0.2.0, the same that comes with the mod on the Workshop.

| Folder | What it holds |
| --- | --- |
| `src/Skins` | The mod, in C# 3 |
| `src/Names` | A small second file with the names of Network Skins, so that mods made for it find this one |
| `tests` | What checks the mod, run by `test.ps1` |
| `workshop` | What belongs to the Workshop page. `WORKSHOP.txt` has the text of the page |

Almost every file begins by telling what it is for. Good places to start: `Controller.cs` ties the parts together, `Patches.cs` is the only file that knows Harmony, and `Record.cs` reads and writes the looks in a city.

## Build it

You need the game and the C# compiler from .NET Framework 3.5, and a subscription to Harmony on the Workshop.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

If the game is not in `C:\Program Files (x86)\Steam`, add `-Game` with the path to the folder `Cities_Skylines` and `-Workshop` with the path to `workshop\content\255710`.

To use your own build, close the game and copy `bin\CS1_Skins\CS1_Skins.dll` and `bin\CS1_Skins\NetworkSkins.dll` to `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CS1_Skins`. Then turn the copy from the Workshop off in Content Manager.

## How it was made

Most of the code was written with AI (Claude).

The idea comes from [Network Skins](https://github.com/boformer/NetworkSkins) by boformer and TPB, kept going as Network Skins Continued by Smeulf. This mod uses its names, the form it keeps in a city, and some of its rules, under the MIT license. See [THIRD-PARTY.txt](THIRD-PARTY.txt).

If something here needs credit and does not have it, please open an issue.
