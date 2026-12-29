# Steep VR (MonModVR)

Free 6DOF VR mod for **Steep** (PC, DirectX 11), based on SteepVR 0.1.0 by farmerarmor (shared with his permission).
Not affiliated with Ubisoft. No game file is distributed.

> Steep is mostly an online game. The mod should also work online, but you use it at your own risk: there is no guarantee that an account cannot be banned.

## Requirements
- Steep from Steam or Ubisoft Connect (a purchase from Epic Games runs through Ubisoft Connect).
- An Internet connection: offline, Steep only offers free roam and your own races.
- Windows 10 (1903 or newer) or Windows 11.
- A PC VR headset and its OpenXR software: Virtual Desktop, SteamVR, Meta Horizon Link, Pimax... Tested: Quest 3 with Virtual Desktop (VDXR), Steam Link and Meta Horizon Link.
- NVIDIA RTX card for DLSS. On other cards the mod uses FSR by itself. FSR 4 and 3.1 need Microsoft Visual C++ 2015-2022 (x64); without it, the mod uses FSR 2.2.

## Play
**First time**: start the game once without the mod (**Play flat**), go to the main menu, then quit. This creates the game's settings files.
Then connect the headset to the PC, close Steep, and press **Play in VR** in Solarskin VR Mods.
Started with **Play flat**, or from Steam or Ubisoft Connect as usual, Steep stays the normal flat game.

## Two displays
- **Full VR**: you stand on the mountain, with 6DOF head tracking (default).
- **Cinema Mode**: the game on a large screen, inside VR. The main menu, the map and the binoculars use it by themselves.

## Keys
| Key | Action |
|---|---|
| Insert, or L3 + R3 held 1 s | Open / close the VR menu |
| L3 + R3, short press | Recenter the view and your hands (hold the controllers in front of you, wrists straight) |
| Home | Full VR / Cinema Mode |
| End, or X (short press, Full VR) | 1st / 3rd person |
| F8 | Capture both eyes |

VR menu: aim with a controller, trigger = click, grip = move the menu. Tabs: VIEW, COMFORT, MOTION, GRAPHICS.

## VR controllers
They replace an Xbox gamepad (a real one still works): sticks, A / B / X / Y and triggers are the same, grips = LB / RB,
left menu button = Start (short) or Back (held 0.6 s), left stick pressed and pushed = D-pad.
**L3 + A** = Start and **L3 + B** = Back on every controller: with SteamVR and Steam Link, the menu button opens SteamVR's own menu.
 Only Touch controllers have been tested.

**Motion Controls** (Full VR, on by default):
- **Ski, snowboard**: hold both grips to go, open both to brake. Lean the controllers to turn, crouch to speed up, raise both hands quickly to jump.
- **Paraglider, parachute**: hold a grip and pull down. One side turns, both sides brake.
- **Wingsuit, Rocket Wing**: *Superman* (fists forward, hold both grips, tilt to steer) or *Controller* (arms out, one hand higher than the other).
- **Take-off** always uses the left stick pushed forward. **L3 + grip** = LB / RB at once, in every sport.

## Troubleshooting
- **Steep is frozen**: run `Arreter-Steep.cmd` in the mod folder, then start again.
- **Same graphics card message** (laptops): Windows Settings > System > Display > Graphics, add `steep.exe`, choose High performance.
- **Black screen or very low performance**: turn off OpenXR Toolkit and overlays (Afterburner, RivaTuner, ReShade, Discord...), update the graphics driver, keep only one VR mod for Steep.
- **Gamepad seen as keyboard and mouse** (Steam): in Steam Big Picture, Settings > Controller, untick your controller type.
- **Blurry image on Quest Pro** (Virtual Desktop): turn off Foveated Streaming.
- Anything else: press **Create diagnostic** in Solarskin VR Mods and send the zip.

## Credits and license
NVIDIA DLSS and AMD FidelityFX FSR: see `THIRD_PARTY.md` and the `licenses` folder. NVIDIA, the NVIDIA logo and NVIDIA DLSS are trademarks and/or registered trademarks of NVIDIA Corporation in the U.S. and other countries.
AnvilNext 2.0 research: Firejumper93, mutars (anvilengine2vr), farmerarmor (SteepVR, ACUnityVR). License: LGPL 2.1, like SteepVR; `SteepVRDlss.dll`, the only file with NVIDIA code, is separate (MIT) and optional.
Source code: `steep-source` zip, next to this version on https://github.com/solarskin42/Solarskin-VR-Mods
