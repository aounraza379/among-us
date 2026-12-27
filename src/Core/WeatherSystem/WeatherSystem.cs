using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.WeatherSystem
{
    /// <summary>
    /// Single persistent lightweight ParticleSystem for falling snow with capped maxParticles.
    /// </summary>
    public sealed class WeatherSystem : IWeatherSystem
    {
        public const int MaxSnowParticles = 120;
        public const int SnowSortingOrder = 45;
        private const float EmissionRatePerSecond = 22f;
        private const float BoxHalfWidth = 12f;
        private const float BoxHalfHeight = 7f;
        private const string WeatherObjectName = "AmongUsChristmasTheme_SnowWeather";

        private GameObject? _weatherRoot;
        private ParticleSystem? _particleSystem;
        private Material? _snowMaterial;
        private bool _isSnowEnabled = true;
        private float _emitAccumulator;

        public bool IsSnowEnabled => _isSnowEnabled;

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

            var go = new GameObject(WeatherObjectName)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            UnityEngine.Object.DontDestroyOnLoad(go);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer? psr = go.GetComponent<ParticleSystemRenderer>();

            ParticleSystem.MainModule main = ps.main;
            main.maxParticles = MaxSnowParticles;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.85f));

            ps.startSpeed = 0f;
            ps.startLifetime = 6.0f;
            ps.startSize = 0.12f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

            if (psr != null)
            {
                Shader? shader = Shader.Find("Sprites/Default")
                    ?? Shader.Find("UI/Default")
                    ?? Shader.Find("Unlit/Transparent");

                if (shader != null)
                {
                    var material = new Material(shader)
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    if (snowflakeTexture != null)
                    {
                        material.mainTexture = snowflakeTexture;
                    }

                    psr.sharedMaterial = material;
                    _snowMaterial = material;
                }
                else
                {
                    log?.LogWarning("WeatherSystem: Sprites/Default, UI/Default, and Unlit/Transparent shaders were not found; retaining default ParticleSystem material.");
                }

                psr.sortingOrder = SnowSortingOrder;
            }

            _weatherRoot = go;
            _particleSystem = ps;
            _emitAccumulator = 0f;

            ApplyEnabledState();
            UpdateCameraFollow();
        }

        public void SetSnowEnabled(bool enabled)
        {
            _isSnowEnabled = enabled;
            ApplyEnabledState();
        }

        public void UpdateCameraFollow()
        {
            if (_weatherRoot == null || _particleSystem == null || !_isSnowEnabled)
            {
                return;
            }

            Camera? cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 camPos = cam.transform.position;
            _weatherRoot.transform.position = new Vector3(camPos.x, camPos.y, 0f);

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

            _emitAccumulator += dt * EmissionRatePerSecond;
            int toEmit = (int)_emitAccumulator;
            if (toEmit <= 0)
            {
                return;
            }

            _emitAccumulator -= toEmit;

            int remainingBudget = MaxSnowParticles - _particleSystem.particleCount;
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

        private void ApplyEnabledState()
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
    }
}
