# Solarskin VR Mods: source code of the program

Source code of `Solarskin_VR.exe` 1.04, the program that installs, updates, launches and removes the mods.
License: LGPL 2.1 (see `LICENSE`). Comments are in French.

## Build it yourself
Double-click `Build.cmd`. It uses the C# compiler that comes with Windows: nothing to install. Result: `build\Solarskin_VR.exe`.
The file is not identical byte for byte to the download, because the compiler writes the date and a new identifier in it.

## What is inside
| Path | Content |
|---|---|
| `src` | The program: window, stores (Steam, Ubisoft Connect, Epic Games), install and uninstall, updates, diagnostic |
| `jeux` | One description per game: files of the mod, known game versions, logs |
| `notices` | The read me of each mod |
| `outils\Atelier.cs` | Automatic tests, and the tool that prepares the packages |
| `Compiler.cmd` | The full build: tests, packages and published files. It also needs the folders of the three mods |

The source code of the mods is a zip next to each version, in `downloads`.
