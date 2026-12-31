using System;
using AmongUsChristmasTheme.Core.ThemeEngine;
using UnityEngine;

namespace AmongUsChristmasTheme.Themes.Christmas;

/// <summary>
/// Christmas theme implementation for The Skeld and Dropship Lobby.
/// Powered by runtime <see cref="SceneAnchorResolver"/> grounding, falling snow,
/// snow-sparkle celebration bursts, and sabotage-reactive festive lights.
/// </summary>
public sealed class ChristmasTheme : ITheme
{
    private const string HudAccentObjectName = "ChristmasTheme_HudAccent";
    private const string MeetingFlairName = "ChristmasTheme_MeetingFlair";
    private const string EndGameFlairName = "ChristmasTheme_EndGameFlair";
    private const string SnowflakeTextureKey = "snowflake.png";
    private const string WreathSpriteKey = "wreath.png";

    private static readonly string[] StringLightFrameKeys =
    {
        "string_lights_0.png",
        "string_lights_1.png",
        "string_lights_2.png"
    };

    private readonly ThemeManager _themeManager;

    public ChristmasTheme(ThemeManager themeManager)
    {
        _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));
    }

    public string Id => "christmas";
    public string DisplayName => "Christmas";
    public string AssetDirectory => "christmas/assets";

    public void OnInitialize(IThemeContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.Sprites.TryGetTexture(SnowflakeTextureKey, out Texture2D? snowflakeTexture);
        context.Weather.EnsureInitialized(snowflakeTexture, context.Log);
        context.Log.LogInfo($"ChristmasTheme initialized ({context.Sprites.LoadedKeys.Count} cached textures).");
    }

    public void OnShipAwake(ShipStatus shipStatus, IThemeContext context)
    {
        if (!shipStatus || context is null)
        {
            return;
        }

        if (shipStatus.TryCast<SkeldShipStatus>() != null)
        {
            SkeldPropSpawner.SpawnSkeldProps(shipStatus, _themeManager.CurrentConfig, context, _themeManager);
            context.Weather.SetSnowEnabled(true);
        }
        else
        {
            _themeManager.SpawnedPropCount = 0;
            context.Weather.SetSnowEnabled(false);
        }
    }

    public void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context)
    {
        if (!lobby || context is null)
        {
            return;
        }

        SkeldPropSpawner.SpawnLobbyProps(lobby, context, _themeManager);
        context.Weather.SetSnowEnabled(true);

        SceneAnchorResolver.LobbyAnchors anchors = SceneAnchorResolver.ResolveLobbyAnchors(lobby);
        context.Weather.TriggerSnowSparkleBurst(new Vector3(anchors.Center.x, anchors.Center.y + 0.4f, 0f), 40);
    }

    public void OnHudStart(HudManager hudManager, IThemeContext context)
    {
        if (!hudManager || context is null)
        {
            return;
        }

        Transform? existing = hudManager.transform.Find(HudAccentObjectName);
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }

        int hudLayer = hudManager.gameObject.layer;

        var hudAccentRoot = new GameObject(HudAccentObjectName)
        {
            layer = hudLayer
        };
        hudAccentRoot.transform.SetParent(hudManager.transform, false);
        // Top-center safe margin above gameplay/task list and away from top-right buttons.
        hudAccentRoot.transform.localPosition = new Vector3(0f, 2.72f, -1f);
        _themeManager.TrackSpawnedRoot(hudAccentRoot);

        if (context.Sprites.TryGetSprite(StringLightFrameKeys[0], 0.5f, 0.5f, out Sprite? lightsSprite) && lightsSprite != null)
        {
            var lightsGo = new GameObject("ChristmasHud_StringLights")
            {
                layer = hudLayer
            };
            lightsGo.transform.SetParent(hudAccentRoot.transform, false);
            lightsGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            lightsGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);

            SpriteRenderer lightsRenderer = lightsGo.AddComponent<SpriteRenderer>();
            lightsRenderer.sprite = lightsSprite;
            lightsRenderer.sortingOrder = 2;

            Sprite[] frames = SkeldPropSpawner.ResolveFrames(StringLightFrameKeys, 0.5f, 0.5f, context);
            if (frames.Length > 0)
            {
                context.Animations.RegisterFrameSequence(lightsRenderer, frames, 2.5f);
            }

            context.Animations.RegisterLuminous(lightsRenderer);
        }

        if (context.Sprites.TryGetSprite(WreathSpriteKey, 0.5f, 0.5f, out Sprite? wreathSprite) && wreathSprite != null)
        {
            var wreathGo = new GameObject("ChristmasHud_Wreath")
            {
                layer = hudLayer
            };
            wreathGo.transform.SetParent(hudAccentRoot.transform, false);
            wreathGo.transform.localPosition = new Vector3(0f, -0.05f, -0.01f);
            wreathGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);

            SpriteRenderer wreathRenderer = wreathGo.AddComponent<SpriteRenderer>();
            wreathRenderer.sprite = wreathSprite;
            wreathRenderer.sortingOrder = 3;

            context.Animations.RegisterSway(wreathGo.transform, 0f, 2.0f, 1.4f);
        }
    }

    public void OnMeetingStart(MeetingHud meetingHud, IThemeContext context)
    {
        if (!meetingHud || context is null)
        {
            return;
        }

        Transform? existing = meetingHud.transform.Find(MeetingFlairName);
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }

        int uiLayer = meetingHud.gameObject.layer;
        var flairRoot = new GameObject(MeetingFlairName)
        {
            layer = uiLayer
        };
        flairRoot.transform.SetParent(meetingHud.transform, false);
        flairRoot.transform.localPosition = new Vector3(0f, 2.42f, -2f);
        _themeManager.TrackSpawnedRoot(flairRoot);

        if (context.Sprites.TryGetSprite(StringLightFrameKeys[0], 0.5f, 0.5f, out Sprite? lightsSprite) && lightsSprite != null)
        {
            var lightsGo = new GameObject("Christmas_MeetingLights") { layer = uiLayer };
            lightsGo.transform.SetParent(flairRoot.transform, false);
            lightsGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            lightsGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            SpriteRenderer renderer = lightsGo.AddComponent<SpriteRenderer>();
            renderer.sprite = lightsSprite;
            renderer.sortingOrder = 39;

            Sprite[] frames = SkeldPropSpawner.ResolveFrames(StringLightFrameKeys, 0.5f, 0.5f, context);
            if (frames.Length > 0)
            {
                context.Animations.RegisterFrameSequence(renderer, frames, 2.5f);
            }
        }

        if (context.Sprites.TryGetSprite(WreathSpriteKey, 0.5f, 0.5f, out Sprite? wreathSprite) && wreathSprite != null)
        {
            var wreathGo = new GameObject("Christmas_MeetingWreath") { layer = uiLayer };
            wreathGo.transform.SetParent(flairRoot.transform, false);
            wreathGo.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

            SpriteRenderer renderer = wreathGo.AddComponent<SpriteRenderer>();
            renderer.sprite = wreathSprite;
            renderer.sortingOrder = 40;
            context.Animations.RegisterSway(wreathGo.transform, 0f, 2.0f, 1.5f);
        }

        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerSnowSparkleBurst(new Vector3(burstPos.x, burstPos.y, 0f), 46);
    }

    public void OnEndGameStart(EndGameManager endGameManager, IThemeContext context)
    {
        if (!endGameManager || context is null)
        {
            return;
        }

        Transform? existing = endGameManager.transform.Find(EndGameFlairName);
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }

        int uiLayer = endGameManager.gameObject.layer;
        var flairRoot = new GameObject(EndGameFlairName)
        {
            layer = uiLayer
        };
        flairRoot.transform.SetParent(endGameManager.transform, false);
        flairRoot.transform.localPosition = new Vector3(0f, 2.38f, -2f);
        _themeManager.TrackSpawnedRoot(flairRoot);

        if (context.Sprites.TryGetSprite(WreathSpriteKey, 0.5f, 0.5f, out Sprite? wreathSprite) && wreathSprite != null)
        {
            var wreathGo = new GameObject("Christmas_VictoryWreath") { layer = uiLayer };
            wreathGo.transform.SetParent(flairRoot.transform, false);
            wreathGo.transform.localScale = new Vector3(0.58f, 0.58f, 1f);

            SpriteRenderer renderer = wreathGo.AddComponent<SpriteRenderer>();
            renderer.sprite = wreathSprite;
            renderer.sortingOrder = 45;
            context.Animations.RegisterSway(wreathGo.transform, 0f, 2.2f, 1.5f);
        }

        context.Weather.SetSnowEnabled(true);
        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerSnowSparkleBurst(new Vector3(burstPos.x, burstPos.y + 0.5f, 0f), 60);
    }

    public void OnTaskCompleted(PlayerControl player, IThemeContext context)
    {
        if (!player || context is null)
        {
            return;
        }

        if (PlayerControl.LocalPlayer != null && player.PlayerId == PlayerControl.LocalPlayer.PlayerId)
        {
            Vector3 pos = player.transform.position;
            context.Weather.TriggerSnowSparkleBurst(new Vector3(pos.x, pos.y + 0.3f, 0f), 28);
        }
    }

    public void OnGameStarted(IntroCutscene introCutscene, IThemeContext context)
    {
        if (!introCutscene || context is null)
        {
            return;
        }

        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerSnowSparkleBurst(new Vector3(burstPos.x, burstPos.y + 0.2f, 0f), 42);
    }

    public void OnConfigReloaded(IThemeContext context)
    {
        context?.Log.LogInfo("ChristmasTheme config reloaded.");
    }

    public void OnUnload(IThemeContext context)
    {
        if (context is null)
        {
            return;
        }

        context.Weather.SetSnowEnabled(false);
        context.Log.LogInfo("ChristmasTheme unloaded.");
    }
}
