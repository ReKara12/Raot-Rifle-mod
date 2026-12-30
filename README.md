# RAOT Rifle Mod for Linux

A BepInEx mod for the native Linux version of RAOT. It adds a 4th weapon class to RAOT v2.086: a bolt-action rifle with its own model, animations and sounds.

No Wine or Proton needed. The rifle, its rules and its network messages are the same as in the Windows version, so Linux and Windows players can play in the same match.
The Windows version is on the [main branch](https://github.com/ReKara12/Raot-Rifle-mod/tree/main).

Made by **EfendiRe**. Not affiliated with the RAOT team.

![Aiming, reloading and the rifle on the back](docs/ingame.jpg)

## What it adds

**The rifle**
- Bolt-action rifle, 1 round loaded and 5 spare, 160 m range
- One bullet at 180 m/s. Like the Thunder Spear, the server spawns it and decides the hits, so lead moving targets
- Two bars like the other weapons: left fires when it is full, right zooms in
- Draw it or put it on your back whenever you want. No hooks while it is in your hands
- Rolls, dashes, slides and landings keep the rifle in your hands
- Run, jump, dodge and use gas while reloading

**Look and sound**
- Own 3D model with a working bolt, a strap that fits every character and spare clips on the leg
- 45 animations for idle, running, air, aiming, firing and reloading
- The empty clip flies out after a shot
- Own shot and bolt sounds
- A glint shows at the muzzle while a rifle player zooms, so others can spot them

**In the menus**
- 4th card in the weapon select and Swap Weapon menus (key 4)
- Rifle icon on the team cards, own kill and parry icons in the kill feed
- Host menu → Team Settings: allow or block the rifle per team, see its ammo, set its weapon limit
- Weapon and refill stations work like they do for the other weapons

![The rifle in the weapon select menu](docs/weapon_select.jpg)

## Install

You need the Linux version of RAOT 2.086 (`raot_2.086_linux.tar.gz` from [itch.io](https://roarkdev.itch.io/raot-build)) and a 64-bit Intel or AMD computer.

1. Close RAOT.
2. On this branch click **Code → Download ZIP** and extract it to a new folder (not into the game folder).
3. Open a terminal in that folder and run:
   ```
   sh install.sh
   ```
   It looks for the game in your home folder. If it does not find it, give it the folder: `sh install.sh "/path/to/raot 2.086"`
4. Start the game with `RaotRifle.sh` in the game folder. Starting `raot` itself runs the game without the mod.

The mod loader and its .NET runtime are included and stay in the game folder. Nothing else has to be installed.
The first start needs internet and takes about a minute.
To update, download the new version and run `install.sh` again.
To remove it, run `RaotRifle/uninstall.sh` in the game folder.

**Steam:** Games → Add a Non-Steam Game → Browse → pick `RaotRifle.sh`. Do not force a compatibility tool.

## Controls

| Key | Action |
|---|---|
| F | Draw the rifle / put it on your back |
| Hold left click | Fill the left bar, fires when it is full |
| Hold right click | Fill the right bar and zoom in |
| Reload | Load the next round (not while hooked) |

## Playing online

- The rifle works on any server that is hosted with the mod: offline, LAN or online.
- Linux and Windows players can join each other.
- Everyone in the match needs the mod. Players without it lose the connection when they see a rifle.
- On servers hosted without the mod the rifle card is shown as not allowed.
- Some servers run the host version. It kicks players without the mod or with a version older than v1.1.0, so keep it up to date.
- Lobby presets saved without the rifle turn it off. Switch it on in Team Settings again.

Questions and bug reports: [Discord](https://discord.gg/ZeZyVCRKsq). Please send `BepInEx/LogOutput.log` and `~/.config/unity3d/RoarkInc/raot/Player.log` with a report.

## Building

- `src/RaotRifle`: the source shared with the Windows version (C#). Linux-only lines are inside `#if LINUX`.
- `src/RaotRifle_Linux/Mod`: compiles the shared source for BepInEx 6 and adds the Linux-only hooks
- `src/RaotRifle_Linux/Fix`: a BepInEx patcher that fixes the loader's crashes in RAOT's Linux version
  ```
  export BEPINEX_DIR="/path/to/raot 2.086"
  dotnet build src/RaotRifle_Linux/Fix -c Release
  dotnet build src/RaotRifle_Linux/Mod -c Release
  ```
  `BEPINEX_DIR` is a game folder where the mod is installed and was started once, because BepInEx creates the game's libraries on the first start.
- `install.sh`, `files/`: the installer and the files it copies into the game folder
  (BepInEx 6, the mod and its model, animations, icons and sounds). See `THIRD_PARTY_NOTICES.txt`.

## Rights and credit

**All rights to this mod belong to EfendiRe.**

If you use this mod or any part of it somewhere else (code, model, animations, icons), you must credit **EfendiRe** and link to this page:

> RAOT Rifle Mod by EfendiRe - https://github.com/ReKara12/Raot-Rifle-mod

This does not cover third-party parts: BepInEx, .NET and the CC0 sound recordings keep their own licenses (see `THIRD_PARTY_NOTICES.txt`), and RAOT belongs to its developers.
