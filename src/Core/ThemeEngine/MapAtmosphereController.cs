using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Applies lightweight 2D color-grading atmosphere tinting to map SpriteRenderers once on scene load.
/// Preserves original sprite colors so live config reloads re-blend cleanly without stacking tints.
/// Zero Update() overhead and zero custom shaders (100% Linux/Proton safe).
/// </summary>
public static class MapAtmosphereController
{
    private static readonly Dictionary<int, Color> OriginalColors = new();

    public static int ApplyMapTint(
        Transform mapRoot,
        AtmosphereConfig? atmosphere,
        string excludedRootName,
        ManualLogSource? log = null)
    {
        if (!mapRoot)
        {
            return 0;
        }

        PruneDestroyedEntries();

        AtmosphereConfig cfg = atmosphere ?? new AtmosphereConfig();
        float strength = float.IsFinite(cfg.MapTintStrength) ? Mathf.Clamp01(cfg.MapTintStrength) : 0f;
        Color tintColor = ParseHexColorOrDefault(cfg.MapTintHex, new Color(0.81f, 0.89f, 1f, 1f));

        SpriteRenderer[] renderers = mapRoot.GetComponentsInChildren<SpriteRenderer>(true);
        int tintedCount = 0;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (!sr)
            {
                continue;
            }

            if (ShouldSkipRenderer(sr, excludedRootName))
            {
                continue;
            }

            int id = sr.GetInstanceID();
            if (!OriginalColors.TryGetValue(id, out Color original))
            {
                original = sr.color;
                OriginalColors[id] = original;
            }

            Color blended = Color.Lerp(original, new Color(original.r * tintColor.r, original.g * tintColor.g, original.b * tintColor.b, original.a), strength);
            sr.color = blended;
            tintedCount++;
        }

        log?.LogInfo($"MapAtmosphereController tinted {tintedCount} map renderer(s) with {cfg.MapTintHex} (strength {strength:F2}).");
        return tintedCount;
    }

    private static bool ShouldSkipRenderer(SpriteRenderer sr, string excludedRootName)
    {
        Transform? current = sr.transform;
        while (current != null)
        {
            string name = current.name;
            if (!string.IsNullOrEmpty(excludedRootName) &&
                string.Equals(name, excludedRootName, StringComparison.Ordinal))
            {
                return true;
            }

            if (name.StartsWith("ChristmasTheme_", StringComparison.Ordinal))
            {
                return true;
            }

            current = current.parent;
        }

        // Keep interactive consoles, vents, and players crisp and readable.
        if (sr.GetComponentInParent<Console>() != null ||
            sr.GetComponentInParent<SystemConsole>() != null ||
            sr.GetComponentInParent<Vent>() != null ||
            sr.GetComponentInParent<PlayerControl>() != null)
        {
            return true;
        }

        return false;
    }

    private static Color ParseHexColorOrDefault(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex) || !ThemeConfigValidator.IsValidHexColor(hex))
        {
            return fallback;
        }

        int r = Convert.ToInt32(hex.Substring(1, 2), 16);
        int g = Convert.ToInt32(hex.Substring(3, 2), 16);
        int b = Convert.ToInt32(hex.Substring(5, 2), 16);
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }

    private static void PruneDestroyedEntries()
    {
        if (OriginalColors.Count > 2048)
        {
            OriginalColors.Clear();
        }
    }
}
