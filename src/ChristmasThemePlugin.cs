using System.IO;
using AmongUsChristmasTheme.Core.AnimationController;
using AmongUsChristmasTheme.Core.DebugInspector;
using AmongUsChristmasTheme.Core.SpriteCache;
using AmongUsChristmasTheme.Core.ThemeEngine;
using AmongUsChristmasTheme.Core.WeatherSystem;
using AmongUsChristmasTheme.Themes.Christmas;
using AmongUsChristmasTheme.Themes.NewYear2027;
using AmongUsChristmasTheme.Themes.None;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Reactor;
using Reactor.Networking;
using Reactor.Networking.Attributes;

namespace AmongUsChristmasTheme;

[BepInAutoPlugin("com.amonguschristmastheme.mod", "AmongUsChristmasTheme", "1.2.0")]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id)]
[ReactorModFlags(ModFlags.None)]
public partial class ChristmasThemePlugin : BasePlugin
{
    internal static ThemeManager? ThemeManager { get; private set; }
    private ConfigEntry<string>? _activeThemeConfig;

    public Harmony Harmony { get; } = new(Id);

    public override void Load()
    {
        if (!ClassInjector.IsTypeRegisteredInIl2Cpp<AnimationController>())
        {
            ClassInjector.RegisterTypeInIl2Cpp<AnimationController>();
        }

        if (!ClassInjector.IsTypeRegisteredInIl2Cpp<DebugInspector>())
        {
            ClassInjector.RegisterTypeInIl2Cpp<DebugInspector>();
        }

        _activeThemeConfig = Config.Bind(
            "General",
            "ActiveTheme",
            "newyear2027",
            "Active visual theme ID: 'none', 'christmas', or 'newyear2027'. Can also be switched live in-game via F9.");

        var spriteCache = new SpriteCache();
        AnimationController animationController = AddComponent<AnimationController>();
        var weatherSystem = new WeatherSystem();

        var themeManager = new ThemeManager(spriteCache, animationController, weatherSystem);
        ThemeManager = themeManager;

        DebugInspector debugInspector = AddComponent<DebugInspector>();
        debugInspector.Initialize(themeManager);

        var noneTheme = new NoneTheme();
        var christmasTheme = new ChristmasTheme(themeManager);
        var newYear2027Theme = new NewYear2027Theme(themeManager);

        themeManager.RegisterTheme(noneTheme);
        themeManager.RegisterTheme(christmasTheme);
        themeManager.RegisterTheme(newYear2027Theme);

        string configuredTheme = (_activeThemeConfig.Value ?? "newyear2027").Trim();
        if (!themeManager.ActivateTheme(configuredTheme))
        {
            Log.LogWarning($"Configured ActiveTheme '{configuredTheme}' is unknown; falling back to 'newyear2027'.");
            themeManager.ActivateTheme(newYear2027Theme.Id);
            _activeThemeConfig.Value = newYear2027Theme.Id;
        }

        themeManager.SetThemeChangedCallback(newThemeId =>
        {
            if (_activeThemeConfig is not null && !string.IsNullOrWhiteSpace(newThemeId))
            {
                _activeThemeConfig.Value = newThemeId;
                Config.Save();
            }
        });

        string pluginDirectory = ResolvePluginDirectory();
        themeManager.InitializeStartup(pluginDirectory, string.Empty, Log);

        Harmony.PatchAll();
        Log.LogInfo(
            $"{Name} v{Version} loaded successfully (Theme: '{themeManager.ActiveThemeId}', available: none, christmas, newyear2027). Press F8/F9 to switch themes or F10 for 10s Midnight Countdown.");
    }

    private static string ResolvePluginDirectory()
    {
        string? assemblyDir = Path.GetDirectoryName(typeof(ChristmasThemePlugin).Assembly.Location);
        if (!string.IsNullOrWhiteSpace(assemblyDir))
        {
            return assemblyDir;
        }

        return Paths.PluginPath ?? string.Empty;
    }
}
