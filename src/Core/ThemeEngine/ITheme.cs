namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Plugin-agnostic contract implemented by pluggable map/visual themes (e.g., None, Christmas, NewYear2027).
/// </summary>
public interface ITheme
{
    string Id { get; }
    string DisplayName { get; }
    string AssetDirectory { get; }

    /// <summary>
    /// Whether this theme loads a <c>skeld.json</c> placement configuration from disk at startup.
    /// </summary>
    bool UsesSkeldConfig => true;

    void OnInitialize(IThemeContext context);
    void OnShipAwake(ShipStatus shipStatus, IThemeContext context);
    void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context);
    void OnHudStart(HudManager hudManager, IThemeContext context);
    void OnConfigReloaded(IThemeContext context);
    void OnUnload(IThemeContext context);

    // Optional interactive & UI lifecycle hooks (default no-ops preserve full backwards compatibility).
    void OnMeetingStart(MeetingHud meetingHud, IThemeContext context) { }
    void OnEndGameStart(EndGameManager endGameManager, IThemeContext context) { }
    void OnTaskCompleted(PlayerControl player, IThemeContext context) { }
    void OnGameStarted(IntroCutscene introCutscene, IThemeContext context) { }
}
