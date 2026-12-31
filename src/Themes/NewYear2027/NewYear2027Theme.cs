using System;
using AmongUsChristmasTheme.Core.ThemeEngine;
using UnityEngine;

namespace AmongUsChristmasTheme.Themes.NewYear2027;

/// <summary>
/// "Happy New Year 2027" theme for Dropship Lobby ("VIP Countdown Lounge") and The Skeld.
/// Features subtle Midnight Celebration edge color grading, falling golden confetti/sparkles,
/// outer-space window fireworks, runtime scene-anchored props, party popper bursts, and
/// celebratory HUD/Meeting/Victory golden 2027 flair.
/// </summary>
public sealed class NewYear2027Theme : ITheme
{
    private const string HudRootName = "NewYear2027Theme_HudAccent";
    private const string MeetingFlairName = "NewYear2027Theme_MeetingFlair";
    private const string EndGameFlairName = "NewYear2027Theme_EndGameFlair";

    private const string ConfettiTextureKey = "ny2027_confetti.png";
    private const string SparkleTextureKey = "ny2027_sparkle.png";
    private const string MarqueeSpriteKey = "ny2027_marquee_2027.png";
    private const string BannerSpriteKey = "ny2027_banner.png";
    private const string MidnightGradeSpriteKey = "ny2027_midnight_grade.png";

    private static readonly string[] StringLightFrameKeys =
    {
        "ny2027_string_lights_0.png",
        "ny2027_string_lights_1.png",
        "ny2027_string_lights_2.png"
    };

    private readonly ThemeManager _themeManager;

