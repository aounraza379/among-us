using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Root schema model for map placement configuration files (e.g. <c>themes/christmas/skeld.json</c>).
/// </summary>
public sealed class SkeldThemeConfig
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("themeId")]
    public string ThemeId { get; set; } = string.Empty;

    [JsonPropertyName("map")]
    public string Map { get; set; } = "Skeld";

    [JsonPropertyName("rooms")]
    public Dictionary<string, RoomBoundsConfig> Rooms { get; set; } = new();

    [JsonPropertyName("props")]
    public List<PropPlacementConfig> Props { get; set; } = new();
}

/// <summary>
/// Axis-aligned Unity world-space bounding box for a map room.
/// </summary>
public sealed class RoomBoundsConfig
{
    [JsonPropertyName("minX")]
    public float MinX { get; set; }

    [JsonPropertyName("maxX")]
    public float MaxX { get; set; }

    [JsonPropertyName("minY")]
    public float MinY { get; set; }

    [JsonPropertyName("maxY")]
    public float MaxY { get; set; }

    public bool Contains(float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            return false;
        }

        return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
    }

    public bool IsValidBounds()
    {
        return float.IsFinite(MinX)
            && float.IsFinite(MaxX)
            && float.IsFinite(MinY)
            && float.IsFinite(MaxY)
            && MinX < MaxX
            && MinY < MaxY;
    }
}

/// <summary>
/// Single prop placement entry in a map configuration.
/// </summary>
public sealed class PropPlacementConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("room")]
    public string Room { get; set; } = string.Empty;

    [JsonPropertyName("sprite")]
    public string Sprite { get; set; } = string.Empty;

    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("scale")]
    public float Scale { get; set; } = 1f;

    [JsonPropertyName("rotation")]
    public float Rotation { get; set; } = 0f;

    [JsonPropertyName("layer")]
    public string Layer { get; set; } = "ysort";

    [JsonPropertyName("sortingOrderOffset")]
    public int SortingOrderOffset { get; set; } = 0;

    [JsonPropertyName("pivotX")]
    public float PivotX { get; set; } = 0.5f;

    [JsonPropertyName("pivotY")]
    public float PivotY { get; set; } = 0.5f;

    [JsonPropertyName("animation")]
    public PropAnimationConfig? Animation { get; set; }

    [JsonPropertyName("anchor")]
    public PropAnchorConfig? Anchor { get; set; }
}

/// <summary>
/// Optional runtime scene-anchor metadata that grounds a prop to real Unity map geometry
/// (PlainShipRoom bounds, MeetingSpawnCenter, Consoles, Hallway midpoints, or Space Windows)
/// instead of relying solely on blind world coordinates.
/// </summary>
public sealed class PropAnchorConfig
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "absolute";

    [JsonPropertyName("room")]
    public string? Room { get; set; }

    [JsonPropertyName("targetRoom")]
    public string? TargetRoom { get; set; }

    [JsonPropertyName("corner")]
    public string? Corner { get; set; }

    [JsonPropertyName("normX")]
    public float NormX { get; set; } = 0.5f;

    [JsonPropertyName("normY")]
    public float NormY { get; set; } = 0.5f;

    [JsonPropertyName("offsetX")]
    public float OffsetX { get; set; } = 0f;

    [JsonPropertyName("offsetY")]
    public float OffsetY { get; set; } = 0f;

    [JsonPropertyName("clearanceRadius")]
    public float ClearanceRadius { get; set; } = 0.45f;

    [JsonPropertyName("consoleIndex")]
    public int ConsoleIndex { get; set; } = 0;

    [JsonPropertyName("requireWalkable")]
    public bool RequireWalkable { get; set; } = false;
}

/// <summary>
/// Optional animation metadata attached to a prop placement.
/// </summary>
public sealed class PropAnimationConfig
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "none";

    [JsonPropertyName("frames")]
    public List<string>? Frames { get; set; }

    [JsonPropertyName("fps")]
    public float Fps { get; set; } = 0f;

    [JsonPropertyName("amplitude")]
    public float Amplitude { get; set; } = 0f;

    [JsonPropertyName("speed")]
    public float Speed { get; set; } = 0f;
}

/// <summary>
/// JSON serializer helper for <see cref="SkeldThemeConfig"/>.
/// </summary>
public static class ThemeConfigSerializer
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true
    };

    public static SkeldThemeConfig Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("Configuration JSON cannot be null or whitespace.", nameof(json));
        }

        SkeldThemeConfig? config = JsonSerializer.Deserialize<SkeldThemeConfig>(json, ReadOptions);
        if (config is null)
        {
            throw new JsonException("Deserialized theme configuration was null.");
        }

        return config;
    }

    public static bool TryDeserialize(string json, out SkeldThemeConfig? config, out string? error)
    {
        try
        {
            config = Deserialize(json);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            config = null;
            error = ex.Message;
            return false;
        }
    }

    public static string Serialize(SkeldThemeConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return JsonSerializer.Serialize(config, WriteOptions);
    }
}

