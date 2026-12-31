# AmongUs Theme Engine (`AmongUsChristmasTheme`)

![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-CI%20%26%20Release-2088FF?logo=githubactions&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-6.0%20%2F%208.0-512BD4)
![BepInEx](https://img.shields.io/badge/BepInEx-6%20IL2CPP-2EA44F)
![Reactor](https://img.shields.io/badge/Reactor-2.3.1-orange)
![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)

An open-source, production-quality **Switchable Theme Mod** for **Among Us** built on **BepInEx 6 (Unity IL2CPP)** and **Reactor**, featuring:
- **Happy New Year 2027** (`newyear2027`, default) — Streamer-grade overhaul for **Dropship Lobby** and **The Skeld (all 14 rooms + hallways)** powered by **runtime Scene-Anchor Grounding** (`SceneAnchorResolver`), live **10s Midnight Countdown (`F10`)**, **Sabotage-Reactive Atmosphere**, and **Party Popper Celebration Bursts**.
- **Christmas** (`christmas`) — Upgraded in **v1.2.0** to the same **runtime `SceneAnchorResolver`** across **Dropship Lobby** and **all 14 Skeld rooms + hallways** with zero clipping/floating, falling snow, snow-sparkle celebration bursts, and sabotage-reactive festive lights.
- **None (Vanilla)** (`none`) — Instant one-click switch back to vanilla Among Us visuals.

---

## Features (v1.2.0)

### 1. Switchable Theme System (`None` / `Christmas` / `Happy New Year 2027`)
- **Always-Visible On-Screen Theme Switcher + `F8` / `F9` Hotkeys**: Click the top-right **`Themes: ...`** button (or press **`F8`** / **`F9`**) in the Main Menu, Dropship Lobby, Freeplay, or live matches to switch themes immediately with zero disk I/O and automatic config persistence.
- **Persistent Config File**: Stored at `BepInEx/config/com.amonguschristmastheme.mod.cfg`:
  ```ini
  [General]
  ActiveTheme = newyear2027
  ```
  Valid values: `none`, `christmas`, `newyear2027`.

### 2. Streamer & Interactive Features (Works for Both Themes!)
- **Live 10s Midnight Countdown (`F10` or One-Click Button)**:
  - Press **`F10`** anytime (or click **`Start 10s Midnight Countdown (F10)`** in the Theme Switcher) to display a bold on-screen countdown (`10... 9... ... 1... HAPPY NEW YEAR 2027!` or `MERRY CHRISTMAS!`) followed by a **4.5-second Grand Finale** with multi-wave confetti / snow-sparkle bursts, simultaneous outer-space fireworks across all windows, and a pulsing celebratory banner.
- **Sabotage-Reactive Atmosphere**:
  - **Lights Sabotaged**: Festive string lights, neon `2027` plaques, marquees, wreaths, and disco balls subtly glow and pulse brighter in the dark, restoring immediately when Lights are fixed.
  - **Reactor / O2 Sabotaged**: Subtle pulsing red emergency tint along the screen edges that clears immediately once resolved.
  - **Live Status**: Active sabotages (`Lights`, `Reactor`, `O2`, `Comms`) are also shown live inside the Inspector window.
- **Interactive Celebration Moments**:
  - Automatic festive micro-bursts on **Lobby spawn**, **Game start**, **Task completion**, **Emergency Meetings** (with themed meeting banners/wreaths), and **Victory / EndGame screens** — golden party poppers in **Happy New Year 2027**, icy snow sparkles in **Christmas**.

### 3. Runtime Scene-Anchor Grounding (`Core/ThemeEngine/SceneAnchorResolver`)
- Shared across **both** **Christmas** and **Happy New Year 2027** for **Dropship Lobby** and **all 14 Skeld rooms + 6 major corridors**:
  - Anchors props to live Unity `PlainShipRoom.roomArea` colliders, `ShipStatus.MeetingSpawnCenter`, `AllConsoles`, `AllVents`, `LobbyBehaviour.SpawnPositions`, and `Physics2D` wall raycasts.
  - Raycast-bounded `hallway_midpoint` snapping ensures overhead corridor string lights (including angled/L-shaped corridors like `Weapons ↔ Navigation` and `Cafeteria ↔ Weapons`) stay strictly inside walkable hallway bounds and never drift into hull walls or outer space.

### 4. Reusable Modular Theme Engine (`src/Core/`)
- `Core/ThemeEngine` (`ITheme`, `IThemeContext`, `ThemeManager`, `SceneAnchorResolver`, `DepthSortUtility`, `ThemeConfigModels`, `MidnightCountdownState`, `SabotageDetector`, `InteractivePatches`)
- `Core/SpriteCache` — preloads all 25 theme PNGs once at startup with zero runtime disk I/O.
- `Core/AnimationController` — `Time.deltaTime`-driven frame sequences, sway, twinkle, and sabotage-reactive luminous glow.
- `Core/WeatherSystem` — capped particle emitters for Christmas snow, snow-sparkle bursts, New Year confetti, party popper bursts, and multi-window outer-space fireworks.
- `Core/DebugInspector` — always-visible Theme Switcher button, `F8`/`F9` Inspector, `F10` Midnight Countdown HUD, emergency sabotage edge tint, `skeld.json` hot-reload, `"Dump Anchors"`, and `"Test Celebration Burst"`.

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

2. Extract `dist/AmongUsChristmasTheme-v1.2.0.zip` (from this repo or GitHub Releases) directly into your Among Us Steam directory:

```bash
unzip -o dist/AmongUsChristmasTheme-v1.2.0.zip -d ~/.local/share/Steam/steamapps/common/Among\ Us/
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

5. Launch **Among Us** from Steam, host or join **The Skeld** (or Freeplay), click **`Themes: ...`** (or press **`F8`** / **`F9`**) to switch themes anytime, and press **`F10`** for the **10s Midnight Countdown**!

---

### Windows — Exact Copy-Paste Steps

```powershell
$AmongUsDir = "C:\Program Files (x86)\Steam\steamapps\common\Among Us"
Expand-Archive -Path ".\dist\AmongUsChristmasTheme-v1.2.0.zip" -DestinationPath $AmongUsDir -Force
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
Build, install, and launch the AmongUsChristmasTheme v1.2.0 mod (with SceneAnchorResolver-upgraded Christmas + Happy New Year 2027, Live F10 Midnight Countdown, Sabotage-Reactive Atmosphere, and Celebration Bursts) for Among Us (Steam + Proton) on this Ubuntu Linux machine:

1. Locate my Among Us Steam installation directory (check ~/.local/share/Steam/steamapps/common/Among Us, ~/.steam/steam/steamapps/common/Among Us, and any Steam libraryfolders.vdf paths). Verify BepInEx (winhttp.dll and BepInEx/plugins/) is present; if missing, stop and tell me.
2. Pull the latest main branch of https://github.com/aounraza379/among-us (or use the local clone), then either build from source (`dotnet restore && dotnet build -c Release && dotnet test -c Release --no-build`) or use `dist/AmongUsChristmasTheme-v1.2.0.zip`.
3. Install the compiled `AmongUsChristmasTheme.dll` and both `themes/christmas/` (skeld.json + 9 PNGs) and `themes/newyear2027/` (skeld.json + 16 PNGs) into `<Among Us>/BepInEx/plugins/AmongUsChristmasTheme/`.
4. Verify all 28 files exist and are non-empty (`AmongUsChristmasTheme.dll`, 2 `skeld.json` files, 9 Christmas PNGs, 16 New Year 2027 PNGs), and confirm Steam's localconfig.vdf for AppID 945360 contains `WINEDLLOVERRIDES="winhttp=n,b" %command%`.
5. Optional theme pre-selection: check `<Among Us>/BepInEx/config/com.amonguschristmastheme.mod.cfg` (`ActiveTheme = newyear2027`, or set to `christmas` / `none` if requested). Remind me I can click the on-screen "Themes" button (or press F8/F9) to switch themes live, and press F10 anytime to start the 10s Midnight Countdown!
6. Launch Among Us via Steam (`steam steam://rungameid/945360 &`), wait a few seconds, and check `<Among Us>/BepInEx/LogOutput.log` to confirm `AmongUsChristmasTheme v1.2.0` loaded with 0 errors and preloaded all 25 cached textures.
```

## License

Licensed under the [MIT License](LICENSE) (2026).
