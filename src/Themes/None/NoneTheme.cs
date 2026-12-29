using AmongUsChristmasTheme.Core.ThemeEngine;

namespace AmongUsChristmasTheme.Themes.None;

/// <summary>
/// Vanilla (no-op) theme that disables all seasonal props, weather, and UI overlays.
/// </summary>
public sealed class NoneTheme : ITheme
{
    public string Id => "none";
    public string DisplayName => "None (Vanilla)";
    public string AssetDirectory => string.Empty;
    public bool UsesSkeldConfig => false;

    public void OnInitialize(IThemeContext context)
    {
        context?.Weather.SetSnowEnabled(false);
        context?.Weather.SetNewYearEffectsEnabled(false);
        context?.Weather.ClearFireworkAnchors();
        context?.Log.LogInfo("NoneTheme active (vanilla Among Us visuals).");
    }

    public void OnShipAwake(ShipStatus shipStatus, IThemeContext context)
    {
        context?.Weather.SetSnowEnabled(false);
        context?.Weather.SetNewYearEffectsEnabled(false);
        context?.Weather.ClearFireworkAnchors();
    }

    public void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context)
    {
        context?.Weather.SetSnowEnabled(false);
        context?.Weather.SetNewYearEffectsEnabled(false);
        context?.Weather.ClearFireworkAnchors();
    }

    public void OnHudStart(HudManager hudManager, IThemeContext context)
    {
    }

    public void OnConfigReloaded(IThemeContext context)
    {
    }

    public void OnUnload(IThemeContext context)
    {
    }
}
