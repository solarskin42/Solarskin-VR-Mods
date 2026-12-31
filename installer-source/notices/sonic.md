# Sonic Racing VR

Sonic & All-Stars Racing Transformed in VR: true 3D stereo and 6DOF head tracking, behind the car or in the driver's seat. The gameplay does not change.
Not affiliated with SEGA or Sumo Digital.

## Play
**First time**: start the game once without the mod (**Play flat**), go to the main menu, then quit. This creates the game's settings file.
Then connect the headset to the PC and press **Play in VR** in Solarskin VR Mods. The game starts through Steam.
Started with **Play flat**, or from Steam as usual, the game stays the normal flat game.

**Single-player only.** Do not go to Matchmaking or any online game with the mod. The game may use Valve Anti-Cheat (VAC), whose bans are permanent. The mod does not block online play, so this is up to you.
To play online, use **Play flat** or start the game from Steam: the mod is then not in the game.
Split screen has not been tested.

## Keys
| Key | Action |
|---|---|
| LS + RS, short press, or Home | Recenter the view |
| LS + RS held 1 second, or Insert | Open / close the VR menu |
| X (VR controllers), or End | 3rd / 1st person |

## VR menu
Aim with a controller, trigger = click, grip = move the menu. Without lasers: D-pad or left stick, A, B, LB / RB. Keyboard: arrows, Enter, Esc, Page Up / Page Down.
- **VIEW**: recenter, Full VR or Cinema Mode, 3rd or 1st person, body, camera position, world scale, game HUD.
- **COMFORT**: level horizon, heading (Driver, or Track: the view stays along the track when the car drifts), shake, jump motion, speed lines, vignette, left-handed.
- **MOTION**: VR controllers, your hands or the driver's, steering wheel, flight controls.
- **GRAPHICS**: resolution, anti-aliasing, sharpening, shadows, texture filter, Visor Effects (drops on your visor: water, lava, slime), tone (ready-made looks, and User for your own values), Half Rate.

## VR controllers
They act as an Xbox gamepad, rumble included: sticks, triggers and buttons are the same. LS + A = Start (pause), LS + B = Back.
**First person**: hold the grips to take the steering wheel and turn it. In flight, push your hands to go down, pull them to go up.
**Handlebar** (Knuckles, Gum, Beat, Metal Sonic, Joe Musashi, and Ryo on water): left hand forward and right hand back to turn right, the other way round to turn left.
**Reins or levers** (Gilius, Dr. Eggman, and Team Fortress on water): pull the right hand towards you to turn right, the left hand to turn left.
In the game's own menus, aim and pull a trigger: the laser is the mouse.

## Files and troubleshooting
- The mod adds one file to the game, `d3d9.dll`, only while it runs in VR, and puts the game's graphics settings back when the game closes. If the PC stopped during a VR game, press **Play in VR** once and quit: everything is put back.
- Settings are in `SonicVR.ini`, read when the game starts. Updates keep your values.
- Problem: press **Create diagnostic** in Solarskin VR Mods and send the zip.

Free software, LGPL 2.1 (`LICENSE`). Components: MinHook (BSD), OpenXR SDK (Apache 2.0), SMAA (MIT). Sharpening based on FidelityFX CAS (AMD, MIT license).
