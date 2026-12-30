# RAOT Rifle Mod

A MelonLoader mod that adds a 4th weapon class to RAOT v2.086: a bolt-action rifle with its own model, animations and sounds.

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

1. Close RAOT.
2. Click **Code → Download ZIP** on this page.
3. Extract the zip to a new folder (not into the game folder).
4. Run `Install.bat` from that folder and pick the folder that contains `raot.exe`.
   If the game is in Program Files, right-click `Install.bat` → Run as administrator.

It installs MelonLoader 0.5.7 if you don't have it yet.
The first launch needs internet and takes a few minutes.
To update, download the new version and run `Install.bat` again.
To remove it, run `RaotRifle\Uninstall.bat` in the game folder.

Works on its own or together with the [RAOT Performance Mod](https://github.com/ReKara12/Raot-Performance-Mod).

## Linux

The mod also works on the native Linux version of RAOT, no Wine or Proton needed.
Download it from the [Linux branch](https://github.com/ReKara12/Raot-Rifle-mod/tree/linux-branch-of-the-mod) and follow the install steps there.
Linux and Windows players can play in the same match.

## Controls

| Key | Action |
|---|---|
| F | Draw the rifle / put it on your back |
| Hold left click | Fill the left bar, fires when it is full |
| Hold right click | Fill the right bar and zoom in |
| Reload | Load the next round (not while hooked) |

## Playing online

- The rifle works on any server that is hosted with the mod: offline, LAN or online.
- Everyone in the match needs the mod. Players without it lose the connection when they see a rifle.
- On servers hosted without the mod the rifle card is shown as not allowed.
- Some servers run the host version. It kicks players without the mod or with a version older than v1.1.0, so keep it up to date.
- Lobby presets saved without the rifle turn it off. Switch it on in Team Settings again.

Questions and bug reports: [Discord](https://discord.gg/ZeZyVCRKsq). Please send `MelonLoader\Latest.log` with a report.

## Building

- `src/RaotRifle`: C# (.NET Framework 4.7.2), references the game's MelonLoader 0.5.7 assemblies
  ```
  dotnet build -c Release -p:RaotDir="C:\path\to\RAOT"
  ```
- `Install.bat`, `scripts/`, `files/`: the installer and the files it copies into the game folder
  (MelonLoader 0.5.7, the mod and its model, animations, icons and sounds). See `THIRD_PARTY_NOTICES.txt`.

## Rights and credit

**All rights to this mod belong to EfendiRe.**

If you use this mod or any part of it somewhere else (code, model, animations, icons), you must credit **EfendiRe** and link to this page:

> RAOT Rifle Mod by EfendiRe - https://github.com/ReKara12/Raot-Rifle-mod

This does not cover third-party parts: MelonLoader and the CC0 sound recordings keep their own licenses (see `THIRD_PARTY_NOTICES.txt`), and RAOT belongs to its developers.