/// <summary>
/// Validates <see cref="SkeldThemeConfig"/> schema invariants, required rooms, bounds, and prop fields.
/// </summary>
public static class ThemeConfigValidator
{
    public static readonly string[] RequiredSkeldRooms =
    {
        "Cafeteria",
        "Admin",
        "Weapons",
        "Navigation",
        "MedBay",
        "Electrical",
        "Storage"
    };

    private static readonly HashSet<string> ValidAnimationTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "none",
        "frames",
        "sway",
        "twinkle"
    };

    private static readonly HashSet<string> ValidAnchorTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "absolute",
        "room_wall_top",
        "room_corner",
        "room_floor",
        "meeting_table",
        "console",
        "hallway_midpoint",
        "space_window"
    };

    private static readonly HashSet<string> ValidAnchorCorners = new(StringComparer.OrdinalIgnoreCase)
    {
        "top_left",
        "top_right",
        "bottom_left",
        "bottom_right"
    };

    public static IReadOnlyList<string> Validate(SkeldThemeConfig? config)
    {
        var errors = new List<string>();
        if (config is null)
        {
            errors.Add("Configuration object cannot be null.");
            return errors;
        }

        if (config.SchemaVersion != 1)
        {
            errors.Add($"Unsupported schemaVersion '{config.SchemaVersion}'. Expected 1.");
        }

        if (string.IsNullOrWhiteSpace(config.ThemeId))
        {
            errors.Add("themeId must be a non-empty string.");
        }

        if (string.IsNullOrWhiteSpace(config.Map))
        {
            errors.Add("map must be a non-empty string.");
        }

        if (config.Rooms is null || config.Rooms.Count == 0)
        {
            errors.Add("rooms dictionary must be non-null and contain all required Skeld rooms.");
        }
        else
        {
            foreach (string requiredRoom in RequiredSkeldRooms)
            {
                if (!config.Rooms.ContainsKey(requiredRoom))
                {
                    errors.Add($"Missing required Skeld room '{requiredRoom}' in rooms.");
                }
            }

            foreach ((string roomName, RoomBoundsConfig? bounds) in config.Rooms)
            {
                if (string.IsNullOrWhiteSpace(roomName))
                {
                    errors.Add("Room name key in rooms cannot be empty or whitespace.");
                    continue;
                }

                if (bounds is null)
                {
                    errors.Add($"Room '{roomName}' bounds cannot be null.");
                    continue;
                }

                if (!bounds.IsValidBounds())
                {
                    errors.Add($"Room '{roomName}' has invalid bounds (minX={bounds.MinX}, maxX={bounds.MaxX}, minY={bounds.MinY}, maxY={bounds.MaxY}). Require finite values with minX < maxX and minY < maxY.");
                }
            }
        }

        if (config.Props is null)
        {
            errors.Add("props list cannot be null.");
            return errors;
        }

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < config.Props.Count; i++)
        {
            PropPlacementConfig? prop = config.Props[i];
            string label = prop is not null && !string.IsNullOrWhiteSpace(prop.Id)
                ? $"prop '{prop.Id}' (index {i})"
                : $"prop at index {i}";

            if (prop is null)
            {
                errors.Add($"Prop at index {i} cannot be null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(prop.Id))
            {
                errors.Add($"Prop at index {i} must have a non-empty id.");
            }
            else if (!seenIds.Add(prop.Id))
            {
                errors.Add($"Duplicate prop id '{prop.Id}'. Prop IDs must be unique.");
            }

            if (string.IsNullOrWhiteSpace(prop.Sprite))
            {
                errors.Add($"{label} must specify a non-empty sprite filename.");
            }

            if (!float.IsFinite(prop.X) || !float.IsFinite(prop.Y))
            {
                errors.Add($"{label} has non-finite coordinates ({prop.X}, {prop.Y}).");
            }

            if (string.IsNullOrWhiteSpace(prop.Room))
            {
                errors.Add($"{label} must specify a non-empty room.");
            }
            else if (config.Rooms is null || !config.Rooms.TryGetValue(prop.Room, out RoomBoundsConfig? roomBounds) || roomBounds is null)
            {
                errors.Add($"{label} references unknown room '{prop.Room}'.");
            }
            else if (roomBounds.IsValidBounds() && float.IsFinite(prop.X) && float.IsFinite(prop.Y) && !roomBounds.Contains(prop.X, prop.Y))
            {
                errors.Add($"{label} coordinates ({prop.X}, {prop.Y}) lie outside room '{prop.Room}' bounds [{roomBounds.MinX}..{roomBounds.MaxX}, {roomBounds.MinY}..{roomBounds.MaxY}].");
            }

            if (!float.IsFinite(prop.Scale) || prop.Scale <= 0f || prop.Scale > 5f)
            {
                errors.Add($"{label} has invalid scale {prop.Scale}. Require finite value in (0, 5].");
            }

            if (!float.IsFinite(prop.Rotation) || prop.Rotation < -360f || prop.Rotation > 360f)
            {
                errors.Add($"{label} has invalid rotation {prop.Rotation}. Require finite value in [-360, 360].");
            }

            if (!DepthSortUtility.TryParseLayer(prop.Layer, out _))
            {
                errors.Add($"{label} has invalid layer '{prop.Layer}'. Expected 'ysort', 'background', or 'foreground'.");
            }

            if (!float.IsFinite(prop.PivotX) || prop.PivotX < 0f || prop.PivotX > 1f)
            {
                errors.Add($"{label} has invalid pivotX {prop.PivotX}. Require finite value in [0, 1].");
            }

            if (!float.IsFinite(prop.PivotY) || prop.PivotY < 0f || prop.PivotY > 1f)
            {
                errors.Add($"{label} has invalid pivotY {prop.PivotY}. Require finite value in [0, 1].");
            }

            if (prop.Animation is not null)
            {
                ValidateAnimation(prop.Animation, label, errors);
            }

            if (prop.Anchor is not null)
            {
                ValidateAnchor(prop.Anchor, label, errors);
            }
        }

        return errors;
    }

    private static void ValidateAnimation(PropAnimationConfig animation, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(animation.Type) || !ValidAnimationTypes.Contains(animation.Type))
        {
            errors.Add($"{label} has invalid animation type '{animation.Type}'. Expected 'none', 'frames', 'sway', or 'twinkle'.");
            return;
        }

        if (string.Equals(animation.Type, "frames", StringComparison.OrdinalIgnoreCase))
        {
            if (animation.Frames is null || animation.Frames.Count == 0)
            {
                errors.Add($"{label} has 'frames' animation without any frame filenames.");
            }
            else
            {
                for (int f = 0; f < animation.Frames.Count; f++)
                {
                    if (string.IsNullOrWhiteSpace(animation.Frames[f]))
                    {
                        errors.Add($"{label} animation frame at index {f} cannot be empty.");
                    }
                }
            }

            if (!float.IsFinite(animation.Fps) || animation.Fps <= 0f)
            {
                errors.Add($"{label} 'frames' animation must have finite fps > 0 (got {animation.Fps}).");
            }
        }
        else if (string.Equals(animation.Type, "sway", StringComparison.OrdinalIgnoreCase))
        {
            if (!float.IsFinite(animation.Speed) || animation.Speed < 0f)
            {
                errors.Add($"{label} 'sway' animation must have finite speed >= 0 (got {animation.Speed}).");
            }

            if (!float.IsFinite(animation.Amplitude) || animation.Amplitude < 0f)
            {
                errors.Add($"{label} 'sway' animation must have finite amplitude >= 0 (got {animation.Amplitude}).");
            }
        }
        else if (string.Equals(animation.Type, "twinkle", StringComparison.OrdinalIgnoreCase))
        {
            if (!float.IsFinite(animation.Speed) || animation.Speed < 0f)
            {
                errors.Add($"{label} 'twinkle' animation must have finite speed >= 0 (got {animation.Speed}).");
            }

            if (!float.IsFinite(animation.Amplitude) || animation.Amplitude < 0f || animation.Amplitude > 1f)
            {
                errors.Add($"{label} 'twinkle' animation must have finite amplitude in [0, 1] (got {animation.Amplitude}).");
            }
        }
    }

    private static void ValidateAnchor(PropAnchorConfig anchor, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(anchor.Type) || !ValidAnchorTypes.Contains(anchor.Type))
        {
            errors.Add($"{label} has invalid anchor type '{anchor.Type}'.");
            return;
        }

        if (!float.IsFinite(anchor.NormX) || anchor.NormX < 0f || anchor.NormX > 1f)
        {
            errors.Add($"{label} anchor has invalid normX {anchor.NormX}. Require finite value in [0, 1].");
        }

        if (!float.IsFinite(anchor.NormY) || anchor.NormY < 0f || anchor.NormY > 1f)
        {
            errors.Add($"{label} anchor has invalid normY {anchor.NormY}. Require finite value in [0, 1].");
        }

        if (!float.IsFinite(anchor.OffsetX) || !float.IsFinite(anchor.OffsetY))
        {
            errors.Add($"{label} anchor has non-finite offset ({anchor.OffsetX}, {anchor.OffsetY}).");
        }

        if (!float.IsFinite(anchor.ClearanceRadius) || anchor.ClearanceRadius < 0f || anchor.ClearanceRadius > 3f)
        {
            errors.Add($"{label} anchor has invalid clearanceRadius {anchor.ClearanceRadius}. Require finite value in [0, 3].");
        }

        if (string.Equals(anchor.Type, "room_corner", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(anchor.Corner) &&
            !ValidAnchorCorners.Contains(anchor.Corner))
        {
            errors.Add($"{label} anchor has invalid corner '{anchor.Corner}'. Expected top_left, top_right, bottom_left, or bottom_right.");
        }

        if (string.Equals(anchor.Type, "hallway_midpoint", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(anchor.TargetRoom))
        {
            errors.Add($"{label} 'hallway_midpoint' anchor requires a non-empty targetRoom.");
        }
    }
}
