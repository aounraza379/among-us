# AmongUs Theme Engine (`AmongUsChristmasTheme`)

![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-CI%20%26%20Release-2088FF?logo=githubactions&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-6.0%20%2F%208.0-512BD4)
![BepInEx](https://img.shields.io/badge/BepInEx-6%20IL2CPP-2EA44F)
![Reactor](https://img.shields.io/badge/Reactor-2.3.1-orange)
![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)

An open-source, production-quality **Switchable Theme Mod** for **Among Us** built on **BepInEx 6 (Unity IL2CPP)** and **Reactor**, featuring:
- **Happy New Year 2027** (`newyear2027`, default) — Streamer-grade overhaul for **Dropship Lobby** and **The Skeld (all 14 rooms + hallways)** powered by **runtime Scene-Anchor Grounding** (`SceneAnchorResolver`) so every prop snaps cleanly to real Unity walls, corners, tables, and consoles with zero floating or clipped objects.
- **Christmas** (`christmas`) — Original winter overhaul with falling snow, trees, string lights, wreaths, and presents (kept intact).
- **None (Vanilla)** (`none`) — Instant one-click switch back to vanilla Among Us visuals.

---

## Features

### 1. Switchable Theme System (`None` / `Christmas` / `Happy New Year 2027`)
- **Live In-Game Switching (`F9`)**: Press **`F9`** at any time in the Lobby or on The Skeld to open the **Theme Switcher & Inspector** and click **`None (Vanilla)`**, **`Christmas`**, or **`Happy New Year 2027`** — switches immediately with zero disk I/O and automatically persists your choice.
- **Persistent Config File**: Stored at `BepInEx/config/com.amonguschristmastheme.mod.cfg`:
  ```ini
  [General]
  ActiveTheme = newyear2027
  ```
  Valid values: `none`, `christmas`, `newyear2027`.

### 2. Happy New Year 2027 Theme (Lobby + The Skeld)
- **Global Atmosphere & VFX**:
  - Subtle **Midnight Celebration** edge vignette (transparent center so gameplay visibility stays 100% crisp).
  - Gentle falling golden confetti, champagne sparkles, and neon accents (`WeatherSystem`, capped at 140 particles, zero per-frame GC allocations).
  - **Outer-Space Window Fireworks**: Periodic colorful firework bursts visible in outer space through windows in **Cafeteria**, **Weapons**, **Navigation**, and **Shields**.
- **Dropship Lobby ("VIP Countdown Lounge")**:
  - Glowing `"2027"` neon/gold marquee sign centered cleanly above the top wall.
  - Royal crimson & gold **VIP carpet runner** aligned to the actual customization laptop (`background` layer so crewmates walk on top).
  - Gold & black **balloon clusters** anchored neatly in interior corners (`ysort` base pivot + gentle sway).
  - Animated festive fairy lights & bunting along the top frame + **party popper confetti burst** on lobby spawn.
- **The Skeld (All 14 Rooms + Hallways) — Runtime Scene-Anchor Grounding**:
  - **Cafeteria ("Times Square" Centerpiece)**: Suspended animated disco ball chandelier directly over `MeetingSpawnCenter` (`foreground` layer so players walk underneath), `"HAPPY NEW YEAR 2027"` upper-wall banner, flanking string lights, table-perimeter gold star floor decals, and corner balloons.
  - **Storage ("Party Supply Depot")**: Stacked firework crates, gift boxes, and gold-banded party prop barrels grounded beside real Storage consoles/corners.
  - **Navigation & Weapons ("Fireworks Observatory")**: Framed `"2027"` wall plaques, window star sparkles, and periodic distant outer-space fireworks.
  - **Admin, MedBay, Electrical, O2, Shields, Comms, Security, Upper Engine, Lower Engine, Reactor**: Framed `"2027"` golden wall plaques mounted on real upper-wall seams + safe corner balloon bouquets or gold star floor decals.
  - **Hallways & Corridors**: Overhead animated golden string lights connecting major rooms without obstructing movement.
- **Interactive Surprises & Streamer Flair**:
  - **Party Popper Confetti Bursts** on Lobby spawn, Game start, Emergency Meetings, and completing tasks (plus a `"Test Party Popper Burst"` button in `F9`).
  - Celebratory golden `"2027"` flair on **HUD**, **Emergency Meeting**, and **Victory / EndGame** screens.
- **Zero-Glitch Placement Guarantee (`SceneAnchorResolver`)**:
  - Every New Year 2027 prop resolves against live Unity `PlainShipRoom.roomArea` colliders, `ShipStatus.MeetingSpawnCenter`, `AllConsoles`, `AllVents`, and `Physics2D.OverlapCircleAll` wall checks — never half-clipped into walls, never floating in empty void, and never blocking doorways, vents, or task hitboxes.

### 3. Reusable Modular Theme Engine (`src/Core/`)
- `Core/ThemeEngine` (`ITheme`, `IThemeContext`, `ThemeManager`, `DepthSortUtility`, `ThemeConfigModels`, `InteractivePatches`)
- `Core/SpriteCache` — preloads all theme PNGs once at startup with zero runtime disk I/O.
- `Core/AnimationController` — `Time.deltaTime`-driven frame sequences, sway, and twinkle animations.
- `Core/WeatherSystem` — capped particle emitters for Christmas snow, New Year confetti, party popper bursts, and space window fireworks.
- `Core/DebugInspector` — `F9` Theme Switcher, live player coordinates, room detector, `skeld.json` hot-reload, `"Dump Scene Anchors"` logger, and `"Test Party Popper Burst"`.

---

## Prerequisites

1. **Among Us** (Steam PC version, 2025.4.15+ compatible IL2CPP build).
2. **BepInEx 6 Unity IL2CPP** (`6.0.0-be.735` or compatible BE build matching your Among Us executable).
3. **Reactor** (`2.3.1`+) installed into `BepInEx/plugins/Reactor.dll`.

---

## Installation

### Ubuntu Linux (Steam Proton) — Exact Copy-Paste Steps

> **Important:** Among Us runs through **Steam Proton** on Linux, so use the **Windows IL2CPP** build of BepInEx 6 + Reactor and set Steam's `WINEDLLOVERRIDES` launch option so Proton loads BepInEx's `winhttp.dll`.

1. Ensure **BepInEx 6 Unity IL2CPP** and **Reactor** are installed in your Among Us Steam directory:
   `~/.local/share/Steam/steamapps/common/Among Us/`

2. Extract `dist/AmongUsChristmasTheme-v1.1.0.zip` (from this repo or GitHub Releases) directly into your Among Us Steam directory:

```bash
unzip -o dist/AmongUsChristmasTheme-v1.1.0.zip -d ~/.local/share/Steam/steamapps/common/Among\ Us/
```

3. Verify the extracted layout:

```bash
ls -la ~/.local/share/Steam/steamapps/common/Among\ Us/BepInEx/plugins/AmongUsChristmasTheme/
ls -la ~/.local/share/Steam/steamapps/common/Among\ Us/BepInEx/plugins/AmongUsChristmasTheme/themes/newyear2027/assets/
ls -la ~/.local/share/Steam/steamapps/common/Among\ Us/BepInEx/plugins/AmongUsChristmasTheme/themes/christmas/assets/
```

4. Set the **Steam Launch Options** (Steam → Among Us → Properties → General → Launch Options):

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

5. Launch **Among Us** from Steam, host or join **The Skeld** (or Freeplay), and press **`F9`** anytime to switch between **None (Vanilla)**, **Christmas**, and **Happy New Year 2027**!

---

### Windows — Exact Copy-Paste Steps

```powershell
$AmongUsDir = "C:\Program Files (x86)\Steam\steamapps\common\Among Us"
Expand-Archive -Path ".\dist\AmongUsChristmasTheme-v1.1.0.zip" -DestinationPath $AmongUsDir -Force
```

---

## Building from Source & Running Tests (Ubuntu Linux / WSL2)

### Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Python 3.11+** with `pillow` and `numpy` (only needed if regenerating PNG assets)

### Build & Test Commands

```bash
dotnet restore AmongUsChristmasTheme.sln
dotnet build AmongUsChristmasTheme.sln -c Release --no-restore
dotnet test AmongUsChristmasTheme.sln -c Release --no-build
```

### Regenerating PNG Assets

```bash
python3 -m pip install pillow numpy
python3 tools/generate_assets.py          # Christmas sprites (9 PNGs)
python3 tools/generate_ny2027_assets.py   # Happy New Year 2027 sprites (16 PNGs)
```

---

## Antigravity Linux Build, Switch & Run Prompt

Copy-paste this prompt into Antigravity on your Ubuntu Linux machine to pull, build, install, switch themes, and launch cleanly:

```text
Build, install, and launch the AmongUsChristmasTheme v1.1.0 mod (with Happy New Year 2027 + Switchable Theme System) for Among Us (Steam + Proton) on this Ubuntu Linux machine:

1. Locate my Among Us Steam installation directory (check ~/.local/share/Steam/steamapps/common/Among Us, ~/.steam/steam/steamapps/common/Among Us, and any Steam libraryfolders.vdf paths). Verify BepInEx (winhttp.dll and BepInEx/plugins/) is present; if missing, stop and tell me.
2. Pull the latest main branch of https://github.com/aounraza379/among-us (or use the local clone), then either build from source (`dotnet restore && dotnet build -c Release && dotnet test -c Release --no-build`) or use `dist/AmongUsChristmasTheme-v1.1.0.zip`.
3. Install the compiled `AmongUsChristmasTheme.dll` and both `themes/christmas/` (skeld.json + 9 PNGs) and `themes/newyear2027/` (skeld.json + 16 PNGs) into `<Among Us>/BepInEx/plugins/AmongUsChristmasTheme/`.
4. Verify all 28 files exist and are non-empty (`AmongUsChristmasTheme.dll`, 2 `skeld.json` files, 9 Christmas PNGs, 16 New Year 2027 PNGs), and confirm Steam's localconfig.vdf for AppID 945360 contains `WINEDLLOVERRIDES="winhttp=n,b" %command%`.
5. Optional theme pre-selection: check `<Among Us>/BepInEx/config/com.amonguschristmastheme.mod.cfg` (`ActiveTheme = newyear2027`, or set to `christmas` / `none` if requested). Remind me I can also press F9 in-game to switch themes live or click "Dump Scene Anchors".
6. Launch Among Us via Steam (`steam steam://rungameid/945360 &`), wait a few seconds, and check `<Among Us>/BepInEx/LogOutput.log` to confirm `AmongUsChristmasTheme v1.1.0` loaded with 0 errors and preloaded all 25 cached textures.
```

## License

Licensed under the [MIT License](LICENSE) (2026).
