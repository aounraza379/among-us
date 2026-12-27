using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.AnimationController;
using AmongUsChristmasTheme.Core.SpriteCache;
using AmongUsChristmasTheme.Core.WeatherSystem;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.ThemeEngine
{
    /// <summary>
    /// Coordinates theme registration, startup asset/config loading, scene hook dispatch,
    /// spawned GameObject lifecycle tracking, and explicit user-triggered config reloads.
    /// </summary>
    public sealed class ThemeManager
    {
        private readonly Dictionary<string, ITheme> _themes = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameObject> _spawnedRoots = new();
        private readonly ISpriteCache _spriteCache;
        private readonly IAnimationController _animations;
        private readonly IWeatherSystem _weather;

        private ManualLogSource? _log;
        private string _pluginDirectory = string.Empty;
        private string _themesRootDirectory = string.Empty;
        private IThemeContext? _context;

        public ThemeManager(
            ISpriteCache spriteCache,
            IAnimationController animations,
            IWeatherSystem weather)
        {
            _spriteCache = spriteCache ?? throw new ArgumentNullException(nameof(spriteCache));
            _animations = animations ?? throw new ArgumentNullException(nameof(animations));
            _weather = weather ?? throw new ArgumentNullException(nameof(weather));
        }

        public ITheme? ActiveTheme { get; private set; }
        public string ActiveThemeId => ActiveTheme?.Id ?? string.Empty;
        public SkeldThemeConfig? CurrentConfig { get; private set; }
        public int SpawnedPropCount { get; set; }
        public int ActiveAnimationCount => _animations.ActiveCount;
        public string LastReloadStatus { get; private set; } = "Not loaded";
        public string PluginDirectory => _pluginDirectory;
        public string ThemesRootDirectory => _themesRootDirectory;

        public IThemeContext? Context => _context;

        public void RegisterTheme(ITheme theme)
        {
            if (theme is null)
            {
                throw new ArgumentNullException(nameof(theme));
            }

            if (string.IsNullOrWhiteSpace(theme.Id))
            {
                throw new ArgumentException("Theme Id must be non-empty.", nameof(theme));
            }

            _themes[theme.Id] = theme;
        }

        public bool ActivateTheme(string themeId)
        {
            if (string.IsNullOrWhiteSpace(themeId) || !_themes.TryGetValue(themeId, out ITheme? nextTheme))
            {
                _log?.LogWarning($"ThemeManager could not activate unknown theme '{themeId}'.");
                return false;
            }

            if (ActiveTheme is not null && _context is not null)
            {
                try
                {
                    ActiveTheme.OnUnload(_context);
                }
                catch (Exception ex)
                {
                    _log?.LogError($"Error unloading theme '{ActiveTheme.Id}': {ex}");
                }
            }

            DestroyTrackedRoots();
            _animations.Clear();

            ActiveTheme = nextTheme;

            if (_context is not null)
            {
                try
                {
                    ActiveTheme.OnInitialize(_context);
                }
                catch (Exception ex)
                {
                    _log?.LogError($"Error initializing theme '{ActiveTheme.Id}': {ex}");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Runs once during <c>BasePlugin.Load()</c>: resolves paths, loads <c>skeld.json</c>
        /// from disk once, and preloads startup PNG textures into <see cref="SpriteCache.SpriteCache"/>.
        /// </summary>
        public void InitializeStartup(string pluginDirectory, string themesRootDirectory, ManualLogSource log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _pluginDirectory = pluginDirectory ?? string.Empty;
            _themesRootDirectory = themesRootDirectory ?? string.Empty;

            if (_animations is AnimationController.AnimationController animController)
            {
                animController.SetCameraFollowCallback(_weather.UpdateCameraFollow);
            }

            LoadConfigFromDisk();

            if (_spriteCache is SpriteCache.SpriteCache concreteCache)
            {
                if (_themes.Count > 0)
                {
                    foreach (ITheme theme in _themes.Values)
                    {
                        string assetDir = CombineRelativePath(_themesRootDirectory, theme.AssetDirectory);
                        concreteCache.PreloadDirectory(assetDir, log);
                    }
                }
                else
                {
                    string fallbackDir = CombineRelativePath(_themesRootDirectory, "christmas/assets");
                    concreteCache.PreloadDirectory(fallbackDir, log);
                }
            }

            _context = new ThemeContext(
                _spriteCache,
                _animations,
                _weather,
                log,
                _pluginDirectory,
                _themesRootDirectory);

            if (ActiveTheme is not null)
            {
                try
                {
                    ActiveTheme.OnInitialize(_context);
                }
                catch (Exception ex)
                {
                    log.LogError($"Error initializing active theme '{ActiveTheme.Id}': {ex}");
                }
            }
        }

        public void TrackSpawnedRoot(GameObject root)
        {
            if (!root)
            {
                return;
            }

            PruneDestroyedRoots();
            for (int i = 0; i < _spawnedRoots.Count; i++)
            {
                if (_spawnedRoots[i] == root)
                {
                    return;
                }
            }

            _spawnedRoots.Add(root);
        }

        public void DestroyTrackedRoots()
        {
            for (int i = _spawnedRoots.Count - 1; i >= 0; i--)
            {
                GameObject root = _spawnedRoots[i];
                if (root)
                {
                    UnityEngine.Object.Destroy(root);
                }
            }

            _spawnedRoots.Clear();
            SpawnedPropCount = 0;
        }

        public void HandleShipAwake(ShipStatus shipStatus)
        {
            if (!shipStatus || ActiveTheme is null || _context is null)
            {
                return;
            }

            PruneDestroyedRoots();

            try
            {
                ActiveTheme.OnShipAwake(shipStatus, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnShipAwake: {ex}");
            }
        }

        public void HandleLobbyStart(LobbyBehaviour lobby)
        {
            if (!lobby || ActiveTheme is null || _context is null)
            {
                return;
            }

            PruneDestroyedRoots();

            try
            {
                ActiveTheme.OnLobbyStart(lobby, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnLobbyStart: {ex}");
            }
        }

        public void HandleHudStart(HudManager hudManager)
        {
            if (!hudManager || ActiveTheme is null || _context is null)
            {
                return;
            }

            PruneDestroyedRoots();

            try
            {
                ActiveTheme.OnHudStart(hudManager, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnHudStart: {ex}");
            }
        }

        /// <summary>
        /// Reads and validates <c>skeld.json</c> from disk. Allowed only during startup and
        /// explicit user-triggered reload from the Debug Inspector.
        /// </summary>
        public bool LoadConfigFromDisk()
        {
            if (string.IsNullOrWhiteSpace(_themesRootDirectory) || !System.IO.Directory.Exists(_themesRootDirectory))
            {
                string candidate1 = string.IsNullOrWhiteSpace(_pluginDirectory)
                    ? string.Empty
                    : System.IO.Path.Combine(_pluginDirectory, "themes");
                if (!string.IsNullOrWhiteSpace(candidate1) && System.IO.Directory.Exists(candidate1))
                {
                    _themesRootDirectory = candidate1;
                }
                else
                {
                    string bepInExPlugins = Paths.PluginPath ?? string.Empty;
                    string candidate2 = string.IsNullOrWhiteSpace(bepInExPlugins)
                        ? string.Empty
                        : System.IO.Path.Combine(bepInExPlugins, "AmongUsChristmasTheme", "themes");
                    string candidate3 = string.IsNullOrWhiteSpace(bepInExPlugins)
                        ? string.Empty
                        : System.IO.Path.Combine(bepInExPlugins, "themes");

                    if (!string.IsNullOrWhiteSpace(candidate2) && System.IO.Directory.Exists(candidate2))
                    {
                        _themesRootDirectory = candidate2;
                    }
                    else if (!string.IsNullOrWhiteSpace(candidate3) && System.IO.Directory.Exists(candidate3))
                    {
                        _themesRootDirectory = candidate3;
                    }
                    else
                    {
                        _themesRootDirectory = !string.IsNullOrWhiteSpace(candidate1) ? candidate1 : candidate2;
                    }
                }
            }

            string themeFolder = !string.IsNullOrWhiteSpace(ActiveThemeId) ? ActiveThemeId : "christmas";
            string configPath = System.IO.Path.Combine(_themesRootDirectory, themeFolder, "skeld.json");

            if (!System.IO.File.Exists(configPath))
            {
                LastReloadStatus = $"Config not found: {configPath}";
                _log?.LogWarning($"ThemeManager: {LastReloadStatus}");
                return false;
            }

            string json;
            try
            {
                json = System.IO.File.ReadAllText(configPath);
            }
            catch (Exception ex)
            {
                LastReloadStatus = $"Read error: {ex.Message}";
                _log?.LogError($"ThemeManager failed reading '{configPath}': {ex}");
                return false;
            }

            if (!ThemeConfigSerializer.TryDeserialize(json, out SkeldThemeConfig? parsed, out string? parseError) || parsed is null)
            {
                LastReloadStatus = $"JSON parse error: {parseError ?? "Unknown error"}";
                _log?.LogError($"ThemeManager failed parsing '{configPath}': {LastReloadStatus}");
                return false;
            }

            IReadOnlyList<string> validationErrors = ThemeConfigValidator.Validate(parsed);
            if (validationErrors.Count > 0)
            {
                LastReloadStatus = $"Validation failed ({validationErrors.Count} error(s)): {validationErrors[0]}";
                _log?.LogError($"ThemeManager validation failed for '{configPath}': {string.Join("; ", validationErrors)}");
                return false;
            }

            CurrentConfig = parsed;
            LastReloadStatus = $"Loaded {parsed.Props.Count} props from skeld.json";
            _log?.LogInfo($"ThemeManager loaded {parsed.Props.Count} prop(s) from '{configPath}'.");
            return true;
        }

        /// <summary>
        /// Explicit live reload invoked solely from the Debug Inspector UI button.
        /// Atomically preserves the previous valid configuration if parsing or validation fails.
        /// </summary>
        public bool ReloadActiveConfig()
        {
            if (!LoadConfigFromDisk())
            {
                return false;
            }

            DestroyTrackedRoots();
            _animations.Clear();

            if (ActiveTheme is not null && _context is not null)
            {
                try
                {
                    ActiveTheme.OnConfigReloaded(_context);
                }
                catch (Exception ex)
                {
                    _log?.LogError($"Error in {ActiveTheme.Id}.OnConfigReloaded: {ex}");
                }
            }

            if (ShipStatus.Instance != null)
            {
                HandleShipAwake(ShipStatus.Instance);
            }

            if (LobbyBehaviour.Instance != null)
            {
                HandleLobbyStart(LobbyBehaviour.Instance);
            }

            if (DestroyableSingleton<HudManager>.InstanceExists && DestroyableSingleton<HudManager>.Instance != null)
            {
                HandleHudStart(DestroyableSingleton<HudManager>.Instance);
            }

            LastReloadStatus = $"Reloaded {CurrentConfig?.Props.Count ?? 0} props at {DateTime.Now:HH:mm:ss}";
            return true;
        }

        private void PruneDestroyedRoots()
        {
            for (int i = _spawnedRoots.Count - 1; i >= 0; i--)
            {
                if (!_spawnedRoots[i])
                {
                    _spawnedRoots.RemoveAt(i);
                }
            }
        }

        private static string CombineRelativePath(string root, string relative)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                return relative ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(relative))
            {
                return root;
            }

            string cleanRoot = root.TrimEnd('/', '\\');
            string cleanRelative = relative.Replace('\\', '/').TrimStart('/');
            return $"{cleanRoot}/{cleanRelative}";
        }

        private sealed class ThemeContext : IThemeContext
        {
            public ThemeContext(
                ISpriteCache sprites,
                IAnimationController animations,
                IWeatherSystem weather,
                ManualLogSource log,
                string pluginDirectory,
                string themesRootDirectory)
            {
                Sprites = sprites;
                Animations = animations;
                Weather = weather;
                Log = log;
                PluginDirectory = pluginDirectory;
                ThemesRootDirectory = themesRootDirectory;
            }

            public ISpriteCache Sprites { get; }
            public IAnimationController Animations { get; }
            public IWeatherSystem Weather { get; }
            public ManualLogSource Log { get; }
            public string PluginDirectory { get; }
            public string ThemesRootDirectory { get; }
        }
    }
}
