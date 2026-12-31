using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.WeatherSystem
{
    /// <summary>
    /// Lightweight persistent ParticleSystem manager for:
    /// 1) Christmas falling snow (capped at 120 particles)
    /// 2) New Year 2027 falling golden confetti/sparkles (capped at 140 particles)
    /// 3) Interactive party popper confetti bursts
    /// 4) Periodic outer-space window fireworks (deep background sorting order behind ship glass)
    /// </summary>
    public sealed class WeatherSystem : IWeatherSystem
    {
        public const int MaxSnowParticles = 120;
        public const int MaxConfettiParticles = 140;
        public const int MaxBurstParticles = 160;
        public const int MaxFireworkParticles = 180;

        public const int SnowSortingOrder = 45;
        public const int ConfettiSortingOrder = 46;
        public const int BurstSortingOrder = 60;
        public const int FireworkSortingOrder = -30;

        private const float SnowEmissionRate = 22f;
        private const float ConfettiEmissionRate = 20f;
        private const float BoxHalfWidth = 12f;
        private const float BoxHalfHeight = 7f;
        private const float FireworkIntervalMin = 2.4f;
        private const float FireworkIntervalMax = 4.5f;

        private const string WeatherObjectName = "AmongUsChristmasTheme_SnowWeather";
        private const string ConfettiObjectName = "AmongUsTheme_NY2027_Confetti";
        private const string BurstObjectName = "AmongUsTheme_NY2027_PartyBurst";
        private const string FireworkObjectName = "AmongUsTheme_NY2027_SpaceFireworks";

        private static readonly Color32[] ConfettiPalette =
        {
            new(255, 215, 64, 235),   // Rich Gold
            new(255, 243, 176, 230),  // Champagne
            new(232, 238, 248, 225),  // Silver
            new(255, 110, 199, 225),  // Neon Pink/Magenta
            new(86, 225, 255, 225),   // Electric Cyan
            new(255, 185, 48, 235),   // Warm Amber Gold
        };

        private static readonly Color32[] FireworkPalette =
        {
            new(255, 215, 70, 245),   // Gold
            new(90, 230, 255, 245),   // Cyan
            new(255, 95, 195, 245),   // Magenta
            new(140, 255, 165, 245),  // Emerald Spark
            new(255, 248, 210, 245),  // Bright White-Gold
        };

        private static readonly Color32[] SnowSparklePalette =
        {
            new(255, 255, 255, 240),  // Pure Snow White
            new(190, 238, 255, 235),  // Glacier Ice Blue
            new(225, 245, 255, 235),  // Frost Mist
            new(255, 236, 175, 230),  // Warm Holiday Gold Sparkle
            new(165, 224, 255, 230),  // Winter Sky Cyan
        };

        private readonly List<Vector3> _fireworkAnchors = new();

        private GameObject? _weatherRoot;
        private ParticleSystem? _particleSystem;
        private Material? _snowMaterial;
        private bool _isSnowEnabled = true;
        private float _emitAccumulator;

        private GameObject? _confettiRoot;
        private ParticleSystem? _confettiSystem;
        private Material? _confettiMaterial;

        private GameObject? _burstRoot;
        private ParticleSystem? _burstSystem;
        private Material? _burstMaterial;

        private GameObject? _fireworkRoot;
        private ParticleSystem? _fireworkSystem;
        private Material? _fireworkMaterial;

        private bool _isNewYearEnabled;
        private float _confettiAccumulator;
        private float _fireworkTimer = 1.6f;

        public bool IsSnowEnabled => _isSnowEnabled;
        public bool IsNewYearEffectsEnabled => _isNewYearEnabled;

        public void EnsureInitialized(Texture2D? snowflakeTexture, ManualLogSource? log = null)
        {
            if (_weatherRoot != null && _particleSystem != null)
            {
                if (_snowMaterial != null && snowflakeTexture != null && _snowMaterial.mainTexture == null)
                {
                    _snowMaterial.mainTexture = snowflakeTexture;
                }

                return;
            }

            CreateParticleEmitter(
                WeatherObjectName,
                MaxSnowParticles,
                SnowSortingOrder,
                6.0f,
                0.12f,
                snowflakeTexture,
                log,
                out _weatherRoot,
                out _particleSystem,
                out _snowMaterial);

            if (_burstRoot == null || _burstSystem == null)
            {
                CreateParticleEmitter(
                    BurstObjectName,
                    MaxBurstParticles,
                    BurstSortingOrder,
                    2.2f,
                    0.15f,
                    snowflakeTexture,
                    log,
                    out _burstRoot,
                    out _burstSystem,
                    out _burstMaterial);
            }

            _emitAccumulator = 0f;
            ApplySnowState();
            UpdateCameraFollow();
        }

        public void EnsureNewYearInitialized(Texture2D? confettiTexture, Texture2D? sparkleTexture, ManualLogSource? log = null)
        {
            if (_confettiRoot == null || _confettiSystem == null)
            {
                CreateParticleEmitter(
                    ConfettiObjectName,
                    MaxConfettiParticles,
                    ConfettiSortingOrder,
                    6.5f,
                    0.14f,
                    confettiTexture,
                    log,
                    out _confettiRoot,
                    out _confettiSystem,
                    out _confettiMaterial);
            }
            else if (_confettiMaterial != null && confettiTexture != null && _confettiMaterial.mainTexture == null)
            {
                _confettiMaterial.mainTexture = confettiTexture;
            }

            if (_burstRoot == null || _burstSystem == null)
            {
                CreateParticleEmitter(
                    BurstObjectName,
                    MaxBurstParticles,
                    BurstSortingOrder,
                    2.2f,
                    0.15f,
                    confettiTexture ?? sparkleTexture,
                    log,
                    out _burstRoot,
                    out _burstSystem,
                    out _burstMaterial);
            }

            if (_fireworkRoot == null || _fireworkSystem == null)
            {
                CreateParticleEmitter(
                    FireworkObjectName,
                    MaxFireworkParticles,
                    FireworkSortingOrder,
                    1.8f,
                    0.16f,
                    sparkleTexture ?? confettiTexture,
                    log,
                    out _fireworkRoot,
                    out _fireworkSystem,
                    out _fireworkMaterial);
            }

            _confettiAccumulator = 0f;
            ApplyNewYearState();
            UpdateCameraFollow();
        }

        public void SetSnowEnabled(bool enabled)
        {
            _isSnowEnabled = enabled;
            if (enabled && _isNewYearEnabled)
            {
                _isNewYearEnabled = false;
                ApplyNewYearState();
            }

            ApplySnowState();
        }

        public void SetNewYearEffectsEnabled(bool enabled)
        {
            _isNewYearEnabled = enabled;
            if (enabled && _isSnowEnabled)
            {
                _isSnowEnabled = false;
                ApplySnowState();
            }

            ApplyNewYearState();
        }

        public void RegisterFireworkAnchor(Vector3 worldPosition)
        {
            _fireworkAnchors.Add(new Vector3(worldPosition.x, worldPosition.y, 0.5f));
        }

        public void ClearFireworkAnchors()
        {
            _fireworkAnchors.Clear();
            if (_fireworkSystem != null)
            {
                _fireworkSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void TriggerConfettiBurst(Vector3 worldPosition, int count = 42)
        {
            if (!_isNewYearEnabled || _burstSystem == null)
            {
                return;
            }

            if (_burstRoot != null && !_burstRoot.activeSelf)
            {
                _burstRoot.SetActive(true);
            }

            if (!_burstSystem.isPlaying)
            {
                _burstSystem.Play();
            }

            int remaining = MaxBurstParticles - _burstSystem.particleCount;
            if (remaining <= 0)
            {
                return;
            }

            int toEmit = count > remaining ? remaining : count;
            for (int i = 0; i < toEmit; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(1.2f, 4.4f);
                var pos = new Vector3(
                    worldPosition.x + UnityEngine.Random.Range(-0.25f, 0.25f),
                    worldPosition.y + UnityEngine.Random.Range(-0.15f, 0.25f),
                    -0.08f);
                var vel = new Vector3(
                    Mathf.Cos(angle) * speed,
                    Mathf.Sin(angle) * speed + 0.7f,
                    0f);
                float size = UnityEngine.Random.Range(0.11f, 0.22f);
                float lifetime = UnityEngine.Random.Range(1.2f, 2.4f);
                Color32 color = ConfettiPalette[i % ConfettiPalette.Length];

                _burstSystem.Emit(pos, vel, size, lifetime, color);
            }
        }

        public void TriggerSnowSparkleBurst(Vector3 worldPosition, int count = 36)
        {
            if (_burstSystem == null)
            {
                return;
            }

            if (_burstRoot != null && !_burstRoot.activeSelf)
            {
                _burstRoot.SetActive(true);
            }

            if (!_burstSystem.isPlaying)
            {
                _burstSystem.Play();
            }

            int remaining = MaxBurstParticles - _burstSystem.particleCount;
            if (remaining <= 0)
            {
                return;
            }

            int toEmit = count > remaining ? remaining : count;
            for (int i = 0; i < toEmit; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(0.9f, 3.4f);
                var pos = new Vector3(
                    worldPosition.x + UnityEngine.Random.Range(-0.25f, 0.25f),
                    worldPosition.y + UnityEngine.Random.Range(-0.15f, 0.25f),
                    -0.08f);
                var vel = new Vector3(
                    Mathf.Cos(angle) * speed,
                    Mathf.Sin(angle) * speed + 0.35f,
                    0f);
                float size = UnityEngine.Random.Range(0.10f, 0.19f);
                float lifetime = UnityEngine.Random.Range(1.0f, 2.0f);
                Color32 color = SnowSparklePalette[i % SnowSparklePalette.Length];

                _burstSystem.Emit(pos, vel, size, lifetime, color);
            }
        }

        public void TriggerGrandFinaleFireworks(Vector3 fallbackCenter)
        {
            if (_fireworkSystem == null)
            {
                return;
            }

            if (_fireworkRoot != null && !_fireworkRoot.activeSelf)
            {
                _fireworkRoot.SetActive(true);
            }

            if (!_fireworkSystem.isPlaying)
            {
                _fireworkSystem.Play();
            }

            if (_fireworkAnchors.Count > 0)
            {
                for (int a = 0; a < _fireworkAnchors.Count; a++)
                {
                    EmitFireworkBurstAt(_fireworkAnchors[a], 22);
                }
            }
            else
            {
                EmitFireworkBurstAt(new Vector3(fallbackCenter.x - 3.0f, fallbackCenter.y + 1.8f, 0.5f), 24);
                EmitFireworkBurstAt(new Vector3(fallbackCenter.x, fallbackCenter.y + 2.4f, 0.5f), 26);
                EmitFireworkBurstAt(new Vector3(fallbackCenter.x + 3.0f, fallbackCenter.y + 1.8f, 0.5f), 24);
            }
        }

        private void EmitFireworkBurstAt(Vector3 anchor, int desiredRays)
        {
            if (_fireworkSystem == null)
            {
                return;
            }

            int remaining = MaxFireworkParticles - _fireworkSystem.particleCount;
            if (remaining < 10)
            {
                return;
            }

            var center = new Vector3(
                anchor.x + UnityEngine.Random.Range(-0.9f, 0.9f),
                anchor.y + UnityEngine.Random.Range(-0.5f, 0.7f),
                0.5f);

            Color32 primary = FireworkPalette[UnityEngine.Random.Range(0, FireworkPalette.Length)];
            Color32 secondary = FireworkPalette[UnityEngine.Random.Range(0, FireworkPalette.Length)];
            int rays = remaining < desiredRays ? remaining : desiredRays;

            for (int i = 0; i < rays; i++)
            {
                float angle = (i / (float)rays) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.08f, 0.08f);
                float speed = UnityEngine.Random.Range(1.0f, 2.5f);
                var vel = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);
                float size = UnityEngine.Random.Range(0.12f, 0.22f);
                float lifetime = UnityEngine.Random.Range(1.1f, 1.95f);
                Color32 col = (i % 3 == 0) ? secondary : primary;

                _fireworkSystem.Emit(center, vel, size, lifetime, col);
            }
        }

        public void UpdateCameraFollow()
        {
            Camera? cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 camPos = cam.transform.position;
            float dt = Time.deltaTime;
            if (!float.IsFinite(dt) || dt <= 0f)
            {
                return;
            }

            // Clamp dt spike after scene loads so a single hitch never dumps a burst.
            if (dt > 0.1f)
            {
                dt = 0.1f;
            }

            if (_isSnowEnabled && _weatherRoot != null && _particleSystem != null)
            {
                UpdateSnowParticles(camPos, dt);
            }

            if (_isNewYearEnabled)
            {
                UpdateConfettiParticles(camPos, dt);
                UpdateSpaceFireworks(dt);
            }
        }

        private void UpdateSnowParticles(Vector3 camPos, float dt)
        {
            _weatherRoot!.transform.position = new Vector3(camPos.x, camPos.y, 0f);

            _emitAccumulator += dt * SnowEmissionRate;
            int toEmit = (int)_emitAccumulator;
            if (toEmit <= 0)
            {
                return;
            }

            _emitAccumulator -= toEmit;

            int remainingBudget = MaxSnowParticles - _particleSystem!.particleCount;
            if (remainingBudget <= 0)
            {
                return;
            }

            if (toEmit > remainingBudget)
            {
                toEmit = remainingBudget;
            }

            var snowColor = new Color32(255, 255, 255, 217);
            for (int i = 0; i < toEmit; i++)
            {
                var spawnPos = new Vector3(
                    camPos.x + UnityEngine.Random.Range(-BoxHalfWidth, BoxHalfWidth),
                    camPos.y + UnityEngine.Random.Range(-BoxHalfHeight, BoxHalfHeight),
                    0f);
                var velocity = new Vector3(
                    UnityEngine.Random.Range(-0.25f, 0.25f),
                    UnityEngine.Random.Range(-1.4f, -0.7f),
                    0f);
                float size = UnityEngine.Random.Range(0.08f, 0.16f);
                float lifetime = UnityEngine.Random.Range(4.5f, 7.5f);

                _particleSystem.Emit(spawnPos, velocity, size, lifetime, snowColor);
            }
        }

        private void UpdateConfettiParticles(Vector3 camPos, float dt)
        {
            if (_confettiRoot == null || _confettiSystem == null)
            {
                return;
            }

            _confettiRoot.transform.position = new Vector3(camPos.x, camPos.y, 0f);

            _confettiAccumulator += dt * ConfettiEmissionRate;
            int toEmit = (int)_confettiAccumulator;
            if (toEmit <= 0)
            {
                return;
            }

            _confettiAccumulator -= toEmit;

            int remainingBudget = MaxConfettiParticles - _confettiSystem.particleCount;
            if (remainingBudget <= 0)
            {
                return;
            }

            if (toEmit > remainingBudget)
            {
                toEmit = remainingBudget;
            }

            for (int i = 0; i < toEmit; i++)
            {
                var spawnPos = new Vector3(
                    camPos.x + UnityEngine.Random.Range(-BoxHalfWidth, BoxHalfWidth),
                    camPos.y + UnityEngine.Random.Range(-BoxHalfHeight * 0.4f, BoxHalfHeight + 1.5f),
                    0f);
                var velocity = new Vector3(
                    UnityEngine.Random.Range(-0.42f, 0.42f),
                    UnityEngine.Random.Range(-1.15f, -0.52f),
                    0f);
                float size = UnityEngine.Random.Range(0.09f, 0.18f);
                float lifetime = UnityEngine.Random.Range(4.8f, 7.8f);
                Color32 color = ConfettiPalette[UnityEngine.Random.Range(0, ConfettiPalette.Length)];

                _confettiSystem.Emit(spawnPos, velocity, size, lifetime, color);
            }
        }

        private void UpdateSpaceFireworks(float dt)
        {
            if (_fireworkSystem == null || _fireworkAnchors.Count == 0)
            {
                return;
            }

            _fireworkTimer -= dt;
            if (_fireworkTimer > 0f)
            {
                return;
            }

            _fireworkTimer = UnityEngine.Random.Range(FireworkIntervalMin, FireworkIntervalMax);

            int remaining = MaxFireworkParticles - _fireworkSystem.particleCount;
            if (remaining < 16)
            {
                return;
            }

            Vector3 anchor = _fireworkAnchors[UnityEngine.Random.Range(0, _fireworkAnchors.Count)];
            var center = new Vector3(
                anchor.x + UnityEngine.Random.Range(-1.2f, 1.2f),
                anchor.y + UnityEngine.Random.Range(-0.6f, 0.9f),
                0.5f);

            Color32 primary = FireworkPalette[UnityEngine.Random.Range(0, FireworkPalette.Length)];
            Color32 secondary = FireworkPalette[UnityEngine.Random.Range(0, FireworkPalette.Length)];
            int rays = remaining < 24 ? remaining : 24;

            for (int i = 0; i < rays; i++)
            {
                float angle = (i / (float)rays) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.08f, 0.08f);
                float speed = UnityEngine.Random.Range(0.9f, 2.2f);
                var vel = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);
                float size = UnityEngine.Random.Range(0.11f, 0.21f);
                float lifetime = UnityEngine.Random.Range(1.0f, 1.85f);
                Color32 col = (i % 3 == 0) ? secondary : primary;

                _fireworkSystem.Emit(center, vel, size, lifetime, col);
            }
        }

        private static void CreateParticleEmitter(
            string objectName,
            int maxParticles,
            int sortingOrder,
            float startLifetime,
            float startSize,
            Texture2D? texture,
            ManualLogSource? log,
            out GameObject root,
            out ParticleSystem ps,
            out Material? material)
        {
            var go = new GameObject(objectName)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            UnityEngine.Object.DontDestroyOnLoad(go);

            ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer? psr = go.GetComponent<ParticleSystemRenderer>();

            ParticleSystem.MainModule main = ps.main;
            main.maxParticles = maxParticles;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.9f));

            ps.startSpeed = 0f;
            ps.startLifetime = startLifetime;
            ps.startSize = startSize;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

            material = null;
            if (psr != null)
            {
                Shader? shader = Shader.Find("Sprites/Default")
                    ?? Shader.Find("UI/Default")
                    ?? Shader.Find("Unlit/Transparent");

                if (shader != null)
                {
                    material = new Material(shader)
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    if (texture != null)
                    {
                        material.mainTexture = texture;
                    }

                    psr.sharedMaterial = material;
                }
                else
                {
                    log?.LogWarning($"WeatherSystem: no transparent sprite shader found for '{objectName}'.");
                }

                psr.sortingOrder = sortingOrder;
            }

            root = go;
        }

        private void ApplySnowState()
        {
            if (_weatherRoot == null || _particleSystem == null)
            {
                return;
            }

            _weatherRoot.SetActive(_isSnowEnabled);
            if (_isSnowEnabled)
            {
                if (!_particleSystem.isPlaying)
                {
                    _particleSystem.Play();
                }
            }
            else
            {
                _emitAccumulator = 0f;
                _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void ApplyNewYearState()
        {
            SetEmitterActive(_confettiRoot, _confettiSystem, _isNewYearEnabled);
            SetEmitterActive(_burstRoot, _burstSystem, _isNewYearEnabled);
            SetEmitterActive(_fireworkRoot, _fireworkSystem, _isNewYearEnabled);

            if (!_isNewYearEnabled)
            {
                _confettiAccumulator = 0f;
            }
        }

        private static void SetEmitterActive(GameObject? root, ParticleSystem? ps, bool active)
        {
            if (root == null || ps == null)
            {
                return;
            }

            root.SetActive(active);
            if (active)
            {
                if (!ps.isPlaying)
                {
                    ps.Play();
                }
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
