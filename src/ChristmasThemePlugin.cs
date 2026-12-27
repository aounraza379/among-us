using System.IO;
using AmongUsChristmasTheme.Core.AnimationController;
using AmongUsChristmasTheme.Core.DebugInspector;
using AmongUsChristmasTheme.Core.SpriteCache;
using AmongUsChristmasTheme.Core.ThemeEngine;
using AmongUsChristmasTheme.Core.WeatherSystem;
using AmongUsChristmasTheme.Themes.Christmas;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Reactor;
using Reactor.Networking;
using Reactor.Networking.Attributes;

namespace AmongUsChristmasTheme;

[BepInAutoPlugin("com.amonguschristmastheme.mod", "AmongUsChristmasTheme", "1.0.0")]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id)]
[ReactorModFlags(ModFlags.None)]
public partial class ChristmasThemePlugin : BasePlugin
{
    internal static ThemeManager? ThemeManager { get; private set; }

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

        var spriteCache = new SpriteCache();
        AnimationController animationController = AddComponent<AnimationController>();
        var weatherSystem = new WeatherSystem();

        var themeManager = new ThemeManager(spriteCache, animationController, weatherSystem);
        ThemeManager = themeManager;

        DebugInspector debugInspector = AddComponent<DebugInspector>();
        debugInspector.Initialize(themeManager);

        var christmasTheme = new ChristmasTheme(themeManager);
        themeManager.RegisterTheme(christmasTheme);
        themeManager.ActivateTheme(christmasTheme.Id);

        string pluginDirectory = ResolvePluginDirectory();
        themeManager.InitializeStartup(pluginDirectory, string.Empty, Log);

        Harmony.PatchAll();
        Log.LogInfo($"{Name} v{Version} loaded successfully (Theme: '{themeManager.ActiveThemeId}').");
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