    public NewYear2027Theme(ThemeManager themeManager)
    {
        _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));
    }

    public string Id => "newyear2027";
    public string DisplayName => "Happy New Year 2027";
    public string AssetDirectory => "newyear2027/assets";

    public void OnInitialize(IThemeContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.Sprites.TryGetTexture(ConfettiTextureKey, out Texture2D? confettiTex);
        context.Sprites.TryGetTexture(SparkleTextureKey, out Texture2D? sparkleTex);
        context.Weather.EnsureNewYearInitialized(confettiTex, sparkleTex, context.Log);
        context.Log.LogInfo($"NewYear2027Theme initialized ({context.Sprites.LoadedKeys.Count} total cached textures).");
    }

    public void OnShipAwake(ShipStatus shipStatus, IThemeContext context)
    {
        if (!shipStatus || context is null)
        {
            return;
        }

        // Scope strictly to The Skeld first (leave Polus, Mira, Airship, Fungle untouched).
        if (shipStatus.TryCast<SkeldShipStatus>() != null)
        {
            NewYear2027PropSpawner.SpawnSkeldProps(shipStatus, _themeManager.CurrentConfig, context, _themeManager);
            context.Weather.SetNewYearEffectsEnabled(true);
        }
        else
        {
            _themeManager.SpawnedPropCount = 0;
            context.Weather.SetNewYearEffectsEnabled(false);
            context.Weather.ClearFireworkAnchors();
        }
    }

    public void OnLobbyStart(LobbyBehaviour lobby, IThemeContext context)
    {
        if (!lobby || context is null)
        {
            return;
        }

        NewYear2027PropSpawner.SpawnLobbyProps(lobby, context, _themeManager);
        context.Weather.SetNewYearEffectsEnabled(true);

        // Party popper confetti burst on Lobby spawn!
        SceneAnchorResolver.LobbyAnchors anchors = SceneAnchorResolver.ResolveLobbyAnchors(lobby);
        context.Weather.TriggerConfettiBurst(new Vector3(anchors.Center.x, anchors.Center.y + 0.4f, 0f), 48);
    }

    public void OnHudStart(HudManager hudManager, IThemeContext context)
    {
        if (!hudManager || context is null)
        {
            return;
        }

        Transform? existing = hudManager.transform.Find(HudRootName);
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }

        int hudLayer = hudManager.gameObject.layer;

        var hudRoot = new GameObject(HudRootName)
        {
            layer = hudLayer
        };
        hudRoot.transform.SetParent(hudManager.transform, false);
        hudRoot.transform.localPosition = new Vector3(0f, 0f, -1f);
        _themeManager.TrackSpawnedRoot(hudRoot);

        // 1. Subtle "Midnight Celebration" edge vignette (transparent center, ultra-low alpha so gameplay stays bright).
        if (context.Sprites.TryGetSprite(MidnightGradeSpriteKey, 0.5f, 0.5f, out Sprite? gradeSprite) && gradeSprite != null)
        {
            var gradeGo = new GameObject("NY2027_MidnightAtmosphere")
            {
                layer = hudLayer
            };
            gradeGo.transform.SetParent(hudRoot.transform, false);
            gradeGo.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            gradeGo.transform.localScale = new Vector3(24f, 14f, 1f);

            SpriteRenderer gradeRenderer = gradeGo.AddComponent<SpriteRenderer>();
            gradeRenderer.sprite = gradeSprite;
            gradeRenderer.color = new Color(1f, 0.96f, 0.88f, 0.16f);
            gradeRenderer.sortingOrder = -5;
        }

        // 2. Non-intrusive top-center golden "2027" marquee + fairy lights HUD flair.
        var topAccent = new GameObject("NY2027_HudTopAccent")
        {
            layer = hudLayer
        };
        topAccent.transform.SetParent(hudRoot.transform, false);
        topAccent.transform.localPosition = new Vector3(0f, 2.75f, 0f);

        if (context.Sprites.TryGetSprite(StringLightFrameKeys[0], 0.5f, 0.5f, out Sprite? lightsSprite) && lightsSprite != null)
        {
            var lightsGo = new GameObject("NY2027_HudLights")
            {
                layer = hudLayer
            };
            lightsGo.transform.SetParent(topAccent.transform, false);
            lightsGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            lightsGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            SpriteRenderer lightsRenderer = lightsGo.AddComponent<SpriteRenderer>();
            lightsRenderer.sprite = lightsSprite;
            lightsRenderer.sortingOrder = 2;

            Sprite[] frames = NewYear2027PropSpawner.ResolveFrames(StringLightFrameKeys, 0.5f, 0.5f, context);
            if (frames.Length > 0)
            {
                context.Animations.RegisterFrameSequence(lightsRenderer, frames, 2.4f);
            }

            context.Animations.RegisterLuminous(lightsRenderer);
        }

        if (context.Sprites.TryGetSprite(MarqueeSpriteKey, 0.5f, 0.5f, out Sprite? marqueeSprite) && marqueeSprite != null)
        {
            var badgeGo = new GameObject("NY2027_HudBadge")
            {
                layer = hudLayer
            };
            badgeGo.transform.SetParent(topAccent.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, -0.06f, -0.01f);
            badgeGo.transform.localScale = new Vector3(0.36f, 0.36f, 1f);

            SpriteRenderer badgeRenderer = badgeGo.AddComponent<SpriteRenderer>();
            badgeRenderer.sprite = marqueeSprite;
            badgeRenderer.sortingOrder = 3;

            context.Animations.RegisterTwinkle(badgeRenderer, 0.10f, 2.0f);
            context.Animations.RegisterLuminous(badgeRenderer);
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

        if (context.Sprites.TryGetSprite(BannerSpriteKey, 0.5f, 0.5f, out Sprite? bannerSprite) && bannerSprite != null)
        {
            var bannerGo = new GameObject("NY2027_MeetingBanner")
            {
                layer = uiLayer
            };
            bannerGo.transform.SetParent(flairRoot.transform, false);
            bannerGo.transform.localScale = new Vector3(0.58f, 0.58f, 1f);

            SpriteRenderer renderer = bannerGo.AddComponent<SpriteRenderer>();
            renderer.sprite = bannerSprite;
            renderer.sortingOrder = 40;
            context.Animations.RegisterTwinkle(renderer, 0.08f, 2.0f);
        }

        // Trigger celebratory party popper burst on Emergency Meeting!
        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerConfettiBurst(new Vector3(burstPos.x, burstPos.y, 0f), 55);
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

        if (context.Sprites.TryGetSprite(BannerSpriteKey, 0.5f, 0.5f, out Sprite? bannerSprite) && bannerSprite != null)
        {
            var bannerGo = new GameObject("NY2027_VictoryBanner")
            {
                layer = uiLayer
            };
            bannerGo.transform.SetParent(flairRoot.transform, false);
            bannerGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            SpriteRenderer renderer = bannerGo.AddComponent<SpriteRenderer>();
            renderer.sprite = bannerSprite;
            renderer.sortingOrder = 45;
            context.Animations.RegisterTwinkle(renderer, 0.10f, 2.2f);
        }

        context.Weather.SetNewYearEffectsEnabled(true);
        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerConfettiBurst(new Vector3(burstPos.x, burstPos.y + 0.5f, 0f), 70);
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
            context.Weather.TriggerConfettiBurst(new Vector3(pos.x, pos.y + 0.3f, 0f), 32);
        }
    }

    public void OnGameStarted(IntroCutscene introCutscene, IThemeContext context)
    {
        if (!introCutscene || context is null)
        {
            return;
        }

        Vector3 burstPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        context.Weather.TriggerConfettiBurst(new Vector3(burstPos.x, burstPos.y + 0.2f, 0f), 50);
    }

    public void OnConfigReloaded(IThemeContext context)
    {
        context?.Log.LogInfo("NewYear2027Theme config reloaded.");
    }

    public void OnUnload(IThemeContext context)
    {
        if (context is null)
        {
            return;
        }

        context.Weather.SetNewYearEffectsEnabled(false);
        context.Weather.ClearFireworkAnchors();
        context.Log.LogInfo("NewYear2027Theme unloaded.");
    }
}
