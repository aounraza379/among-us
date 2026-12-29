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
    /// Coordinates theme registration, startup asset/config loading, live theme switching,
    /// scene hook dispatch, spawned GameObject lifecycle tracking, and explicit config reloads.
    /// </summary>
    public sealed class ThemeManager
    {
        private readonly Dictionary<string, ITheme> _themes = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<ITheme> _orderedThemes = new();
        private readonly Dictionary<string, SkeldThemeConfig> _configsByTheme = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameObject> _spawnedRoots = new();
        private readonly ISpriteCache _spriteCache;
        private readonly IAnimationController _animations;
        private readonly IWeatherSystem _weather;

        private ManualLogSource? _log;
        private string _pluginDirectory = string.Empty;
        private string _themesRootDirectory = string.Empty;
        private IThemeContext? _context;
        private Action<string>? _onThemeChanged;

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
        public IReadOnlyList<ITheme> RegisteredThemes => _orderedThemes;
        public SkeldThemeConfig? CurrentConfig =>
            !string.IsNullOrWhiteSpace(ActiveThemeId) && _configsByTheme.TryGetValue(ActiveThemeId, out SkeldThemeConfig? cfg)
                ? cfg
                : null;
        public int SpawnedPropCount { get; set; }
        public int ActiveAnimationCount => _animations.ActiveCount;
        public string LastReloadStatus { get; private set; } = "Not loaded";
        public string PluginDirectory => _pluginDirectory;
        public string ThemesRootDirectory => _themesRootDirectory;

        public IThemeContext? Context => _context;

        public void SetThemeChangedCallback(Action<string>? callback)
        {
            _onThemeChanged = callback;
        }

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

            if (!_themes.ContainsKey(theme.Id))
            {
                _orderedThemes.Add(theme);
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
            _weather.SetSnowEnabled(false);
            _weather.SetNewYearEffectsEnabled(false);
            _weather.ClearFireworkAnchors();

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
        /// Switches the active theme live in-game with zero disk I/O (using startup-preloaded
        /// sprites and configs), persists the selection via callback, and re-applies to any live scene.
        /// </summary>
        public bool SwitchTheme(string themeId)
        {
            if (string.Equals(ActiveThemeId, themeId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!ActivateTheme(themeId))
            {
                return false;
            }

            try
            {
                _onThemeChanged?.Invoke(ActiveThemeId);
            }
            catch (Exception ex)
            {
                _log?.LogWarning($"ThemeManager failed persisting active theme '{ActiveThemeId}': {ex.Message}");
            }

            ReapplyToActiveScenes();
            LastReloadStatus = $"Switched to '{ActiveTheme?.DisplayName ?? ActiveThemeId}' at {DateTime.Now:HH:mm:ss}";
            _log?.LogInfo($"ThemeManager switched active theme to '{ActiveThemeId}'.");
            return true;
        }

        /// <summary>
        /// Runs once during <c>BasePlugin.Load()</c>: resolves paths, preloads all themes'
        /// <c>skeld.json</c> configs from disk once, and preloads startup PNG textures into <see cref="SpriteCache.SpriteCache"/>.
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
                    foreach (ITheme theme in _orderedThemes)
                    {
                        if (string.IsNullOrWhiteSpace(theme.AssetDirectory))
                        {
                            continue;
                        }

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

        public void HandleMeetingStart(MeetingHud meetingHud)
        {
            if (!meetingHud || ActiveTheme is null || _context is null)
            {
                return;
            }

            try
            {
                ActiveTheme.OnMeetingStart(meetingHud, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnMeetingStart: {ex}");
            }
        }

        public void HandleEndGameStart(EndGameManager endGameManager)
        {
            if (!endGameManager || ActiveTheme is null || _context is null)
            {
                return;
            }

            try
            {
                ActiveTheme.OnEndGameStart(endGameManager, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnEndGameStart: {ex}");
            }
        }

        public void HandleTaskCompleted(PlayerControl player)
        {
            if (!player || ActiveTheme is null || _context is null)
            {
                return;
            }

            try
            {
                ActiveTheme.OnTaskCompleted(player, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnTaskCompleted: {ex}");
            }
        }

        public void HandleGameStarted(IntroCutscene introCutscene)
        {
            if (!introCutscene || ActiveTheme is null || _context is null)
            {
                return;
            }

            try
            {
                ActiveTheme.OnGameStarted(introCutscene, _context);
            }
            catch (Exception ex)
            {
                _log?.LogError($"Error in {ActiveTheme.Id}.OnGameStarted: {ex}");
            }
        }

        /// <summary>
        /// Reads and validates <c>skeld.json</c> configs from disk for registered themes.
        /// Allowed only during startup and explicit user-triggered reload from the Debug Inspector.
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

            if (_orderedThemes.Count == 0)
            {
                return LoadSingleThemeConfigFromDisk("christmas");
            }

            bool activeLoaded = ActiveTheme is not null && !ActiveTheme.UsesSkeldConfig;
            int loadedThemeCount = 0;

            for (int i = 0; i < _orderedThemes.Count; i++)
            {
                ITheme theme = _orderedThemes[i];
                if (!theme.UsesSkeldConfig)
                {
                    continue;
                }

                bool ok = LoadSingleThemeConfigFromDisk(theme.Id);
                if (ok)
                {
                    loadedThemeCount++;
                    if (string.Equals(theme.Id, ActiveThemeId, StringComparison.OrdinalIgnoreCase))
                    {
                        activeLoaded = true;
                    }
                }
            }

            if (ActiveTheme is not null && !ActiveTheme.UsesSkeldConfig)
            {
                LastReloadStatus = $"Active theme '{ActiveTheme.DisplayName}' uses no map config";
                return true;
            }

            if (activeLoaded && CurrentConfig is not null)
            {
                LastReloadStatus = $"Loaded {CurrentConfig.Props.Count} props ({loadedThemeCount} theme config(s))";
                return true;
            }

            return loadedThemeCount > 0;
        }

        private bool LoadSingleThemeConfigFromDisk(string themeFolder)
        {
            string configPath = System.IO.Path.Combine(_themesRootDirectory, themeFolder, "skeld.json");

            if (!System.IO.File.Exists(configPath))
            {
                string msg = $"Config not found: {configPath}";
                if (string.Equals(themeFolder, ActiveThemeId, StringComparison.OrdinalIgnoreCase))
                {
                    LastReloadStatus = msg;
                }

                _log?.LogWarning($"ThemeManager: {msg}");
                return false;
            }

            string json;
            try
            {
                json = System.IO.File.ReadAllText(configPath);
            }
            catch (Exception ex)
            {
                string msg = $"Read error: {ex.Message}";
                if (string.Equals(themeFolder, ActiveThemeId, StringComparison.OrdinalIgnoreCase))
                {
                    LastReloadStatus = msg;
                }

                _log?.LogError($"ThemeManager failed reading '{configPath}': {ex}");
                return false;
            }

            if (!ThemeConfigSerializer.TryDeserialize(json, out SkeldThemeConfig? parsed, out string? parseError) || parsed is null)
            {
                string msg = $"JSON parse error: {parseError ?? "Unknown error"}";
                if (string.Equals(themeFolder, ActiveThemeId, StringComparison.OrdinalIgnoreCase))
                {
                    LastReloadStatus = msg;
                }

                _log?.LogError($"ThemeManager failed parsing '{configPath}': {msg}");
                return false;
            }

            IReadOnlyList<string> validationErrors = ThemeConfigValidator.Validate(parsed);
            if (validationErrors.Count > 0)
            {
                string msg = $"Validation failed ({validationErrors.Count} error(s)): {validationErrors[0]}";
                if (string.Equals(themeFolder, ActiveThemeId, StringComparison.OrdinalIgnoreCase))
                {
                    LastReloadStatus = msg;
                }

                _log?.LogError($"ThemeManager validation failed for '{configPath}': {string.Join("; ", validationErrors)}");
                return false;
            }

            _configsByTheme[themeFolder] = parsed;
            _log?.LogInfo($"ThemeManager loaded {parsed.Props.Count} prop(s) for '{themeFolder}' from '{configPath}'.");
            return true;
        }

        /// <summary>
        /// Explicit live reload invoked solely from the Debug Inspector UI button.
        /// Atomically preserves the previous valid configuration if parsing or validation fails.
        /// </summary>
        public bool ReloadActiveConfig()
        {
            if (ActiveTheme is not null && !ActiveTheme.UsesSkeldConfig)
            {
                LastReloadStatus = $"Theme '{ActiveTheme.DisplayName}' has no skeld.json";
                return true;
            }

            if (!LoadSingleThemeConfigFromDisk(ActiveThemeId))
            {
                return false;
            }

            DestroyTrackedRoots();
            _animations.Clear();
            _weather.ClearFireworkAnchors();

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

            ReapplyToActiveScenes();
            LastReloadStatus = $"Reloaded {CurrentConfig?.Props.Count ?? 0} props at {DateTime.Now:HH:mm:ss}";
            return true;
        }

        private void ReapplyToActiveScenes()
        {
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

            if (MeetingHud.Instance != null)
            {
                HandleMeetingStart(MeetingHud.Instance);
            }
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
