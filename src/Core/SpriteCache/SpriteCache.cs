using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.SpriteCache
{
    /// <summary>
    /// Startup-preloaded cache of PNG textures and lazily created pivot-keyed sprites.
    /// Performs disk I/O strictly inside <see cref="PreloadDirectory"/> during plugin startup.
    /// </summary>
    public sealed class SpriteCache : ISpriteCache
    {
        public const int MaxSpriteDimension = 512;
        public const float DefaultPixelsPerUnit = 100f;

        private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<SpriteCacheKey, Sprite> _sprites = new();

        public IReadOnlyCollection<string> LoadedKeys => _textures.Keys;

        /// <summary>
        /// Loads all PNG files from <paramref name="assetsDirectory"/> once at plugin startup.
        /// Enforces RGBA32, Bilinear filtering, Clamp wrap mode, and <= 512x512 dimensions.
        /// </summary>
        public void PreloadDirectory(string assetsDirectory, ManualLogSource log)
        {
            if (log is null)
            {
                throw new ArgumentNullException(nameof(log));
            }

            if (string.IsNullOrWhiteSpace(assetsDirectory))
            {
                log.LogWarning("SpriteCache.PreloadDirectory called with an empty directory path.");
                return;
            }

            if (!System.IO.Directory.Exists(assetsDirectory))
            {
                log.LogWarning($"SpriteCache assets directory does not exist: {assetsDirectory}");
                return;
            }

            string[] pngFiles = System.IO.Directory.GetFiles(assetsDirectory, "*.png", System.IO.SearchOption.TopDirectoryOnly);
            Array.Sort(pngFiles, StringComparer.OrdinalIgnoreCase);

            int loadedCount = 0;
            for (int i = 0; i < pngFiles.Length; i++)
            {
                string filePath = pngFiles[i];
                string key = System.IO.Path.GetFileName(filePath);
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                if (_textures.TryGetValue(key, out Texture2D? existing) && existing)
                {
                    continue;
                }

                byte[] bytes = System.IO.File.ReadAllBytes(filePath);
                if (bytes.Length == 0)
                {
                    log.LogWarning($"SpriteCache skipped empty PNG file '{key}'.");
                    continue;
                }

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontUnloadUnusedAsset,
                    name = key
                };

                if (!ImageConversion.LoadImage(texture, bytes, true))
                {
                    UnityEngine.Object.Destroy(texture);
                    log.LogWarning($"SpriteCache failed to decode PNG '{key}'.");
                    continue;
                }

                if (texture.width <= 0 || texture.height <= 0 ||
                    texture.width > MaxSpriteDimension || texture.height > MaxSpriteDimension)
                {
                    log.LogWarning(
                        $"SpriteCache skipped '{key}' ({texture.width}x{texture.height}): exceeds {MaxSpriteDimension}x{MaxSpriteDimension} limit.");
                    UnityEngine.Object.Destroy(texture);
                    continue;
                }

                _textures[key] = texture;
                loadedCount++;
            }

            log.LogInfo($"SpriteCache preloaded {loadedCount} texture(s) from '{assetsDirectory}' (total cached: {_textures.Count}).");
        }

        public bool TryGetTexture(string key, out Texture2D? texture)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                texture = null;
                return false;
            }

            if (_textures.TryGetValue(key, out Texture2D? cached) && cached)
            {
                texture = cached;
                return true;
            }

            texture = null;
            return false;
        }

        public bool TryGetSprite(string key, float pivotX, float pivotY, out Sprite? sprite)
        {
            if (!TryGetTexture(key, out Texture2D? texture) || texture == null)
            {
                sprite = null;
                return false;
            }

            float clampedPivotX = float.IsFinite(pivotX) ? Mathf.Clamp01(pivotX) : 0.5f;
            float clampedPivotY = float.IsFinite(pivotY) ? Mathf.Clamp01(pivotY) : 0.5f;

            // Normalize -0.0f to +0.0f for stable hashing.
            if (clampedPivotX == 0f) clampedPivotX = 0f;
            if (clampedPivotY == 0f) clampedPivotY = 0f;

            var cacheKey = new SpriteCacheKey(key, clampedPivotX, clampedPivotY);
            if (_sprites.TryGetValue(cacheKey, out Sprite? cachedSprite) && cachedSprite)
            {
                sprite = cachedSprite;
                return true;
            }

            Sprite created = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(clampedPivotX, clampedPivotY),
                DefaultPixelsPerUnit,
                0u,
                SpriteMeshType.FullRect);
            created.hideFlags = HideFlags.DontUnloadUnusedAsset;
            created.name = $"{key}@{clampedPivotX:F2},{clampedPivotY:F2}";

            _sprites[cacheKey] = created;
            sprite = created;
            return true;
        }

        private readonly struct SpriteCacheKey : IEquatable<SpriteCacheKey>
        {
            public readonly string Key;
            public readonly float PivotX;
            public readonly float PivotY;

            public SpriteCacheKey(string key, float pivotX, float pivotY)
            {
                Key = key;
                PivotX = pivotX;
                PivotY = pivotY;
            }

            public bool Equals(SpriteCacheKey other)
            {
                return string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase)
                    && PivotX.Equals(other.PivotX)
                    && PivotY.Equals(other.PivotY);
            }

            public override bool Equals(object? obj)
            {
                return obj is SpriteCacheKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(
                    StringComparer.OrdinalIgnoreCase.GetHashCode(Key),
                    PivotX,
                    PivotY);
            }
        }
    }
}
