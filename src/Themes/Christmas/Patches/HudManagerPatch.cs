using HarmonyLib;

namespace AmongUsChristmasTheme.Themes.Christmas.Patches;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
public static class HudManagerPatch
{
    [HarmonyPostfix]
    public static void Postfix(HudManager __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleHudStart(__instance);
    }
}
