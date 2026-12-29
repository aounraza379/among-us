using HarmonyLib;

namespace AmongUsChristmasTheme.Core.ThemeEngine.Patches;

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
public static class MeetingHudPatch
{
    [HarmonyPostfix]
    public static void Postfix(MeetingHud __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleMeetingStart(__instance);
    }
}

[HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.Start))]
public static class EndGameManagerPatch
{
    [HarmonyPostfix]
    public static void Postfix(EndGameManager __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleEndGameStart(__instance);
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CompleteTask))]
public static class CompleteTaskPatch
{
    [HarmonyPostfix]
    public static void Postfix(PlayerControl __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleTaskCompleted(__instance);
    }
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
public static class IntroCutscenePatch
{
    [HarmonyPostfix]
    public static void Postfix(IntroCutscene __instance)
    {
        ChristmasThemePlugin.ThemeManager?.HandleGameStarted(__instance);
    }
}
