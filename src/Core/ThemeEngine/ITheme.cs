namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Plugin-agnostic contract implemented by pluggable map/visual themes (e.g., Christmas, Halloween).
/// </summary>
public interface ITheme
{
    string Id { get; }
    string DisplayName { get; }
    string AssetDirectory { get; }

    void OnInitialize(IThemeContext context);
    void OnShipAwake(ShipStatus shipStatus, IThemeContext context);
    void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context);
    void OnHudStart(HudManager hudManager, IThemeContext context);
    void OnConfigReloaded(IThemeContext context);
    void OnUnload(IThemeContext context);
}
