using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using UnityEngine;

namespace AmongUsChristmasTheme.Themes.Christmas;

/// <summary>
/// Spawns cached Skeld and Dropship Lobby Christmas props using runtime
/// <see cref="SceneAnchorResolver"/> grounding, YSort depth math, and deltaTime animations.
/// Performs zero disk I/O and zero texture decoding.
/// </summary>
public static class SkeldPropSpawner
{
    public const string SkeldRootName = "ChristmasTheme_Props";
    public const string LobbyRootName = "ChristmasTheme_LobbyProps";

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

        int spawnedCount = 0;
        int skippedUnsafe = 0;

        for (int i = 0; i < config.Props.Count; i++)
        {
            PropPlacementConfig prop = config.Props[i];
            if (prop is null || string.IsNullOrWhiteSpace(prop.Id) || string.IsNullOrWhiteSpace(prop.Sprite))
            {
                continue;
            }

            SceneAnchorResolver.ResolvedPlacement resolved = SceneAnchorResolver.ResolveSkeldProp(shipStatus, prop);
            if (!resolved.IsValid)
            {
                skippedUnsafe++;
                continue;
            }

            if (SpawnSinglePropAt(root.transform, prop, resolved.Position, context))
            {
                spawnedCount++;
            }
        }

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo(
            $"SkeldPropSpawner spawned {spawnedCount} grounded Christmas prop(s) on The Skeld (skipped {skippedUnsafe} tight corner(s)).");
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

        SceneAnchorResolver.LobbyAnchors anchors = SceneAnchorResolver.ResolveLobbyAnchors(lobby);
        int spawnedCount = 0;

        // 1. Center top-wall Christmas wreath
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_wreath",
            Room = "Dropship",
            Sprite = "wreath.png",
            Scale = 0.78f,
            Layer = "foreground",
            SortingOrderOffset = 3,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig { Type = "sway", Amplitude = 1.8f, Speed = 1.4f }
        }, anchors.TopWallCenter, context) ? 1 : 0;

        // 2. Flanking festive string lights along top frame
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_string_lights_left",
            Room = "Dropship",
            Sprite = StringLightFrames[0],
            Scale = 0.9f,
            Layer = "foreground",
            SortingOrderOffset = 2,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig
            {
                Type = "frames",
                Frames = new List<string>(StringLightFrames),
                Fps = 2.5f
            }
        }, new Vector2(anchors.TopWallCenter.x - 1.8f, anchors.TopWallCenter.y - 0.12f), context) ? 1 : 0;

        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_string_lights_right",
            Room = "Dropship",
            Sprite = StringLightFrames[0],
            Scale = 0.9f,
            Layer = "foreground",
            SortingOrderOffset = 2,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig
            {
                Type = "frames",
                Frames = new List<string>(StringLightFrames),
                Fps = 2.5f
            }
        }, new Vector2(anchors.TopWallCenter.x + 1.8f, anchors.TopWallCenter.y - 0.12f), context) ? 1 : 0;

        // 3. Shimmering icicles along upper frame
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_icicles",
            Room = "Dropship",
            Sprite = "icicles.png",
            Scale = 0.82f,
            Layer = "foreground",
            SortingOrderOffset = 1,
            PivotX = 0.5f,
            PivotY = 0.85f,
            Animation = new PropAnimationConfig { Type = "twinkle", Amplitude = 0.14f, Speed = 2.0f }
        }, new Vector2(anchors.TopWallCenter.x, anchors.TopWallCenter.y - 0.35f), context) ? 1 : 0;

        // 4. Grounded Christmas trees in top-left & top-right corners (YSort base pivot)
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_christmas_tree_tl",
            Room = "Dropship",
            Sprite = "christmas_tree.png",
            Scale = 0.86f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.12f,
            Animation = new PropAnimationConfig { Type = "sway", Amplitude = 1.5f, Speed = 1.5f }
        }, anchors.TopLeftCorner, context) ? 1 : 0;

        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_christmas_tree_tr",
            Room = "Dropship",
            Sprite = "christmas_tree.png",
            Scale = 0.84f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.12f,
            Animation = new PropAnimationConfig { Type = "sway", Amplitude = 1.4f, Speed = 1.35f }
        }, anchors.TopRightCorner, context) ? 1 : 0;

        // 5. Wrapped presents grounded in bottom-left corner
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_wrapped_presents",
            Room = "Dropship",
            Sprite = "wrapped_presents.png",
            Scale = 0.82f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.2f
        }, anchors.BottomLeftCorner, context) ? 1 : 0;

        // 6. Soft floor snowdrift in bottom-right corner (background layer)
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "lobby_snowdrift",
            Room = "Dropship",
            Sprite = "snowdrift.png",
            Scale = 0.85f,
            Layer = "background",
            SortingOrderOffset = 1,
            PivotX = 0.5f,
            PivotY = 0.5f
        }, anchors.BottomRightCorner, context) ? 1 : 0;

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo($"SkeldPropSpawner spawned {spawnedCount} grounded Christmas prop(s) in Dropship Lobby.");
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

    private static bool SpawnSinglePropAt(Transform parent, PropPlacementConfig prop, Vector2 worldPos, IThemeContext context)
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

        float z = DepthSortUtility.CalculateLayerZ(worldPos.y, layer);
        propGo.transform.position = new Vector3(worldPos.x, worldPos.y, z);
        propGo.transform.localScale = new Vector3(prop.Scale, prop.Scale, 1f);
        propGo.transform.localRotation = Quaternion.Euler(0f, 0f, prop.Rotation);

        SpriteRenderer renderer = propGo.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = DepthSortUtility.CalculateSortingOrder(layer, prop.SortingOrderOffset);

        RegisterPropAnimation(propGo.transform, renderer, prop, context);

        if (IsLuminousChristmasSprite(prop.Sprite))
        {
            context.Animations.RegisterLuminous(renderer);
        }

        return true;
    }

    private static bool IsLuminousChristmasSprite(string spriteName)
    {
        return spriteName.StartsWith("string_lights", StringComparison.OrdinalIgnoreCase)
            || spriteName.Equals("icicles.png", StringComparison.OrdinalIgnoreCase)
            || spriteName.Equals("wreath.png", StringComparison.OrdinalIgnoreCase);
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
