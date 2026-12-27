using System;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Rendering layer classification for placed theme props.
/// </summary>
public enum PropLayer
{
    YSort,
    Background,
    Foreground
}

/// <summary>
/// Pure C# depth sorting and Unity sortingOrder math matching Among Us YSort conventions.
/// </summary>
public static class DepthSortUtility
{
    public const float ZScaleFactor = 1000f;
    public const float BackgroundZBias = 0.05f;
    public const float ForegroundZBias = -0.05f;
    public const int BackgroundBaseSortingOrder = 0;
    public const int ForegroundBaseSortingOrder = 50;

    /// <summary>
    /// Computes the world Z position from world Y using Among Us YSort (<c>z = y / 1000f</c>).
    /// </summary>
    public static float CalculateYSortZ(float worldY)
    {
        ValidateFinite(worldY, nameof(worldY));
        return worldY / ZScaleFactor;
    }

    /// <summary>
    /// Computes the world Z position for a specific <see cref="PropLayer"/> and optional bias offset.
    /// </summary>
    public static float CalculateLayerZ(float worldY, PropLayer layer, float zOffset = 0f)
    {
        ValidateFinite(worldY, nameof(worldY));
        ValidateFinite(zOffset, nameof(zOffset));

        float baseZ = CalculateYSortZ(worldY);
        float layerBias = layer switch
        {
            PropLayer.YSort => 0f,
            PropLayer.Background => BackgroundZBias,
            PropLayer.Foreground => ForegroundZBias,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, "Unknown prop layer.")
        };

        return baseZ + layerBias + zOffset;
    }

    /// <summary>
    /// Computes the Unity <c>SpriteRenderer.sortingOrder</c> for a given <see cref="PropLayer"/>.
    /// </summary>
    public static int CalculateSortingOrder(PropLayer layer, int sortingOrderOffset = 0)
    {
        return layer switch
        {
            PropLayer.YSort => sortingOrderOffset,
            PropLayer.Background => BackgroundBaseSortingOrder + sortingOrderOffset,
            PropLayer.Foreground => ForegroundBaseSortingOrder + sortingOrderOffset,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, "Unknown prop layer.")
        };
    }

    /// <summary>
    /// Parses a string layer name (<c>"ysort"</c>, <c>"background"</c>, <c>"foreground"</c>).
    /// </summary>
    public static bool TryParseLayer(string? layerName, out PropLayer layer)
    {
        if (string.Equals(layerName, "ysort", StringComparison.OrdinalIgnoreCase))
        {
            layer = PropLayer.YSort;
            return true;
        }

        if (string.Equals(layerName, "background", StringComparison.OrdinalIgnoreCase))
        {
            layer = PropLayer.Background;
            return true;
        }

        if (string.Equals(layerName, "foreground", StringComparison.OrdinalIgnoreCase))
        {
            layer = PropLayer.Foreground;
            return true;
        }

        layer = default;
        return false;
    }

    /// <summary>
    /// Parses a string layer name or throws <see cref="ArgumentException"/> if unrecognized.
    /// </summary>
    public static PropLayer ParseLayer(string? layerName)
    {
        if (!TryParseLayer(layerName, out PropLayer layer))
        {
            throw new ArgumentException($"Unsupported prop layer '{layerName}'. Expected 'ysort', 'background', or 'foreground'.", nameof(layerName));
        }

        return layer;
    }

    private static void ValidateFinite(float value, string paramName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be a finite floating-point number.");
        }
    }
}
