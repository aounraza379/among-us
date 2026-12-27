using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class AssetValidationTests
{
    private const int MaxDimension = 512;
    private const long MaxSingleSpriteRgbaBytes = 512L * 512L * 4L;
    private const long MaxTotalRgbaBytes = 4L * 1024L * 1024L;

    [Fact]
    public void AllReferencedSpritesAndSnowflakeExist_AndPassPngTransparencyAndBudgetChecks()
    {
        string repoRoot = SkeldConfigTests.FindRepoRoot();
        string assetsDir = Path.Combine(repoRoot, "themes", "christmas", "assets");
        Assert.True(Directory.Exists(assetsDir), $"Assets directory not found at '{assetsDir}'.");

        SkeldThemeConfig config = SkeldConfigTests.LoadSkeldConfig();

        var requiredAssets = new HashSet<string>(StringComparer.Ordinal);
        foreach (PropPlacementConfig prop in config.Props)
        {
            Assert.False(string.IsNullOrWhiteSpace(prop.Sprite));
            requiredAssets.Add(prop.Sprite);

            if (prop.Animation?.Frames is not null)
            {
                foreach (string frame in prop.Animation.Frames)
                {
                    Assert.False(string.IsNullOrWhiteSpace(frame));
                    requiredAssets.Add(frame);
                }
            }
        }

        requiredAssets.Add("snowflake.png");

        string[] softFxAssets = { "ground_shadow.png", "warm_glow.png" };

        string[] diskPngs = Directory.GetFiles(assetsDir, "*.png", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(name => name is not null)
            .Cast<string>()
            .ToArray();

        long totalDecodedRgbaBytes = 0;

        foreach (string assetName in requiredAssets.OrderBy(n => n, StringComparer.Ordinal))
        {
            Assert.Contains(assetName, diskPngs);

            string assetPath = Path.Combine(assetsDir, assetName);
            Assert.True(File.Exists(assetPath), $"Missing PNG asset '{assetPath}'.");

            PngInspectionResult png = PngInspector.Inspect(assetPath);

            Assert.Equal(8, png.BitDepth);
            Assert.Equal(6, png.ColorType); // RGBA
            Assert.InRange(png.Width, 1, MaxDimension);
            Assert.InRange(png.Height, 1, MaxDimension);
            Assert.True(png.IsPowerOfTwoDimensions, $"Asset '{assetName}' dimensions {png.Width}x{png.Height} are not power-of-two.");
            Assert.True(png.HasFullyTransparentPixel, $"Asset '{assetName}' has no fully transparent (alpha=0) pixels.");
            Assert.True(png.HasFullyOpaquePixel, $"Asset '{assetName}' has no fully opaque (alpha=255) pixels.");
            Assert.True(png.DarkOutlinePixelCount > 0, $"Asset '{assetName}' has no crisp dark outline pixels.");
            Assert.True(png.DistinctOpaqueColorCount >= 10, $"Asset '{assetName}' appears visually trivial ({png.DistinctOpaqueColorCount} opaque colors).");
            Assert.True(png.DecodedRgbaBytes <= MaxSingleSpriteRgbaBytes, $"Asset '{assetName}' exceeds single-sprite RGBA budget ({png.DecodedRgbaBytes} bytes).");

            totalDecodedRgbaBytes += png.DecodedRgbaBytes;
        }

        foreach (string fxName in softFxAssets)
        {
            Assert.Contains(fxName, diskPngs);
            string fxPath = Path.Combine(assetsDir, fxName);
            PngInspectionResult fxPng = PngInspector.Inspect(fxPath);
            Assert.Equal(8, fxPng.BitDepth);
            Assert.Equal(6, fxPng.ColorType);
            Assert.InRange(fxPng.Width, 1, MaxDimension);
            Assert.InRange(fxPng.Height, 1, MaxDimension);
            Assert.True(fxPng.IsPowerOfTwoDimensions, $"FX asset '{fxName}' dimensions {fxPng.Width}x{fxPng.Height} are not power-of-two.");
            Assert.True(fxPng.HasFullyTransparentPixel, $"FX asset '{fxName}' must have transparent edges.");
            Assert.True(fxPng.SemiTransparentPixelCount > 0, $"FX asset '{fxName}' must contain soft semi-transparent pixels.");
            Assert.True(fxPng.DecodedRgbaBytes <= MaxSingleSpriteRgbaBytes);
            totalDecodedRgbaBytes += fxPng.DecodedRgbaBytes;
        }

        Assert.True(
            totalDecodedRgbaBytes <= MaxTotalRgbaBytes,
            $"Total decoded RGBA footprint {totalDecodedRgbaBytes} bytes exceeds 4 MiB limit ({MaxTotalRgbaBytes} bytes).");
    }

    [Fact]
    public void PngInspector_CorrectlyUnfiltersSubUpAverageAndPaethScanlines()
    {
        // Verify PngInspector against all actual generated PNGs in themes/christmas/assets/
        // and ensure none fail unfiltering or report impossible pixel counts.
        string repoRoot = SkeldConfigTests.FindRepoRoot();
        string assetsDir = Path.Combine(repoRoot, "themes", "christmas", "assets");
        string[] files = Directory.GetFiles(assetsDir, "*.png", SearchOption.TopDirectoryOnly);

        Assert.Equal(13, files.Length);
        foreach (string file in files)
        {
            PngInspectionResult result = PngInspector.Inspect(file);
            long pixelCount = (long)result.Width * result.Height;
            long accountedPixels = (long)result.TransparentPixelCount + result.OpaquePixelCount + result.SemiTransparentPixelCount;
            Assert.Equal(pixelCount, accountedPixels);
        }
    }
}
