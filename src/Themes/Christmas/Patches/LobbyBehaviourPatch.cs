using HarmonyLib;

namespace AmongUsChristmasTheme.Themes.Christmas.Patches;

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public static class LobbyBehaviourPatch
{
    [HarmonyPostfix]
    public static void Postfix(LobbyBehaviour __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleLobbyStart(__instance);
    }
}
