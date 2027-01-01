# Solarskin VR Mods

Free VR mods for PC games, with one small program to install, update, launch and remove them.

| Game | Mod | Status |
|---|---|---|
| **MudRunner** (Steam, Epic Games) | *MudRunner True VR*: true 3D stereo, 6DOF head tracking, VR controllers | Test version |
| **Sonic & All-Stars Racing Transformed** (Steam) | *Sonic Racing VR*: true 3D stereo, 6DOF, first person, steering with your hands. **Single-player only** | Test version |
| **Steep** (Steam, Ubisoft Connect) | *Steep VR*: true 3D stereo, 6DOF, motion controls | Test version |

### Kaspersky alert on the launcher: fixed
On January 1, 2027, Kaspersky detected `Solarskin_VR.exe` 1.03 and 1.04 as "Trojan-Dropper.MSIL.Agent". Kaspersky has confirmed that it was a false detection and now lists both files as clean.

If you still see the alert, update Kaspersky's databases, then download the launcher again from this page. Please don't disable your antivirus.

Official 1.04 SHA-256: `c40b29bcf944be9c8b127c311bf1670e92cd77d4e78f04bedbd8ab74b93cad8c`

## Install
1. Download `Solarskin_VR.exe` ([direct link](https://github.com/solarskin42/Solarskin-VR-Mods/raw/HEAD/downloads/installer-1.04/Solarskin_VR.exe)) and put it in a folder of your own, for example Documents.
2. Start it. It finds your games.
3. **Never started the game on this PC?** Press **Play flat** first, go to the main menu, then quit: the game must run once without the mod.
4. Press **Install mod**, connect your headset to the PC, then press **Play in VR**.

**Play flat**, or the game's own store as usual, starts the normal flat game without the mod. **Uninstall** removes exactly what was added.

Updates: the program checks this page when it starts, and checks the mod before each game. It asks first, unless you choose otherwise.

## Controls (all mods, every headset)
| Action | VR controllers | Keyboard |
|---|---|---|
| Recenter the view | Press both sticks briefly | Home |
| VR menu | Hold both sticks for 1 second | Insert |
| Steep and Sonic: 1st / 3rd person | X, short press (Full VR) | End |
| Game menu (Pause) | Left stick pressed + A. Steep without SteamVR: the left menu button also works | |
| MudRunner map | Left menu button. With SteamVR or Steam Link: left stick pressed + B | |

## Good to know
- The mods are **test versions** (0.8x) until players have confirmed that they work well: expect bugs. Press **Create diagnostic** and attach the zip to an [issue](https://github.com/solarskin42/Solarskin-VR-Mods/issues).
- **Sonic: single-player only.** Do not go to Matchmaking or any online game with the mod. The game may use Valve Anti-Cheat (VAC), whose bans are permanent. The mod does not block online play, so this is up to you. To play online, start the game with **Play flat** or from Steam: the mod is then not in the game.
- **Steep online**: the mod should also work online, but this is at your own risk. There is no guarantee that an account cannot be banned.
- **"Windows protected your PC"** (SmartScreen, "Unknown publisher"): this shows because the program is new and not signed yet. It is not a virus alert. If you downloaded it from this page and want to run it: **More info**, then **Run anyway**. If Windows names a threat instead, do not run it and open an [issue](https://github.com/solarskin42/Solarskin-VR-Mods/issues). If Smart App Control is on, Windows blocks the program.
- Requires Windows 10 (1903 or newer) or Windows 11, and a PC VR headset with OpenXR (Virtual Desktop, SteamVR, Meta Horizon Link, Pimax...). Tested on Windows 11 with a Quest 3 only.
- No game file is included. You need your own copy of each game. Not affiliated with the games' publishers.
- Free software (LGPL 2.1), except the NVIDIA and AMD libraries that come with Steep VR. Source code: the program in [installer-source](https://github.com/solarskin42/Solarskin-VR-Mods/tree/HEAD/installer-source), each mod as a zip next to its version in [downloads](https://github.com/solarskin42/Solarskin-VR-Mods/tree/HEAD/downloads).
- To play, only download `Solarskin_VR.exe`. The green **Code** button also downloads every old version (about 450 MB).

## Reuse
The code is free under LGPL 2.1: you may change it and share your version, with its source code. Please use another name and logo: "Solarskin VR Mods" and its logo are reserved for the official versions. A message before publishing, and a link to this page, are appreciated.

## Support my work
The mods are free. If you enjoy them, you can support my work on [Ko-fi](https://ko-fi.com/solarskin42).

Third-party licenses are in the `licenses` folder of each mod.
