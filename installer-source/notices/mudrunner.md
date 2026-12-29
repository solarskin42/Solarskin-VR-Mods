# MudRunner True VR

MudRunner in VR: true 3D stereo and 6DOF head tracking, in the cabin and outside. The gameplay does not change.
Not affiliated with Focus Entertainment or Saber Interactive.

## Play
**First time**: start the game once without the mod (**Play flat**), go to the main menu, then quit. This creates the game's settings files.
Then connect the headset to the PC and press **Play in VR** in Solarskin VR Mods.
Started with **Play flat**, or from Epic Games or Steam as usual, MudRunner stays the normal flat game: the mod remains off.

## Keys
| Key | Action |
|---|---|
| LS + RS, short press | Recenter the view |
| LS + RS held 1 second, or Insert | Open / close the mod menu |
| Home | Cinema screen / stereo |
| End | Recenter the view |

Menus, loading screens, the map and challenge messages go to the cinema screen by themselves.
The garage, the station and the Pause menu stay in 3D when a VR controller is on; with an Xbox gamepad only, they use the cinema screen.

## Mod menu
Gamepad: D-pad or left stick to choose, A to confirm, B to close, LB / RB to change tab. VR controllers: aim, trigger = click, grip = move the menu.
- **VIEW**: recenter, Full VR or Cinema Mode, camera height and forward offset (separate for the cabin and outside).
- **COMFORT**: cabin smoothing, vignette.
- **MOTION**: VR controllers on / off, and what each button does.
- **GRAPHICS**: anti-aliasing (TAA), sharpening, tone, Sky Glow.

## VR controllers
They act as an Xbox gamepad, rumble included: sticks, triggers and A B X Y are the same, grips = LB / RB,
left menu button = Back (the map), left stick pressed + A = Start (the game menu). SteamVR and Steam Link keep the menu button
for themselves: use left stick pressed + B for the map. Left stick pressed and pushed = D-pad.
In menus and on 3D markers (winch, trailer, loading, truck): aim, one press shows the laser, the next one clicks. In the cabin, your head looks around, not the right stick.

## Files and troubleshooting
- The mod adds one file to the game, `d3d9.dll`. Uninstall it from Solarskin VR Mods.
- Settings are in `MudRunnerVR.ini`, read when the game starts. Updates keep your values.
- Problem: press **Create diagnostic** in Solarskin VR Mods and send the zip.
- Tested with the Epic Games version. The Steam version is supported by signatures but has not been tested yet.

Free software, LGPL 2.1 (`LICENSE`). Source code: `mudrunner-source-<version>.zip`, next to this version on https://github.com/solarskin42/Solarskin-VR-Mods
Ideas from Snowrunner-VR (Timguin, MIT license). Components: MinHook (BSD), OpenXR SDK (Apache 2.0). Sharpening based on FidelityFX CAS (AMD, MIT license).
