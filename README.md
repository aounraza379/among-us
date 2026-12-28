# AmongUsChristmasTheme

![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-CI%20%26%20Release-2088FF?logo=githubactions&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-6.0%20%2F%208.0-512BD4)
![BepInEx](https://img.shields.io/badge/BepInEx-6%20IL2CPP-2EA44F)
![Reactor](https://img.shields.io/badge/Reactor-2.3.1-orange)
![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)

An open-source, production-quality **Christmas Theme Mod** for **Among Us** built on **BepInEx 6 (Unity IL2CPP)** and **Reactor**, powered by a clean, reusable **Theme Engine** (`Core/ThemeEngine`) so future seasonal or custom themes (Halloween, Zombies, etc.) plug in cleanly without modifying core engine code.

---

## Features

- **YouTuber-Grade Christmas Overhaul for The Skeld & Lobby**:
  - Hand-crafted Among Us–style 2D Christmas sprites (`100` PPU, `FilterMode.Bilinear`, thick `#1B1F2A` outlines, 2-tone cell shading, RGBA transparency): decorated Christmas trees, 3-frame animated string lights, wrapped presents, door wreaths, snowdrifts, icicles, and snowflakes.
  - Decorates **all 7 core Skeld rooms** (`Cafeteria`, `Admin`, `Weapons`, `Navigation`, `MedBay`, `Electrical`, `Storage`), plus the **Dropship Lobby** (`LobbyBehaviour.Start`) and a non-intrusive **HUD festive accent** (`HudManager.Start`).
- **Reusable Modular Theme Engine (`src/Core/`)**:
  - `Core/ThemeEngine` (`ITheme`, `IThemeContext`, `ThemeManager`, `DepthSortUtility`, `ThemeConfigModels`) — clean plugin-agnostic lifecycle and room-validated JSON prop spawning.
  - `Core/SpriteCache` — preloads and caches all PNG textures once at plugin startup (`BasePlugin.Load()`) with zero disk I/O in `Update()` or `ShipStatus.Awake()`.
  - `Core/AnimationController` — `Time.deltaTime`-driven frame sequences, gentle sway, and twinkle animations with automatic pruning of destroyed Unity targets.
  - `Core/WeatherSystem` — single lightweight `ParticleSystem` for falling snow (`maxParticles = 120`, camera-following XY at `z = 0`, zero per-frame allocations).
  - `Core/DebugInspector` — `F9`-toggled in-game IMGUI window showing live player coordinates, current Skeld room, spawned prop/animation counts, and one-click `skeld.json` hot-reload.
- **Proper Among Us `YSort` Depth Layering**:
  - Props on the `ysort` layer compute `z = y / 1000f` around trunk/base pivots so crewmates walk naturally **behind** tree tops and **in front of** tree bases, while `background` (`zBias = +0.05f`, `sortingOrder = 0`) and `foreground` (`zBias = -0.05f`, `sortingOrder = 50`) props stay cleanly ordered.
- **Public NuGet Builds & Automated Test Suite**:
  - Compiles strictly against public NuGet packages (`AmongUs.GameLibs.Steam`, `BepInEx.Unity.IL2CPP`, `Reactor`) with zero local game files required.
  - Automated xUnit test suite validates `skeld.json` schema and room bounds, inspects PNG `IHDR`/`IDAT` alpha & dimensions, verifies `YSort` math, and statically enforces zero runtime disk I/O in hot paths.

---

## Prerequisites

1. **Among Us** (Steam PC version, 2025.4.15+ compatible IL2CPP build).
2. **BepInEx 6 Unity IL2CPP** (`6.0.0-be.735` or compatible BE build for `win-x86` / `win-x64` matching your Among Us executable).
3. **Reactor** (`2.3.1`+) installed into `BepInEx/plugins/Reactor.dll`.

---

## Installation

### Ubuntu Linux (Steam Proton) — Exact Copy-Paste Steps

> **Important:** Among Us runs through **Steam Proton** on Linux, so you must use the **Windows IL2CPP** build of BepInEx 6 + Reactor and configure Steam's `WINEDLLOVERRIDES` launch option so Proton loads BepInEx's `winhttp.dll`.

1. Install **BepInEx 6 Unity IL2CPP** (matching your Among Us architecture) and **Reactor** into your Among Us Steam directory:
   `~/.local/share/Steam/steamapps/common/Among Us/`

2. Download `AmongUsChristmasTheme-v1.0.0.zip` (or `AmongUsChristmasTheme-v1.0.0-linux-proton.zip`) from the [Releases](../../releases) page (or use `dist/AmongUsChristmasTheme-v1.0.0.zip` from this repo), then extract it directly into your Among Us Steam directory:

```bash
cd ~/.local/share/Steam/steamapps/common/Among\ Us/
unzip -o ~/Downloads/AmongUsChristmasTheme-v1.0.0.zip -d ~/.local/share/Steam/steamapps/common/Among\ Us/
```

3. Verify the extracted layout inside your game directory:

```bash
ls -la ~/.local/share/Steam/steamapps/common/Among\ Us/BepInEx/plugins/AmongUsChristmasTheme/
ls -la ~/.local/share/Steam/steamapps/common/Among\ Us/BepInEx/plugins/AmongUsChristmasTheme/themes/christmas/
```

You should see `AmongUsChristmasTheme.dll`, `themes/christmas/skeld.json`, and `themes/christmas/assets/*.png`.

4. Set the **Steam Launch Options**:
   - Open **Steam** → Right-click **Among Us** → **Properties...** → **General** → **Launch Options**
   - Paste this exact line:

```text
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

5. Launch **Among Us** from Steam. Check `BepInEx/LogOutput.log` for:
   `AmongUsChristmasTheme v1.0.0 loaded successfully (Theme: 'christmas').`

---

### Windows — Exact Copy-Paste Steps

1. Install **BepInEx 6 Unity IL2CPP** and **Reactor** (`BepInEx\plugins\Reactor.dll`) into your Among Us Steam folder:
   `C:\Program Files (x86)\Steam\steamapps\common\Among Us\`

2. Download `AmongUsChristmasTheme-v1.0.0.zip` (or `AmongUsChristmasTheme-v1.0.0-windows.zip`) and extract it directly into your `steamapps\common\Among Us\` folder (or run PowerShell):

```powershell
$AmongUsDir = "C:\Program Files (x86)\Steam\steamapps\common\Among Us"
Expand-Archive -Path "$HOME\Downloads\AmongUsChristmasTheme-v1.0.0.zip" -DestinationPath $AmongUsDir -Force
```

3. Confirm the resulting paths exist:
   - `steamapps\common\Among Us\BepInEx\plugins\AmongUsChristmasTheme\AmongUsChristmasTheme.dll`
   - `steamapps\common\Among Us\BepInEx\plugins\AmongUsChristmasTheme\themes\christmas\skeld.json`
   - `steamapps\common\Among Us\BepInEx\plugins\AmongUsChristmasTheme\themes\christmas\assets\*.png`

4. Launch **Among Us** via Steam and host or join a Freeplay / lobby on **The Skeld**.

---

## In-Game `F9` Debug Inspector & Live `skeld.json` Reloading

Press **`F9`** at any time in-game (Lobby or The Skeld) to toggle the **Christmas Theme Inspector (`F9`)** window:

- **Transform XYZ & TruePos XY**: Live coordinates of `PlayerControl.LocalPlayer` plus computed `YSort Z` (`y / 1000f`).
- **Current Room**: Automatically detects which `PlainShipRoom` bounding area your crewmate is standing in (or `Hallway / Outside`).
- **Active Theme / Spawned Props / Animations**: Live counters from `ThemeManager` and `AnimationController`.
- **Reload `skeld.json` button**: Edit `BepInEx/plugins/AmongUsChristmasTheme/themes/christmas/skeld.json` in a text editor while the game is running, walk to a spot using the `F9` coordinates, and click **Reload `skeld.json`** to atomically validate and respawn all Skeld props in real time (if a JSON syntax or bounds validation error occurs, the previous valid layout is safely preserved and the error is shown inline).

### `skeld.json` Prop Schema Reference

Each entry in `themes/christmas/skeld.json` under `"props"` supports:

| Field | Values / Range | Description |
| :--- | :--- | :--- |
| `id` | unique non-empty string | Unique prop identifier |
| `room` | `Cafeteria`, `Admin`, `Weapons`, `Navigation`, `MedBay`, `Electrical`, `Storage` | Must match a key in `"rooms"` |
| `sprite` | e.g. `"christmas_tree.png"` | Filename inside `themes/christmas/assets/` |
| `x`, `y` | float inside `rooms[room]` bounds | World-space position |
| `scale` | `> 0` and `<= 5` | Uniform scale |
| `rotation` | `-360` to `360` | Z rotation in degrees |
| `layer` | `"ysort"`, `"background"`, `"foreground"` | Controls `YSort` depth (`z = y / 1000f`) and sorting order |
| `sortingOrderOffset` | integer (default `0`) | Fine-grained sorting order offset |
| `pivotX`, `pivotY` | `0.0` to `1.0` | Sprite pivot (use `0.12`–`0.2` for tree/present bases) |
| `animation` | `type`: `"none"`, `"frames"`, `"sway"`, `"twinkle"` | Optional `frames[]`, `fps`, `amplitude`, `speed` |

---

## Extending the Theme Engine (`ITheme` Guide)

The core engine under `src/Core/` is completely decoupled from Christmas-specific logic. To add a new theme (for example **Halloween** or **Zombies**):

1. Create a folder `src/Themes/Halloween/` and an asset/config folder `themes/halloween/` (`assets/*.png` + `skeld.json`).
2. Implement `AmongUsChristmasTheme.Core.ThemeEngine.ITheme`:

```csharp
using AmongUsChristmasTheme.Core.ThemeEngine;

namespace AmongUsChristmasTheme.Themes.Halloween;

public sealed class HalloweenTheme : ITheme
{
    public string Id => "halloween";
    public string DisplayName => "Halloween";
    public string AssetDirectory => "halloween/assets";

    public void OnInitialize(IThemeContext context)
    {
        // Initialize weather/particles or inspect context.Sprites
    }

    public void OnShipAwake(ShipStatus shipStatus, IThemeContext context)
    {
        // Spawn props using context.Sprites + context.Animations (no disk I/O!)
    }

    public void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context) { }
    public void OnHudStart(HudManager hudManager, IThemeContext context) { }
    public void OnConfigReloaded(IThemeContext context) { }
    public void OnUnload(IThemeContext context) => context.Weather.SetSnowEnabled(false);
}
```

3. Register and activate your theme in `src/ChristmasThemePlugin.cs`:

```csharp
themeManager.RegisterTheme(new HalloweenTheme());
themeManager.ActivateTheme("halloween");
```

**Engine invariants to preserve:**
- Never read files from disk inside `OnShipAwake`, `OnLobbyStart`, `OnHudStart`, or `Update()` — preload all PNGs once through `SpriteCache` at startup.
- Drive all animations via `AnimationController` (`Time.deltaTime`).
- Use `DepthSortUtility.CalculateLayerZ` and `DepthSortUtility.CalculateSortingOrder` for `YSort` and layer depth consistency.

---

## Building from Source & Running Tests

### Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (compiles the `net6.0` BepInEx plugin and `net8.0` xUnit test suite using `NuGet.Config`).
- **Python 3.11+** with `pillow` and `numpy` (only needed if regenerating PNG assets).

### Build & Test Commands

```bash
dotnet restore AmongUsChristmasTheme.sln
dotnet build AmongUsChristmasTheme.sln -c Release --no-restore
dotnet test AmongUsChristmasTheme.sln -c Release --no-build
```

The compiled plugin and theme files are placed in `bin/Release/net6.0/`:
- `bin/Release/net6.0/AmongUsChristmasTheme.dll`
- `bin/Release/net6.0/themes/christmas/skeld.json`
- `bin/Release/net6.0/themes/christmas/assets/*.png`

> **Windows 11 Smart App Control Note:** If Windows Smart App Control blocks `MSBuild` from loading `BepInEx.IL2CPP.MSBuild.dll` locally, build inside **WSL2 Ubuntu** or via **GitHub Actions** (`ubuntu-24.04`).

### Regenerating PNG Assets

```bash
python3 -m pip install pillow numpy
python3 tools/generate_assets.py
```

### Automated Test Coverage

The `tests/AmongUsChristmasTheme.Tests` suite verifies:
- `SkeldConfigTests`: `skeld.json` schema, required 7 Skeld rooms, valid room bounding boxes, unique IDs, and prop coordinate containment (plus negative validation tests).
- `AssetValidationTests`: Pure-.NET PNG `IHDR` + `IDAT` zlib scanline inspection verifying every referenced PNG exists, is RGBA (`colorType = 6`), has power-of-two dimensions `<= 512x512`, contains genuine alpha transparency (`alpha == 0` and `alpha == 255`), and fits within memory budgets.
- `YSortMathTests`: `CalculateYSortZ(y) == y / 1000f`, player-vs-prop depth ordering invariants, layer Z biases/sorting orders, and `NaN`/`Infinity` guards.
- `NoRuntimeDiskIoTests`: Static source analyzer verifying only `SpriteCache.PreloadDirectory`, `ThemeManager.LoadConfigFromDisk`, and `ThemeManager.ReloadActiveConfig` perform disk I/O, with zero disk I/O or texture loading inside `Update()`, `Awake()`, `ShipStatusAwakePatch`, `HudManagerPatch`, `LobbyBehaviourPatch`, or `SkeldPropSpawner`.

---

##
Run Prompt:
Install and launch the AmongUsChristmasTheme mod for Among Us (Steam + Proton) on this Ubuntu Linux machine:

1. Locate my Among Us Steam installation directory (check ~/.local/share/Steam/steamapps/common/Among Us, ~/.steam/steam/steamapps/common/Among Us, and any Steam libraryfolders.vdf paths). Verify that BepInEx (winhttp.dll and the BepInEx/plugins folder) is already present there; if missing, stop and tell me.
2. Fetch the latest release zip from my GitHub repo https://github.com/aounraza379/among-us (specifically dist/AmongUsChristmasTheme-v1.0.0.zip from main, or use a local copy in ~/Downloads if I already downloaded it).
3. Back up any existing BepInEx/plugins/AmongUsChristmasTheme folder if present, then extract AmongUsChristmasTheme-v1.0.0.zip directly into the Among Us root folder so the final layout is:
   - <Among Us>/BepInEx/plugins/AmongUsChristmasTheme/AmongUsChristmasTheme.dll
   - <Among Us>/BepInEx/plugins/AmongUsChristmasTheme/themes/christmas/skeld.json
   - <Among Us>/BepInEx/plugins/AmongUsChristmasTheme/themes/christmas/assets/*.png (13 PNG files)
4. Verify all 15 files exist and are non-empty, and check Steam's localconfig.vdf to confirm Among Us (AppID 945360) has LaunchOptions containing WINEDLLOVERRIDES="winhttp=n,b" %command% (report if it needs to be set in Steam Properties).
5. Launch Among Us automatically via Steam (`steam steam://rungameid/945360 &`), then wait a few seconds and check `<Among Us>/BepInEx/LogOutput.log` to confirm `AmongUsChristmasTheme` loaded with 0 errors and preloaded 13 cached textures.

## License

Licensed under the [MIT License](LICENSE) (2026).
