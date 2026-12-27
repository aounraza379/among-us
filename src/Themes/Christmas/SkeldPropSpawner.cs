using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using UnityEngine;

namespace AmongUsChristmasTheme.Themes.Christmas;

/// <summary>
/// Spawns cached Skeld and Dropship Lobby Christmas props using YSort depth math and deltaTime animations.
/// Performs zero disk I/O and zero texture decoding.
/// </summary>
public static class SkeldPropSpawner
{
    public const string SkeldRootName = "ChristmasTheme_Props";
    public const string LobbyRootName = "ChristmasTheme_LobbyProps";
    private const string GroundShadowSpriteKey = "ground_shadow.png";
    private const string WarmGlowSpriteKey = "warm_glow.png";

    private static readonly string[] StringLightFrames =
    {
        "string_lights_0.png",
        "string_lights_1.png",
        "string_lights_2.png"
    };

    public static void SpawnSkeldProps(
        ShipStatus shipStatus,
        SkeldThemeConfig? config,
        IThemeContext context,
        ThemeManager themeManager)
    {
        if (!shipStatus || context is null || themeManager is null)
        {
            return;
        }

        DestroyExistingChild(shipStatus.transform, SkeldRootName);

        if (config is null || config.Props is null || config.Props.Count == 0)
        {
            themeManager.SpawnedPropCount = 0;
            context.Log.LogWarning("SkeldPropSpawner: no valid Skeld props configuration loaded.");
            return;
        }

        var root = new GameObject(SkeldRootName);
        root.transform.SetParent(shipStatus.transform, false);
        themeManager.TrackSpawnedRoot(root);

        AtmosphereConfig atmosphere = config.Atmosphere ?? new AtmosphereConfig();
        MapAtmosphereController.ApplyMapTint(shipStatus.transform, atmosphere, SkeldRootName, context.Log);

        int spawnedCount = 0;
        for (int i = 0; i < config.Props.Count; i++)
        {
            PropPlacementConfig prop = config.Props[i];
            if (prop is null || string.IsNullOrWhiteSpace(prop.Id) || string.IsNullOrWhiteSpace(prop.Sprite))
            {
                continue;
            }

            if (SpawnSingleProp(root.transform, prop, atmosphere, context))
            {
                spawnedCount++;
            }
        }

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo($"SkeldPropSpawner spawned {spawnedCount} Christmas prop(s) on The Skeld.");
    }

    public static void SpawnLobbyProps(
        LobbyBehaviour lobby,
        IThemeContext context,
        ThemeManager themeManager)
    {
        if (!lobby || context is null || themeManager is null)
        {
            return;
        }

        DestroyExistingChild(lobby.transform, LobbyRootName);

        var root = new GameObject(LobbyRootName);
        root.transform.SetParent(lobby.transform, false);
        themeManager.TrackSpawnedRoot(root);

        AtmosphereConfig atmosphere = themeManager.CurrentConfig?.Atmosphere ?? new AtmosphereConfig();
        MapAtmosphereController.ApplyMapTint(lobby.transform, atmosphere, LobbyRootName, context.Log);

        int spawnedCount = 0;

        spawnedCount += SpawnSingleProp(root.transform, new PropPlacementConfig
        {
            Id = "lobby_christmas_tree",
            Room = "Dropship",
            Sprite = "christmas_tree.png",
            X = -1.8f,
            Y = 2.2f,
            Scale = 0.9f,
            Rotation = 0f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.12f,
            Animation = new PropAnimationConfig
            {
                Type = "sway",
                Amplitude = 1.5f,
                Speed = 1.5f
            }
        }, atmosphere, context) ? 1 : 0;

        spawnedCount += SpawnSingleProp(root.transform, new PropPlacementConfig
        {
            Id = "lobby_wreath",
            Room = "Dropship",
            Sprite = "wreath.png",
            X = 0.0f,
            Y = 3.0f,
            Scale = 0.78f,
            Rotation = 0f,
            Layer = "foreground",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig
            {
                Type = "sway",
                Amplitude = 1.8f,
                Speed = 1.4f
            }
        }, atmosphere, context) ? 1 : 0;

        spawnedCount += SpawnSingleProp(root.transform, new PropPlacementConfig
        {
            Id = "lobby_string_lights",
            Room = "Dropship",
            Sprite = "string_lights_0.png",
            X = 0.0f,
            Y = 3.3f,
            Scale = 1.0f,
            Rotation = 0f,
            Layer = "foreground",
            SortingOrderOffset = 1,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig
            {
                Type = "frames",
                Frames = new List<string>(StringLightFrames),
                Fps = 2.5f
            }
        }, atmosphere, context) ? 1 : 0;

        spawnedCount += SpawnSingleProp(root.transform, new PropPlacementConfig
        {
            Id = "lobby_wrapped_presents",
            Room = "Dropship",
            Sprite = "wrapped_presents.png",
            X = -1.2f,
            Y = 1.5f,
            Scale = 0.85f,
            Rotation = 0f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.2f
        }, atmosphere, context) ? 1 : 0;

        spawnedCount += SpawnSingleProp(root.transform, new PropPlacementConfig
        {
            Id = "lobby_snowdrift",
            Room = "Dropship",
            Sprite = "snowdrift.png",
            X = 1.8f,
            Y = 1.2f,
            Scale = 0.85f,
            Rotation = 0f,
            Layer = "background",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.5f
        }, atmosphere, context) ? 1 : 0;

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo($"SkeldPropSpawner spawned {spawnedCount} Christmas prop(s) in Dropship Lobby.");
    }

