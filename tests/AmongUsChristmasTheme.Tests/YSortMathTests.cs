using System;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class YSortMathTests
{
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1000f, 1f)]
    [InlineData(-500f, -0.5f)]
    [InlineData(3.6f, 0.0036f)]
    [InlineData(-15.7f, -0.0157f)]
    public void CalculateYSortZ_MatchesYDividedBy1000(float worldY, float expectedZ)
    {
        float actualZ = DepthSortUtility.CalculateYSortZ(worldY);
        Assert.Equal(expectedZ, actualZ, precision: 6);
    }

    [Theory]
    [InlineData(4.5f, 3.6f, 2.8f)]
    [InlineData(-10.0f, -10.8f, -11.5f)]
    [InlineData(0.1f, 0.0f, -0.1f)]
    public void CalculateYSortZ_EnforcesPlayerBehindTopAndInFrontOfBase(float playerAboveY, float treeBaseY, float playerBelowY)
    {
        float playerAboveZ = DepthSortUtility.CalculateYSortZ(playerAboveY);
        float treeZ = DepthSortUtility.CalculateYSortZ(treeBaseY);
        float playerBelowZ = DepthSortUtility.CalculateYSortZ(playerBelowY);

        // In Among Us (camera at negative Z looking toward +Z): larger Z = further away (behind prop)
        Assert.True(playerAboveZ > treeZ, $"Expected playerAboveZ ({playerAboveZ}) > treeZ ({treeZ}).");
        Assert.True(playerBelowZ < treeZ, $"Expected playerBelowZ ({playerBelowZ}) < treeZ ({treeZ}).");
    }

    [Theory]
    [InlineData(3.6f)]
    [InlineData(0f)]
    [InlineData(-12.4f)]
    public void BackgroundAndForegroundLayers_MaintainStrictZAndSortingOrderSeparation(float worldY)
    {
        float backgroundZ = DepthSortUtility.CalculateLayerZ(worldY, PropLayer.Background);
        float ySortZ = DepthSortUtility.CalculateLayerZ(worldY, PropLayer.YSort);
        float foregroundZ = DepthSortUtility.CalculateLayerZ(worldY, PropLayer.Foreground);

        Assert.Equal((worldY / 1000f) + 0.05f, backgroundZ, precision: 6);
        Assert.Equal(worldY / 1000f, ySortZ, precision: 6);
        Assert.Equal((worldY / 1000f) - 0.05f, foregroundZ, precision: 6);
        Assert.True(backgroundZ > ySortZ);
        Assert.True(ySortZ > foregroundZ);

        Assert.Equal(0, DepthSortUtility.CalculateSortingOrder(PropLayer.Background));
        Assert.Equal(50, DepthSortUtility.CalculateSortingOrder(PropLayer.Foreground));
        Assert.Equal(2, DepthSortUtility.CalculateSortingOrder(PropLayer.Background, 2));
        Assert.Equal(51, DepthSortUtility.CalculateSortingOrder(PropLayer.Foreground, 1));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void CalculateYSortZ_And_CalculateLayerZ_RejectNonFiniteInputs(float badY)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DepthSortUtility.CalculateYSortZ(badY));
        Assert.Throws<ArgumentOutOfRangeException>(() => DepthSortUtility.CalculateLayerZ(badY, PropLayer.YSort));
        Assert.Throws<ArgumentOutOfRangeException>(() => DepthSortUtility.CalculateLayerZ(0f, PropLayer.Foreground, badY));
    }

    [Theory]
    [InlineData("ysort", PropLayer.YSort)]
    [InlineData("YSort", PropLayer.YSort)]
    [InlineData("background", PropLayer.Background)]
    [InlineData("Foreground", PropLayer.Foreground)]
    public void ParseLayer_ParsesValidLayerNamesCaseInsensitively(string input, PropLayer expected)
    {
        Assert.True(DepthSortUtility.TryParseLayer(input, out PropLayer parsed));
        Assert.Equal(expected, parsed);
        Assert.Equal(expected, DepthSortUtility.ParseLayer(input));
    }
}
