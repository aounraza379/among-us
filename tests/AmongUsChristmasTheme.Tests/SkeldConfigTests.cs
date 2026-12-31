using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class SkeldConfigTests
{
    private static readonly string[] RequiredRooms =
    {
        "Cafeteria",
        "Admin",
        "Weapons",
        "Navigation",
        "MedBay",
        "Electrical",
        "Storage"
    };

    [Fact]
    public void SkeldJson_PassesSchemaAndValidatorWithZeroErrors()
    {
        SkeldThemeConfig config = LoadSkeldConfig();

        Assert.False(string.IsNullOrWhiteSpace(config.ThemeId));
        Assert.Equal("christmas", config.ThemeId);
        Assert.Equal(1, config.SchemaVersion);
        Assert.Equal("Skeld", config.Map);

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);
        Assert.Empty(errors);
    }

    [Fact]
    public void SkeldJson_ContainsAllSevenRequiredRoomsWithValidBoundsAndProps()
    {
        SkeldThemeConfig config = LoadSkeldConfig();

        foreach (string room in RequiredRooms)
        {
            Assert.True(config.Rooms.ContainsKey(room), $"Missing required Skeld room '{room}'.");
            RoomBoundsConfig bounds = config.Rooms[room];
            Assert.True(bounds.IsValidBounds(), $"Room '{room}' bounds are invalid.");

            int propCount = config.Props.Count(p => string.Equals(p.Room, room, StringComparison.Ordinal));
            Assert.True(propCount >= 2, $"Room '{room}' should have at least 2 props, found {propCount}.");
        }
    }

    [Fact]
    public void SkeldJson_CoversAll14SkeldRoomsAndHallways_WithRuntimeSceneAnchors()
    {
        string[] all14RoomsAndHallways =
        {
            "Cafeteria", "Admin", "Weapons", "Navigation", "MedBay", "Electrical", "Storage",
            "O2", "Shields", "Comms", "Security", "UpperEngine", "LowerEngine", "Reactor",
            "Hallways"
        };

        SkeldThemeConfig config = LoadSkeldConfig();

        foreach (string room in all14RoomsAndHallways)
        {
            Assert.True(config.Rooms.ContainsKey(room), $"Missing Skeld room '{room}' in themes/christmas/skeld.json.");
            Assert.True(config.Rooms[room].IsValidBounds(), $"Room '{room}' has invalid bounds.");
            int count = config.Props.Count(p => string.Equals(p.Room, room, StringComparison.Ordinal));
            Assert.True(count >= 2, $"Expected at least 2 Christmas props in '{room}', found {count}.");
        }

        foreach (PropPlacementConfig prop in config.Props)
        {
            Assert.NotNull(prop.Anchor);
            Assert.False(
                string.Equals(prop.Anchor!.Type, "absolute", StringComparison.OrdinalIgnoreCase),
                $"Christmas prop '{prop.Id}' must use a runtime SceneAnchorResolver anchor rather than blind absolute coordinates.");
        }
    }

    [Fact]
    public void SkeldJson_AllPropsHaveUniqueIds_InRoomBounds_ValidLayerAndAnimation()
    {
        SkeldThemeConfig config = LoadSkeldConfig();
        Assert.NotEmpty(config.Props);

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (PropPlacementConfig prop in config.Props)
        {
            Assert.False(string.IsNullOrWhiteSpace(prop.Id));
            Assert.True(seenIds.Add(prop.Id), $"Duplicate prop id '{prop.Id}'.");

            Assert.True(config.Rooms.TryGetValue(prop.Room, out RoomBoundsConfig? bounds), $"Unknown room '{prop.Room}'.");
            Assert.NotNull(bounds);
            Assert.True(bounds.Contains(prop.X, prop.Y), $"Prop '{prop.Id}' ({prop.X}, {prop.Y}) is outside room '{prop.Room}' bounds.");

            Assert.True(DepthSortUtility.TryParseLayer(prop.Layer, out _), $"Prop '{prop.Id}' has invalid layer '{prop.Layer}'.");

            if (prop.Animation is not null)
            {
                Assert.Contains(prop.Animation.Type.ToLowerInvariant(), new[] { "none", "frames", "sway", "twinkle" });
                if (string.Equals(prop.Animation.Type, "frames", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.NotNull(prop.Animation.Frames);
                    Assert.NotEmpty(prop.Animation.Frames);
                    Assert.True(prop.Animation.Fps > 0f);
                }
            }
        }
    }

    [Theory]
    [InlineData(100f, 0f)]
    [InlineData(-100f, 0f)]
    [InlineData(0f, 100f)]
    [InlineData(0f, -100f)]
    public void Validate_RejectsOutOfBoundsPropCoordinates(float badX, float badY)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].X = badX;
        config.Props[0].Y = badY;

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("outside room", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsUnknownRoomReference()
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].Room = "Reactor";

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("unknown room", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsDuplicatePropId()
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props.Add(new PropPlacementConfig
        {
            Id = config.Props[0].Id,
            Room = "Admin",
            Sprite = "wreath.png",
            X = 3.0f,
            Y = -7.0f,
            Layer = "foreground"
        });

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("Duplicate prop id", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Cafeteria")]
    [InlineData("Admin")]
    [InlineData("Weapons")]
    [InlineData("Navigation")]
    [InlineData("MedBay")]
    [InlineData("Electrical")]
    [InlineData("Storage")]
    public void Validate_RejectsMissingRequiredSkeldRoom(string missingRoom)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Rooms.Remove(missingRoom);

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains(missingRoom, StringComparison.Ordinal) && e.Contains("Missing required Skeld room", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("invalid_layer", "invalid layer")]
    [InlineData("ysort", null)]
    public void Validate_ChecksLayerName(string layerName, string? expectedErrorSubstring)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].Layer = layerName;

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        if (expectedErrorSubstring is null)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Contains(errors, e => e.Contains(expectedErrorSubstring, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(-1)]
    public void Validate_RejectsUnsupportedSchemaVersion(int badVersion)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.SchemaVersion = badVersion;

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.Contains(errors, e => e.Contains("schemaVersion", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsEmptyThemeIdOrMap(string blank)
    {
        SkeldThemeConfig config1 = CreateValidMinimalConfig();
        config1.ThemeId = blank;
        Assert.Contains(ThemeConfigValidator.Validate(config1), e => e.Contains("themeId", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig config2 = CreateValidMinimalConfig();
        config2.Map = blank;
        Assert.Contains(ThemeConfigValidator.Validate(config2), e => e.Contains("map", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(5f, 5f, 0f, 5f)]
    [InlineData(6f, 2f, 0f, 5f)]
    [InlineData(0f, 5f, 3f, 3f)]
    [InlineData(0f, 5f, 4f, 1f)]
    [InlineData(float.NaN, 5f, 0f, 5f)]
    [InlineData(0f, float.PositiveInfinity, 0f, 5f)]
    public void Validate_RejectsInvalidRoomBounds(float minX, float maxX, float minY, float maxY)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Rooms["Cafeteria"] = new RoomBoundsConfig
        {
            MinX = minX,
            MaxX = maxX,
            MinY = minY,
            MaxY = maxY
        };

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.Contains(errors, e => e.Contains("invalid bounds", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(-0.01f, 0.5f)]
    [InlineData(1.01f, 0.5f)]
    [InlineData(0.5f, -0.01f)]
    [InlineData(0.5f, 1.01f)]
    [InlineData(float.NaN, 0.5f)]
    [InlineData(0.5f, float.PositiveInfinity)]
    public void Validate_RejectsOutOfRangePivot(float pivotX, float pivotY)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].PivotX = pivotX;
        config.Props[0].PivotY = pivotY;

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.Contains(errors, e => e.Contains("pivot", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(0f, 0f, "scale")]
    [InlineData(-0.5f, 0f, "scale")]
    [InlineData(5.01f, 0f, "scale")]
    [InlineData(float.NaN, 0f, "scale")]
    [InlineData(1f, -360.1f, "rotation")]
    [InlineData(1f, 360.1f, "rotation")]
    [InlineData(1f, float.NegativeInfinity, "rotation")]
    public void Validate_RejectsInvalidScaleAndRotation(float scale, float rotation, string expectedError)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].Scale = scale;
        config.Props[0].Rotation = rotation;

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.Contains(errors, e => e.Contains(expectedError, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Validate_RejectsFramesAnimationWithNonPositiveOrNonFiniteFps(float badFps)
    {
        SkeldThemeConfig config = CreateValidMinimalConfig();
        config.Props[0].Animation = new PropAnimationConfig
        {
            Type = "frames",
            Frames = new List<string> { "string_lights_0.png", "string_lights_1.png" },
            Fps = badFps
        };

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);

        Assert.Contains(errors, e => e.Contains("fps", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsFramesAnimationWithEmptyOrBlankFrames_AndInvalidSwayTwinkleOrUnknownType()
    {
        SkeldThemeConfig emptyFrames = CreateValidMinimalConfig();
        emptyFrames.Props[0].Animation = new PropAnimationConfig
        {
            Type = "frames",
            Frames = new List<string>(),
            Fps = 2.5f
        };
        Assert.Contains(ThemeConfigValidator.Validate(emptyFrames), e => e.Contains("without any frame", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig blankFrameEntry = CreateValidMinimalConfig();
        blankFrameEntry.Props[0].Animation = new PropAnimationConfig
        {
            Type = "frames",
            Frames = new List<string> { "string_lights_0.png", " " },
            Fps = 2.5f
        };
        Assert.Contains(ThemeConfigValidator.Validate(blankFrameEntry), e => e.Contains("cannot be empty", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig badSway = CreateValidMinimalConfig();
        badSway.Props[0].Animation = new PropAnimationConfig { Type = "sway", Speed = -1f, Amplitude = -0.5f };
        IReadOnlyList<string> swayErrors = ThemeConfigValidator.Validate(badSway);
        Assert.Contains(swayErrors, e => e.Contains("speed", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(swayErrors, e => e.Contains("amplitude", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig badTwinkle = CreateValidMinimalConfig();
        badTwinkle.Props[0].Animation = new PropAnimationConfig { Type = "twinkle", Speed = 1f, Amplitude = 1.5f };
        Assert.Contains(ThemeConfigValidator.Validate(badTwinkle), e => e.Contains("twinkle", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig unknownType = CreateValidMinimalConfig();
        unknownType.Props[0].Animation = new PropAnimationConfig { Type = "bounce" };
        Assert.Contains(ThemeConfigValidator.Validate(unknownType), e => e.Contains("invalid animation type", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SkeldJson_HasNoDuplicateRoomsByCase_AndNoStackedPropsAtIdenticalCoordinates()
    {
        SkeldThemeConfig config = LoadSkeldConfig();

        var caseInsensitiveRooms = new HashSet<string>(config.Rooms.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(config.Rooms.Count, caseInsensitiveRooms.Count);

        foreach (IGrouping<string, PropPlacementConfig> roomGroup in config.Props.GroupBy(p => p.Room, StringComparer.Ordinal))
        {
            List<PropPlacementConfig> props = roomGroup.ToList();
            for (int i = 0; i < props.Count; i++)
            {
                Assert.InRange(props[i].Scale, 0.0001f, 5f);
                Assert.InRange(props[i].Rotation, -360f, 360f);
                Assert.InRange(props[i].PivotX, 0f, 1f);
                Assert.InRange(props[i].PivotY, 0f, 1f);

                for (int j = i + 1; j < props.Count; j++)
                {
                    float dx = props[i].X - props[j].X;
                    float dy = props[i].Y - props[j].Y;
                    float distSq = (dx * dx) + (dy * dy);
                    Assert.True(
                        distSq > 0.01f,
                        $"Props '{props[i].Id}' and '{props[j].Id}' in room '{roomGroup.Key}' are stacked too closely at ({props[i].X}, {props[i].Y}) vs ({props[j].X}, {props[j].Y}).");
                }
            }
        }
    }

    [Fact]
    public void ThemeConfigSerializer_RejectsMalformedJson_AndRoundTripsValidConfig()
    {
        Assert.False(ThemeConfigSerializer.TryDeserialize("", out _, out _));
        Assert.False(ThemeConfigSerializer.TryDeserialize("{ invalid json", out _, out _));

        SkeldThemeConfig original = CreateValidMinimalConfig();
        string json = ThemeConfigSerializer.Serialize(original);
        Assert.True(ThemeConfigSerializer.TryDeserialize(json, out SkeldThemeConfig? roundTripped, out string? error));
        Assert.Null(error);
        Assert.NotNull(roundTripped);
        Assert.Equal(original.ThemeId, roundTripped.ThemeId);
        Assert.Equal(original.Props.Count, roundTripped.Props.Count);
        Assert.Empty(ThemeConfigValidator.Validate(roundTripped));
    }

    internal static SkeldThemeConfig LoadSkeldConfig()
    {
        string repoRoot = FindRepoRoot();
        string skeldJsonPath = Path.Combine(repoRoot, "themes", "christmas", "skeld.json");
        Assert.True(File.Exists(skeldJsonPath), $"Expected config file at '{skeldJsonPath}'.");
        string json = File.ReadAllText(skeldJsonPath);
        return ThemeConfigSerializer.Deserialize(json);
    }

    internal static string FindRepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (!string.IsNullOrEmpty(dir))
        {
            if (File.Exists(Path.Combine(dir, "AmongUsChristmasTheme.sln")) &&
                Directory.Exists(Path.Combine(dir, "themes")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        dir = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(dir))
        {
            if (File.Exists(Path.Combine(dir, "AmongUsChristmasTheme.sln")) &&
                Directory.Exists(Path.Combine(dir, "themes")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing AmongUsChristmasTheme.sln.");
    }

    private static SkeldThemeConfig CreateValidMinimalConfig()
    {
        return new SkeldThemeConfig
        {
            SchemaVersion = 1,
            ThemeId = "christmas",
            Map = "Skeld",
            Rooms = new Dictionary<string, RoomBoundsConfig>
            {
                ["Cafeteria"] = new() { MinX = -6.5f, MaxX = 4.5f, MinY = -2.0f, MaxY = 5.5f },
                ["Admin"] = new() { MinX = 1.5f, MaxX = 7.2f, MinY = -9.5f, MaxY = -5.5f },
                ["Weapons"] = new() { MinX = 7.0f, MaxX = 12.2f, MinY = 0.0f, MaxY = 4.8f },
                ["Navigation"] = new() { MinX = 15.0f, MaxX = 18.6f, MinY = -6.2f, MaxY = -2.2f },
                ["MedBay"] = new() { MinX = -10.6f, MaxX = -6.8f, MinY = -5.6f, MaxY = -1.4f },
                ["Electrical"] = new() { MinX = -10.2f, MaxX = -5.8f, MinY = -12.6f, MaxY = -7.4f },
                ["Storage"] = new() { MinX = -4.6f, MaxX = 1.2f, MinY = -16.6f, MaxY = -9.4f }
            },
            Props = new List<PropPlacementConfig>
            {
                new()
                {
                    Id = "test_tree",
                    Room = "Cafeteria",
                    Sprite = "christmas_tree.png",
                    X = 0.0f,
                    Y = 1.0f,
                    Scale = 1.0f,
                    Rotation = 0.0f,
                    Layer = "ysort",
                    PivotX = 0.5f,
                    PivotY = 0.12f
                }
            }
        };
    }
}