    internal static Sprite[] ResolveFrames(IReadOnlyList<string> frameNames, float pivotX, float pivotY, IThemeContext context)
    {
        if (frameNames is null || frameNames.Count == 0)
        {
            return Array.Empty<Sprite>();
        }

        var resolved = new List<Sprite>(frameNames.Count);
        for (int i = 0; i < frameNames.Count; i++)
        {
            string frameKey = frameNames[i];
            if (!string.IsNullOrWhiteSpace(frameKey) &&
                context.Sprites.TryGetSprite(frameKey, pivotX, pivotY, out Sprite? frameSprite) &&
                frameSprite != null)
            {
                resolved.Add(frameSprite);
            }
        }

        return resolved.ToArray();
    }

    private static bool SpawnSingleProp(
        Transform parent,
        PropPlacementConfig prop,
        AtmosphereConfig atmosphere,
        IThemeContext context)
    {
        if (!DepthSortUtility.TryParseLayer(prop.Layer, out PropLayer layer))
        {
            layer = PropLayer.YSort;
        }

        if (!context.Sprites.TryGetSprite(prop.Sprite, prop.PivotX, prop.PivotY, out Sprite? sprite) || sprite == null)
        {
            context.Log.LogWarning($"SkeldPropSpawner skipped '{prop.Id}': missing cached sprite '{prop.Sprite}'.");
            return false;
        }

        var propGo = new GameObject(prop.Id);
        propGo.transform.SetParent(parent, false);

        float z = DepthSortUtility.CalculateLayerZ(prop.Y, layer);
        propGo.transform.position = new Vector3(prop.X, prop.Y, z);
        propGo.transform.localScale = new Vector3(prop.Scale, prop.Scale, 1f);
        propGo.transform.localRotation = Quaternion.Euler(0f, 0f, prop.Rotation);

        SpriteRenderer renderer = propGo.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = DepthSortUtility.CalculateSortingOrder(layer, prop.SortingOrderOffset);

        AttachContactShadowIfNeeded(propGo.transform, prop, layer, atmosphere, context);
        AttachWarmGlowIfNeeded(propGo.transform, prop, renderer.sortingOrder, atmosphere, context);

        RegisterPropAnimation(propGo.transform, renderer, prop, context);
        return true;
    }

