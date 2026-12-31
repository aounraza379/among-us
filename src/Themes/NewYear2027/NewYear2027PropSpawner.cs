using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using UnityEngine;

namespace AmongUsChristmasTheme.Themes.NewYear2027;

/// <summary>
/// Spawns Happy New Year 2027 props on The Skeld and Dropship Lobby using runtime
/// <see cref="SceneAnchorResolver"/> grounding and <see cref="DepthSortUtility"/> layering.
/// Performs zero disk I/O and zero texture decoding.
/// </summary>
public static class NewYear2027PropSpawner
{
    public const string SkeldRootName = "NewYear2027Theme_SkeldProps";
    public const string LobbyRootName = "NewYear2027Theme_LobbyProps";

    private static readonly string[] StringLightFrames =
    {
        "ny2027_string_lights_0.png",
        "ny2027_string_lights_1.png",
        "ny2027_string_lights_2.png"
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
            context.Log.LogWarning("NewYear2027PropSpawner: no valid Skeld props configuration loaded.");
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

        // Register outer-space window firework anchors outside Cafeteria, Weapons, Navigation, and Shields.
        context.Weather.ClearFireworkAnchors();
        List<Vector3> fireworkAnchors = SceneAnchorResolver.ResolveSkeldFireworkAnchors(shipStatus);
        for (int i = 0; i < fireworkAnchors.Count; i++)
        {
            context.Weather.RegisterFireworkAnchor(fireworkAnchors[i]);
        }

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo(
            $"NewYear2027PropSpawner spawned {spawnedCount} grounded Skeld prop(s) + {fireworkAnchors.Count} space firework window(s) (skipped {skippedUnsafe} tight corner(s)).");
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

        // 1. Glowing "2027" neon/gold marquee sign mounted cleanly above the center wall.
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_marquee",
            Room = "Dropship",
            Sprite = "ny2027_marquee_2027.png",
            Scale = 0.85f,
            Layer = "foreground",
            SortingOrderOffset = 4,
            PivotX = 0.5f,
            PivotY = 0.5f,
            Animation = new PropAnimationConfig { Type = "twinkle", Amplitude = 0.14f, Speed = 2.2f }
        }, anchors.TopWallCenter, context) ? 1 : 0;

        // 2. Red/gold VIP carpet runner leading up to the customization laptop (background layer: players walk ON it).
        Vector2 carpetPos = new(anchors.LaptopPosition.x, anchors.LaptopPosition.y - 1.15f);
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_vip_carpet",
            Room = "Dropship",
            Sprite = "ny2027_vip_carpet.png",
            Scale = 0.85f,
            Layer = "background",
            SortingOrderOffset = 1,
            PivotX = 0.5f,
            PivotY = 0.5f
        }, carpetPos, context) ? 1 : 0;

        // 3. Hanging festive fairy lights / bunting draped along the top frame (left & right of marquee).
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_lights_left",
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
                Fps = 2.4f
            }
        }, new Vector2(anchors.TopWallCenter.x - 1.85f, anchors.TopWallCenter.y - 0.15f), context) ? 1 : 0;

        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_lights_right",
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
                Fps = 2.4f
            }
        }, new Vector2(anchors.TopWallCenter.x + 1.85f, anchors.TopWallCenter.y - 0.15f), context) ? 1 : 0;

        // 4. Gold & black balloon clusters anchored neatly in interior corners (YSort base pivot).
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_balloons_tl",
            Room = "Dropship",
            Sprite = "ny2027_balloons.png",
            Scale = 0.8f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.12f,
            Animation = new PropAnimationConfig { Type = "sway", Amplitude = 2.2f, Speed = 1.6f }
        }, anchors.TopLeftCorner, context) ? 1 : 0;

        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_balloons_tr",
            Room = "Dropship",
            Sprite = "ny2027_balloons.png",
            Scale = 0.8f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.12f,
            Animation = new PropAnimationConfig { Type = "sway", Amplitude = 2.2f, Speed = 1.4f }
        }, anchors.TopRightCorner, context) ? 1 : 0;

        // 5. VIP stanchion / party barrel & firework crate accents in bottom corners (YSort base pivot).
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_party_barrel_bl",
            Room = "Dropship",
            Sprite = "ny2027_party_barrel.png",
            Scale = 0.72f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.15f
        }, anchors.BottomLeftCorner, context) ? 1 : 0;

        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_firework_crates_br",
            Room = "Dropship",
            Sprite = "ny2027_firework_crates.png",
            Scale = 0.72f,
            Layer = "ysort",
            SortingOrderOffset = 0,
            PivotX = 0.5f,
            PivotY = 0.15f
        }, anchors.BottomRightCorner, context) ? 1 : 0;

        // 6. Subtle gold star floor decal at Dropship center (background layer).
        spawnedCount += SpawnSinglePropAt(root.transform, new PropPlacementConfig
        {
            Id = "ny2027_lobby_center_star",
            Room = "Dropship",
            Sprite = "ny2027_star_decal.png",
            Scale = 0.68f,
            Layer = "background",
            SortingOrderOffset = 1,
            PivotX = 0.5f,
            PivotY = 0.5f
        }, anchors.Center, context) ? 1 : 0;

        // Register distant lobby space fireworks outside the Dropship window arcs.
        context.Weather.ClearFireworkAnchors();
        context.Weather.RegisterFireworkAnchor(new Vector3(anchors.Center.x - 4.4f, anchors.TopWallCenter.y + 1.8f, 0.5f));
        context.Weather.RegisterFireworkAnchor(new Vector3(anchors.Center.x + 4.4f, anchors.TopWallCenter.y + 1.8f, 0.5f));
        context.Weather.RegisterFireworkAnchor(new Vector3(anchors.Center.x - 2.0f, anchors.TopWallCenter.y + 2.4f, 0.5f));
        context.Weather.RegisterFireworkAnchor(new Vector3(anchors.Center.x + 2.0f, anchors.TopWallCenter.y + 2.4f, 0.5f));

        themeManager.SpawnedPropCount = spawnedCount;
        context.Log.LogInfo($"NewYear2027PropSpawner spawned {spawnedCount} VIP Countdown Lounge prop(s) in Dropship Lobby.");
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
            context.Log.LogWarning($"NewYear2027PropSpawner skipped '{prop.Id}': missing cached sprite '{prop.Sprite}'.");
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

        if (IsLuminousNewYearSprite(prop.Sprite))
        {
            context.Animations.RegisterLuminous(renderer);
        }

        return true;
    }

    private static bool IsLuminousNewYearSprite(string spriteName)
    {
        return spriteName.StartsWith("ny2027_string_lights", StringComparison.OrdinalIgnoreCase)
            || spriteName.StartsWith("ny2027_disco_ball", StringComparison.OrdinalIgnoreCase)
            || spriteName.Equals("ny2027_wall_plaque.png", StringComparison.OrdinalIgnoreCase)
            || spriteName.Equals("ny2027_marquee_2027.png", StringComparison.OrdinalIgnoreCase)
            || spriteName.Equals("ny2027_banner.png", StringComparison.OrdinalIgnoreCase);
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
