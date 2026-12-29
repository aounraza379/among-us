using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class NewYear2027ValidationTests
{
    private const int MaxDimension = 512;
    private const long MaxSingleSpriteRgbaBytes = 512L * 512L * 4L;
    private const long MaxTotalRgbaBytes = 4L * 1024L * 1024L;

    private static readonly string[] All14SkeldRooms =
    {
        "Cafeteria",
        "Admin",
        "Weapons",
        "Navigation",
        "MedBay",
        "Electrical",
        "Storage",
        "O2",
        "Shields",
        "Comms",
        "Security",
        "UpperEngine",
        "LowerEngine",
        "Reactor",
        "Hallways"
    };

    [Fact]
    public void NewYear2027SkeldJson_PassesSchemaValidation_AndCoversAll14SkeldRoomsAndHallways()
    {
        SkeldThemeConfig config = LoadNewYear2027Config();

        Assert.Equal(1, config.SchemaVersion);
        Assert.Equal("newyear2027", config.ThemeId);
        Assert.Equal("Skeld", config.Map);

        IReadOnlyList<string> errors = ThemeConfigValidator.Validate(config);
        Assert.Empty(errors);

        foreach (string room in All14SkeldRooms)
        {
            Assert.True(config.Rooms.ContainsKey(room), $"Missing Skeld room '{room}' in themes/newyear2027/skeld.json.");
            Assert.True(config.Rooms[room].IsValidBounds(), $"Invalid bounds for room '{room}'.");

            int count = config.Props.Count(p => string.Equals(p.Room, room, StringComparison.Ordinal));
            Assert.True(count >= 1, $"Expected at least 1 prop in '{room}', found {count}.");
        }

        // Every New Year 2027 prop must use a runtime scene anchor (no blind unanchored coordinates).
        foreach (PropPlacementConfig prop in config.Props)
        {
            Assert.NotNull(prop.Anchor);
            Assert.False(string.Equals(prop.Anchor!.Type, "absolute", StringComparison.OrdinalIgnoreCase),
                $"Prop '{prop.Id}' should use a runtime scene anchor rather than blind absolute coordinates.");
        }
    }

    [Fact]
    public void NewYear2027Assets_ExistPassPngInspection_AndDoNotCollideWithChristmasFilenames()
    {
        string repoRoot = SkeldConfigTests.FindRepoRoot();
        string nyAssetsDir = Path.Combine(repoRoot, "themes", "newyear2027", "assets");
        string christmasAssetsDir = Path.Combine(repoRoot, "themes", "christmas", "assets");

        Assert.True(Directory.Exists(nyAssetsDir), $"Missing New Year 2027 assets directory '{nyAssetsDir}'.");

        string[] nyPngs = Directory.GetFiles(nyAssetsDir, "*.png", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Cast<string>()
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        string[] christmasPngs = Directory.GetFiles(christmasAssetsDir, "*.png", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Cast<string>()
            .ToArray();

        Assert.Equal(16, nyPngs.Length);

        // Ensure zero SpriteCache key collisions between themes.
        string[] collisions = nyPngs.Intersect(christmasPngs, StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.Empty(collisions);

        SkeldThemeConfig config = LoadNewYear2027Config();
        var requiredAssets = new HashSet<string>(nyPngs, StringComparer.Ordinal);
        foreach (PropPlacementConfig prop in config.Props)
        {
            Assert.Contains(prop.Sprite, nyPngs);
            if (prop.Animation?.Frames is not null)
            {
                foreach (string frame in prop.Animation.Frames)
                {
                    Assert.Contains(frame, nyPngs);
                }
            }
        }

        long totalDecodedRgbaBytes = 0;
        foreach (string assetName in requiredAssets)
        {
            string assetPath = Path.Combine(nyAssetsDir, assetName);
            PngInspectionResult png = PngInspector.Inspect(assetPath);

            Assert.Equal(8, png.BitDepth);
            Assert.Equal(6, png.ColorType);
            Assert.InRange(png.Width, 1, MaxDimension);
            Assert.InRange(png.Height, 1, MaxDimension);
            Assert.True(png.IsPowerOfTwoDimensions, $"Asset '{assetName}' dimensions {png.Width}x{png.Height} are not power-of-two.");
            Assert.True(png.HasFullyTransparentPixel, $"Asset '{assetName}' has no fully transparent pixels.");
            Assert.True(png.HasFullyOpaquePixel, $"Asset '{assetName}' has no fully opaque pixels.");
            Assert.True(png.DarkOutlinePixelCount > 0, $"Asset '{assetName}' has no dark outline pixels.");
            Assert.True(png.DecodedRgbaBytes <= MaxSingleSpriteRgbaBytes, $"Asset '{assetName}' exceeds single-sprite RGBA budget.");

            totalDecodedRgbaBytes += png.DecodedRgbaBytes;
        }

        Assert.True(
            totalDecodedRgbaBytes <= MaxTotalRgbaBytes,
            $"New Year 2027 total decoded RGBA footprint {totalDecodedRgbaBytes} bytes exceeds 4 MiB limit.");
    }

    [Fact]
    public void Validate_RejectsInvalidAnchorTypesCornersAndMissingHallwayTargetRoom()
    {
        SkeldThemeConfig config = LoadNewYear2027Config();
        config.Props[0].Anchor = new PropAnchorConfig { Type = "unknown_anchor" };
        Assert.Contains(ThemeConfigValidator.Validate(config), e => e.Contains("invalid anchor type", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig badCorner = LoadNewYear2027Config();
        badCorner.Props[0].Anchor = new PropAnchorConfig { Type = "room_corner", Corner = "middle_weird" };
        Assert.Contains(ThemeConfigValidator.Validate(badCorner), e => e.Contains("invalid corner", StringComparison.OrdinalIgnoreCase));

        SkeldThemeConfig badHallway = LoadNewYear2027Config();
        badHallway.Props[0].Anchor = new PropAnchorConfig { Type = "hallway_midpoint", Room = "Cafeteria", TargetRoom = "" };
        Assert.Contains(ThemeConfigValidator.Validate(badHallway), e => e.Contains("targetRoom", StringComparison.OrdinalIgnoreCase));
    }

    private static SkeldThemeConfig LoadNewYear2027Config()
    {
        string repoRoot = SkeldConfigTests.FindRepoRoot();
        string path = Path.Combine(repoRoot, "themes", "newyear2027", "skeld.json");
        Assert.True(File.Exists(path), $"Expected New Year 2027 config at '{path}'.");
        return ThemeConfigSerializer.Deserialize(File.ReadAllText(path));
    }
}