    private static void AttachContactShadowIfNeeded(
        Transform propTransform,
        PropPlacementConfig prop,
        PropLayer layer,
        AtmosphereConfig atmosphere,
        IThemeContext context)
    {
        bool shouldCast = prop.CastShadow ?? (atmosphere.EnableContactShadows && layer == PropLayer.YSort);
        if (!shouldCast)
        {
            return;
        }

        if (!context.Sprites.TryGetSprite(GroundShadowSpriteKey, 0.5f, 0.5f, out Sprite? shadowSprite) || shadowSprite == null)
        {
            return;
        }

        var shadowGo = new GameObject($"{prop.Id}_Shadow");
        shadowGo.transform.SetParent(propTransform, false);
        bool isTree = prop.Sprite.Contains("tree", StringComparison.OrdinalIgnoreCase);
        shadowGo.transform.localPosition = new Vector3(0f, isTree ? -0.05f : -0.04f, 0.002f);
        shadowGo.transform.localScale = isTree ? new Vector3(1.55f, 0.9f, 1f) : new Vector3(1.05f, 0.72f, 1f);

        SpriteRenderer shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = shadowSprite;
        shadowRenderer.sortingOrder = DepthSortUtility.CalculateSortingOrder(PropLayer.Background, 1);
    }

    private static void AttachWarmGlowIfNeeded(
        Transform propTransform,
        PropPlacementConfig prop,
        int parentSortingOrder,
        AtmosphereConfig atmosphere,
        IThemeContext context)
    {
        bool defaultGlow = prop.Sprite.Contains("tree", StringComparison.OrdinalIgnoreCase)
            || prop.Sprite.Contains("string_lights", StringComparison.OrdinalIgnoreCase);
        bool shouldGlow = prop.EmitGlow ?? (atmosphere.EnableWarmGlows && defaultGlow);
        if (!shouldGlow)
        {
            return;
        }

        if (!context.Sprites.TryGetSprite(WarmGlowSpriteKey, 0.5f, 0.5f, out Sprite? glowSprite) || glowSprite == null)
        {
            return;
        }

        var glowGo = new GameObject($"{prop.Id}_Glow");
        glowGo.transform.SetParent(propTransform, false);
        bool isTree = prop.Sprite.Contains("tree", StringComparison.OrdinalIgnoreCase);
        glowGo.transform.localPosition = new Vector3(0f, isTree ? 0.95f : -0.08f, 0.004f);
        glowGo.transform.localScale = isTree ? new Vector3(2.4f, 2.4f, 1f) : new Vector3(2.2f, 1.35f, 1f);

        SpriteRenderer glowRenderer = glowGo.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = glowSprite;
        glowRenderer.sortingOrder = parentSortingOrder - 1;
        float alpha = float.IsFinite(atmosphere.GlowIntensity) ? Mathf.Clamp01(atmosphere.GlowIntensity) : 0.75f;
        glowRenderer.color = new Color(1f, 0.94f, 0.76f, alpha);

        context.Animations.RegisterTwinkle(glowRenderer, 0.14f, 1.4f);
    }

    private static void RegisterPropAnimation(
        Transform target,
        SpriteRenderer renderer,
        PropPlacementConfig prop,
        IThemeContext context)
    {
        PropAnimationConfig? anim = prop.Animation;
        if (anim is null || string.IsNullOrWhiteSpace(anim.Type))
        {
            return;
        }

        if (string.Equals(anim.Type, "frames", StringComparison.OrdinalIgnoreCase))
        {
            if (anim.Frames is null || anim.Frames.Count == 0)
            {
                return;
            }

            Sprite[] frames = ResolveFrames(anim.Frames, prop.PivotX, prop.PivotY, context);
            if (frames.Length > 0)
            {
                context.Animations.RegisterFrameSequence(renderer, frames, anim.Fps);
            }
        }
        else if (string.Equals(anim.Type, "sway", StringComparison.OrdinalIgnoreCase))
        {
            context.Animations.RegisterSway(target, prop.Rotation, anim.Amplitude, anim.Speed);
        }
        else if (string.Equals(anim.Type, "twinkle", StringComparison.OrdinalIgnoreCase))
        {
            context.Animations.RegisterTwinkle(renderer, anim.Amplitude, anim.Speed);
        }
    }

    private static void DestroyExistingChild(Transform parent, string childName)
    {
        Transform? existing = parent.Find(childName);
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }
    }
}
