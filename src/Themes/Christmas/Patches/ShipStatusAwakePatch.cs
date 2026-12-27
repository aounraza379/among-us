using HarmonyLib;

namespace AmongUsChristmasTheme.Themes.Christmas.Patches;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Awake))]
public static class ShipStatusAwakePatch
{
    [HarmonyPostfix]
    public static void Postfix(ShipStatus __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleShipAwake(__instance);
    }
}
