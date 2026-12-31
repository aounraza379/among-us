using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.SpriteCache
{
    /// <summary>
    /// Read-only runtime sprite/texture cache populated once at plugin startup.
    /// </summary>
    public interface ISpriteCache
    {
        bool TryGetSprite(string key, float pivotX, float pivotY, out Sprite? sprite);
        bool TryGetTexture(string key, out Texture2D? texture);
        IReadOnlyCollection<string> LoadedKeys { get; }
    }
}

namespace AmongUsChristmasTheme.Core.AnimationController
{
    /// <summary>
    /// Time.deltaTime-driven prop animation service provided to themes.
    /// </summary>
    public interface IAnimationController
    {
        int ActiveCount { get; }
        void RegisterFrameSequence(SpriteRenderer renderer, Sprite[] frames, float fps);
        void RegisterSway(Transform target, float baseRotationZ, float amplitude, float speed);
        void RegisterTwinkle(SpriteRenderer renderer, float amplitude, float speed);
        void RegisterLuminous(SpriteRenderer renderer);
        void SetSabotageLightsActive(bool active);
        void Clear();
    }
}

namespace AmongUsChristmasTheme.Core.WeatherSystem
{
    /// <summary>
    /// Lightweight capped particle weather and celebratory VFX system provided to themes.
    /// </summary>
    public interface IWeatherSystem
    {
        bool IsSnowEnabled { get; }
        bool IsNewYearEffectsEnabled { get; }
        void EnsureInitialized(Texture2D? snowflakeTexture, ManualLogSource? log = null);
        void SetSnowEnabled(bool enabled);
        void EnsureNewYearInitialized(Texture2D? confettiTexture, Texture2D? sparkleTexture, ManualLogSource? log = null);
        void SetNewYearEffectsEnabled(bool enabled);
        void TriggerConfettiBurst(Vector3 worldPosition, int count = 42);
        void TriggerSnowSparkleBurst(Vector3 worldPosition, int count = 36);
        void TriggerGrandFinaleFireworks(Vector3 fallbackCenter);
        void RegisterFireworkAnchor(Vector3 worldPosition);
        void ClearFireworkAnchors();
        void UpdateCameraFollow();
    }
}

namespace AmongUsChristmasTheme.Core.ThemeEngine
{
    using AmongUsChristmasTheme.Core.AnimationController;
    using AmongUsChristmasTheme.Core.SpriteCache;
    using AmongUsChristmasTheme.Core.WeatherSystem;

    /// <summary>
    /// Core engine services exposed to <see cref="ITheme"/> implementations.
    /// </summary>
    public interface IThemeContext
    {
        ISpriteCache Sprites { get; }
        IAnimationController Animations { get; }
        IWeatherSystem Weather { get; }
        ManualLogSource Log { get; }
        string PluginDirectory { get; }
        string ThemesRootDirectory { get; }
    }
}
