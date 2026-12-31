using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.AnimationController
{
    /// <summary>
    /// Time.deltaTime-driven prop animation component supporting frame sequences, sway, twinkle,
    /// and sabotage-reactive luminous glow boost.
    /// Automatically prunes destroyed Unity targets with zero per-frame managed allocations.
    /// </summary>
    [RegisterInIl2Cpp]
    public sealed class AnimationController : MonoBehaviour, IAnimationController
    {
        private readonly List<FrameAnimationEntry> _frameAnimations = new();
        private readonly List<SwayAnimationEntry> _swayAnimations = new();
        private readonly List<TwinkleAnimationEntry> _twinkleAnimations = new();
        private readonly List<LuminousEntry> _luminousRenderers = new();
        private Action? _cameraFollowCallback;
        private bool _sabotageLightsActive;
        private bool _luminousNeedsRestore;
        private float _luminousElapsed;

        public AnimationController(IntPtr ptr) : base(ptr)
        {
        }

        public int ActiveCount
        {
            [HideFromIl2Cpp]
            get => _frameAnimations.Count + _swayAnimations.Count + _twinkleAnimations.Count;
        }

        [HideFromIl2Cpp]
        public void SetCameraFollowCallback(Action? callback)
        {
            _cameraFollowCallback = callback;
        }

        [HideFromIl2Cpp]
        public void RegisterFrameSequence(SpriteRenderer renderer, Sprite[] frames, float fps)
        {
            if (!renderer || frames is null || frames.Length == 0 || !float.IsFinite(fps) || fps <= 0f)
            {
                return;
            }

            _frameAnimations.Add(new FrameAnimationEntry
            {
                Renderer = renderer,
                Frames = frames,
                Fps = fps,
                Elapsed = 0f,
                LastFrameIndex = -1
            });
        }

        [HideFromIl2Cpp]
        public void RegisterSway(Transform target, float baseRotationZ, float amplitude, float speed)
        {
            if (!target || !float.IsFinite(baseRotationZ) || !float.IsFinite(amplitude) || !float.IsFinite(speed))
            {
                return;
            }

            _swayAnimations.Add(new SwayAnimationEntry
            {
                Target = target,
                BaseRotationZ = baseRotationZ,
                Amplitude = amplitude,
                Speed = speed,
                Elapsed = 0f
            });
        }

        [HideFromIl2Cpp]
        public void RegisterTwinkle(SpriteRenderer renderer, float amplitude, float speed)
        {
            if (!renderer || !float.IsFinite(amplitude) || !float.IsFinite(speed))
            {
                return;
            }

            float clampedAmplitude = Mathf.Clamp01(amplitude);
            _twinkleAnimations.Add(new TwinkleAnimationEntry
            {
                Renderer = renderer,
                Amplitude = clampedAmplitude,
                Speed = speed,
                Elapsed = 0f
            });
        }

        [HideFromIl2Cpp]
        public void RegisterLuminous(SpriteRenderer renderer)
        {
            if (!renderer)
            {
                return;
            }

            _luminousRenderers.Add(new LuminousEntry
            {
                Renderer = renderer,
                BaseColor = renderer.color,
                PhaseOffset = _luminousRenderers.Count * 0.45f
            });
        }

        [HideFromIl2Cpp]
        public void SetSabotageLightsActive(bool active)
        {
            if (_sabotageLightsActive && !active)
            {
                _luminousNeedsRestore = true;
            }

            _sabotageLightsActive = active;
        }

        [HideFromIl2Cpp]
        public void Clear()
        {
            _frameAnimations.Clear();
            _swayAnimations.Clear();
            _twinkleAnimations.Clear();
            _luminousRenderers.Clear();
            _luminousNeedsRestore = false;
        }

        private void Update()
        {
            _cameraFollowCallback?.Invoke();

            float dt = Time.deltaTime;
            if (!float.IsFinite(dt) || dt < 0f)
            {
                dt = 0f;
            }

            UpdateFrameAnimations(dt);
            UpdateSwayAnimations(dt);
            UpdateTwinkleAnimations(dt);
            UpdateLuminousGlow(dt);
        }

        [HideFromIl2Cpp]
        private void UpdateFrameAnimations(float dt)
        {
            for (int i = _frameAnimations.Count - 1; i >= 0; i--)
            {
                FrameAnimationEntry entry = _frameAnimations[i];
                if (!entry.Renderer || entry.Frames.Length == 0)
                {
                    SwapRemove(_frameAnimations, i);
                    continue;
                }

                entry.Elapsed += dt;
                int index = (int)(entry.Elapsed * entry.Fps) % entry.Frames.Length;
                if (index != entry.LastFrameIndex)
                {
                    Sprite frame = entry.Frames[index];
                    if (frame)
                    {
                        entry.Renderer.sprite = frame;
                    }

                    entry.LastFrameIndex = index;
                }

                _frameAnimations[i] = entry;
            }
        }

        [HideFromIl2Cpp]
        private void UpdateSwayAnimations(float dt)
        {
            for (int i = _swayAnimations.Count - 1; i >= 0; i--)
            {
                SwayAnimationEntry entry = _swayAnimations[i];
                if (!entry.Target)
                {
                    SwapRemove(_swayAnimations, i);
                    continue;
                }

                entry.Elapsed += dt;
                float angleZ = entry.BaseRotationZ + Mathf.Sin(entry.Elapsed * entry.Speed) * entry.Amplitude;
                entry.Target.localRotation = Quaternion.Euler(0f, 0f, angleZ);
                _swayAnimations[i] = entry;
            }
        }

        [HideFromIl2Cpp]
        private void UpdateTwinkleAnimations(float dt)
        {
            for (int i = _twinkleAnimations.Count - 1; i >= 0; i--)
            {
                TwinkleAnimationEntry entry = _twinkleAnimations[i];
                if (!entry.Renderer)
                {
                    SwapRemove(_twinkleAnimations, i);
                    continue;
                }

                entry.Elapsed += dt;
                float wave = 0.5f + 0.5f * Mathf.Sin(entry.Elapsed * entry.Speed);
                float alpha = Mathf.Clamp01(1f - entry.Amplitude + entry.Amplitude * wave);
                Color color = entry.Renderer.color;
                color.a = alpha;
                entry.Renderer.color = color;
                _twinkleAnimations[i] = entry;
            }
        }

        [HideFromIl2Cpp]
        private void UpdateLuminousGlow(float dt)
        {
            if (!_sabotageLightsActive && !_luminousNeedsRestore)
            {
                return;
            }

            _luminousElapsed += dt;

            for (int i = _luminousRenderers.Count - 1; i >= 0; i--)
            {
                LuminousEntry entry = _luminousRenderers[i];
                if (!entry.Renderer)
                {
                    SwapRemove(_luminousRenderers, i);
                    continue;
                }

                Color current = entry.Renderer.color;
                if (_sabotageLightsActive)
                {
                    float boost = MidnightCountdownState.CalculateLightsBoostMultiplier(_luminousElapsed + entry.PhaseOffset, true);
                    entry.Renderer.color = new Color(
                        entry.BaseColor.r * boost,
                        entry.BaseColor.g * boost,
                        entry.BaseColor.b * (boost * 0.96f),
                        current.a);
                }
                else
                {
                    entry.Renderer.color = new Color(
                        entry.BaseColor.r,
                        entry.BaseColor.g,
                        entry.BaseColor.b,
                        current.a);
                }
            }

            if (!_sabotageLightsActive)
            {
                _luminousNeedsRestore = false;
            }
        }

        [HideFromIl2Cpp]
        private static void SwapRemove<T>(List<T> list, int index)
        {
            int last = list.Count - 1;
            if (index < last)
            {
                list[index] = list[last];
            }

            list.RemoveAt(last);
        }

        private struct FrameAnimationEntry
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public float Fps;
            public float Elapsed;
            public int LastFrameIndex;
        }

        private struct SwayAnimationEntry
        {
            public Transform Target;
            public float BaseRotationZ;
            public float Amplitude;
            public float Speed;
            public float Elapsed;
        }

        private struct TwinkleAnimationEntry
        {
            public SpriteRenderer Renderer;
            public float Amplitude;
            public float Speed;
            public float Elapsed;
        }

        private struct LuminousEntry
        {
            public SpriteRenderer Renderer;
            public Color BaseColor;
            public float PhaseOffset;
        }
    }
}
