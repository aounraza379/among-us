using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.ImGui;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.DebugInspector
{
    /// <summary>
    /// Always-accessible on-screen Theme Switcher button + F8/F9-toggled Inspector window +
    /// F10 Live 10s Midnight Countdown HUD + Sabotage-Reactive Emergency Edge Pulse.
    /// </summary>
    [RegisterInIl2Cpp]
    public sealed class DebugInspector : MonoBehaviour
    {
        private ThemeManager? _themeManager;
        private DragWindow? _window;
        private readonly MidnightCountdownState _countdown = new();
        private SabotageSnapshot _lastSabotage;
        private float _sabotageElapsed;

        private GUIStyle? _countdownNumberStyle;
        private GUIStyle? _countdownShadowStyle;
        private GUIStyle? _finaleBannerStyle;
        private GUIStyle? _finaleSubStyle;

        public DebugInspector(IntPtr ptr) : base(ptr)
        {
        }

        [HideFromIl2Cpp]
        public void Initialize(ThemeManager themeManager)
        {
            _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));
            _window = new DragWindow(
                new Rect(20f, 110f, 368f, 455f),
                "Theme Switcher & Inspector (F8 / F9)",
                new Action(DrawWindowContents))
            {
                Enabled = false
            };
        }

        private void Update()
        {
            if ((Input.GetKeyDown(KeyCode.F9) || Input.GetKeyDown(KeyCode.F8)) && _window is not null)
            {
                _window.Enabled = !_window.Enabled;
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                StartOrToggleCountdown();
            }

            float dt = Time.deltaTime;
            if (!float.IsFinite(dt) || dt < 0f)
            {
                dt = 0f;
            }
            else if (dt > 0.1f)
            {
                dt = 0.1f;
            }

            // 1. Poll live Among Us sabotages and drive luminous glow boost for both themes.
            _lastSabotage = SabotageDetector.Poll();
            if (_lastSabotage.AnyEmergency)
            {
                _sabotageElapsed += dt;
            }
            else
            {
                _sabotageElapsed = 0f;
            }

            if (_themeManager?.Context != null)
            {
                _themeManager.Context.Animations.SetSabotageLightsActive(_lastSabotage.Lights);
            }

            // 2. Tick the live Midnight Countdown & Grand Finale waves.
            if (_countdown.IsRunning)
            {
                CountdownTickResult tick = _countdown.Tick(dt);
                if (tick.TriggerFinaleWave)
                {
                    FireCountdownFinaleWave(tick.EnteredFinale);
                }
            }
        }

        private void OnGUI()
        {
            // 1. Subtle red emergency edge tint during Reactor or O2 sabotages (clears immediately when fixed).
            if (_lastSabotage.AnyEmergency && !string.Equals(_themeManager?.ActiveThemeId, "none", StringComparison.OrdinalIgnoreCase))
            {
                DrawEmergencyEdgePulse();
            }

            // 2. Live 10s Midnight Countdown / Grand Finale centered overlay.
            if (_countdown.IsRunning)
            {
                DrawCountdownOverlay();
            }

            if (_window is null)
            {
                return;
            }

            // 3. Always-visible compact toggle button positioned cleanly below the top-right Map/Settings icons.
            string activeLabel = _themeManager?.ActiveTheme?.DisplayName ?? "None";
            string toggleText = _window.Enabled
                ? "Close Themes"
                : $"Themes: {ShortThemeLabel(activeLabel)}";

            float btnW = 164f;
            float btnH = 30f;
            float btnX = Mathf.Max(12f, Screen.width - btnW - 14f);
            float btnY = 96f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), toggleText))
            {
                _window.Enabled = !_window.Enabled;
            }

            if (_window.Enabled)
            {
                _window.OnGUI();
            }
        }

        [HideFromIl2Cpp]
        private void StartOrToggleCountdown()
        {
            if (_countdown.IsRunning)
            {
                _countdown.Cancel();
                return;
            }

            // If user starts countdown from Vanilla ("none"), switch into New Year 2027 automatically for the full show!
            if (_themeManager is not null &&
                string.Equals(_themeManager.ActiveThemeId, "none", StringComparison.OrdinalIgnoreCase))
            {
                _themeManager.SwitchTheme("newyear2027");
            }

            _countdown.Start(MidnightCountdownState.DefaultCountdownSeconds, MidnightCountdownState.DefaultFinaleSeconds);
        }

        [HideFromIl2Cpp]
        private void FireCountdownFinaleWave(bool isInitialBurst)
        {
            if (_themeManager?.Context == null)
            {
                return;
            }

            Vector3 center = ResolveBurstOrigin();
            bool isChristmas = string.Equals(_themeManager.ActiveThemeId, "christmas", StringComparison.OrdinalIgnoreCase);

            if (isChristmas)
            {
                int count = isInitialBurst ? 65 : 42;
                _themeManager.Context.Weather.TriggerSnowSparkleBurst(new Vector3(center.x, center.y + 0.4f, 0f), count);
                _themeManager.Context.Weather.TriggerSnowSparkleBurst(new Vector3(center.x - 1.6f, center.y + 0.7f, 0f), 28);
                _themeManager.Context.Weather.TriggerSnowSparkleBurst(new Vector3(center.x + 1.6f, center.y + 0.7f, 0f), 28);
            }
            else
            {
                int count = isInitialBurst ? 75 : 48;
                _themeManager.Context.Weather.TriggerConfettiBurst(new Vector3(center.x, center.y + 0.4f, 0f), count);
                _themeManager.Context.Weather.TriggerConfettiBurst(new Vector3(center.x - 1.8f, center.y + 0.6f, 0f), 30);
                _themeManager.Context.Weather.TriggerConfettiBurst(new Vector3(center.x + 1.8f, center.y + 0.6f, 0f), 30);
                _themeManager.Context.Weather.TriggerGrandFinaleFireworks(center);
            }
        }

        [HideFromIl2Cpp]
        private void DrawEmergencyEdgePulse()
        {
            float alpha = MidnightCountdownState.CalculateEmergencyPulseAlpha(_sabotageElapsed, true);
            if (alpha <= 0.001f)
            {
                return;
            }

            Texture2D tex = Texture2D.whiteTexture;
            if (tex == null)
            {
                return;
            }

            Color prevColor = GUI.color;
            GUI.color = new Color(0.95f, 0.10f, 0.10f, alpha);

            float w = Screen.width;
            float h = Screen.height;
            float border = Mathf.Clamp(Mathf.Min(w, h) * 0.022f, 12f, 28f);

            GUI.DrawTexture(new Rect(0f, 0f, w, border), tex);
            GUI.DrawTexture(new Rect(0f, h - border, w, border), tex);
            GUI.DrawTexture(new Rect(0f, border, border, h - border * 2f), tex);
            GUI.DrawTexture(new Rect(w - border, border, border, h - border * 2f), tex);

            GUI.color = prevColor;
        }

        [HideFromIl2Cpp]
        private void DrawCountdownOverlay()
        {
            EnsureOverlayStyles();

            float w = Screen.width;
            float h = Screen.height;
            bool isChristmas = string.Equals(_themeManager?.ActiveThemeId, "christmas", StringComparison.OrdinalIgnoreCase);

            Color prevColor = GUI.color;

            if (_countdown.Phase == CountdownPhase.Counting)
            {
                string numberText = _countdown.CurrentDisplayNumber.ToString();
                string caption = isChristmas ? "CHRISTMAS COUNTDOWN" : "NEW YEAR 2027 COUNTDOWN";

                var shadowRect = new Rect(3f, h * 0.18f + 3f, w, 140f);
                var mainRect = new Rect(0f, h * 0.18f, w, 140f);
                var subRect = new Rect(0f, h * 0.18f - 34f, w, 40f);

                GUI.color = new Color(0f, 0f, 0f, 0.72f);
                GUI.Label(shadowRect, numberText, _countdownShadowStyle!);

                GUI.color = isChristmas
                    ? new Color(0.88f, 0.97f, 1f, 0.98f)
                    : new Color(1f, 0.87f, 0.35f, 0.98f);
                GUI.Label(mainRect, numberText, _countdownNumberStyle!);

                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                GUI.Label(subRect, caption, _finaleSubStyle!);
            }
            else if (_countdown.Phase == CountdownPhase.Finale)
            {
                string bannerText = isChristmas ? "MERRY CHRISTMAS!" : "HAPPY NEW YEAR 2027!";
                float pulse = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 8.5f);

                var shadowRect = new Rect(3f, h * 0.20f + 3f, w, 120f);
                var mainRect = new Rect(0f, h * 0.20f, w, 120f);

                GUI.color = new Color(0f, 0f, 0f, 0.75f * pulse);
                GUI.Label(shadowRect, bannerText, _finaleBannerStyle!);

                GUI.color = isChristmas
                    ? new Color(0.85f, 1f, 0.90f, pulse)
                    : new Color(1f, 0.86f, 0.28f, pulse);
                GUI.Label(mainRect, bannerText, _finaleBannerStyle!);
            }

            GUI.color = prevColor;
        }

        [HideFromIl2Cpp]
        private void EnsureOverlayStyles()
        {
            if (_countdownNumberStyle == null)
            {
                _countdownNumberStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 96,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_countdownShadowStyle == null)
            {
                _countdownShadowStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 96,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_finaleBannerStyle == null)
            {
                _finaleBannerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 54,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_finaleSubStyle == null)
            {
                _finaleSubStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20,
                    fontStyle = FontStyle.Bold
                };
            }
        }

        [HideFromIl2Cpp]
        private void DrawWindowContents()
        {
            if (_themeManager is not null)
            {
                GUILayout.Label($"Active Theme: {_themeManager.ActiveTheme?.DisplayName ?? "None"}");
                GUILayout.Space(4f);

                IReadOnlyList<ITheme> themes = _themeManager.RegisteredThemes;
                for (int i = 0; i < themes.Count; i++)
                {
                    ITheme theme = themes[i];
                    bool isActive = string.Equals(theme.Id, _themeManager.ActiveThemeId, StringComparison.OrdinalIgnoreCase);
                    string label = isActive ? $">>> {theme.DisplayName} (ACTIVE) <<<" : $"Switch to: {theme.DisplayName}";
                    if (GUILayout.Button(label))
                    {
                        _themeManager.SwitchTheme(theme.Id);
                    }
                }

                GUILayout.Space(8f);
            }

            // Streamer / Interactive Countdown Controls
            string countdownBtnLabel = _countdown.IsRunning
                ? "Cancel Midnight Countdown (F10)"
                : "Start 10s Midnight Countdown (F10)";
            if (GUILayout.Button(countdownBtnLabel))
            {
                StartOrToggleCountdown();
            }

            if (GUILayout.Button("Test Celebration Burst") && _themeManager?.Context != null)
            {
                Vector3 burstPos = ResolveBurstOrigin();
                if (string.Equals(_themeManager.ActiveThemeId, "christmas", StringComparison.OrdinalIgnoreCase))
                {
                    _themeManager.Context.Weather.TriggerSnowSparkleBurst(new Vector3(burstPos.x, burstPos.y + 0.3f, 0f), 42);
                }
                else
                {
                    _themeManager.Context.Weather.TriggerConfettiBurst(new Vector3(burstPos.x, burstPos.y + 0.3f, 0f), 45);
                }
            }

            GUILayout.Space(6f);

            PlayerControl? localPlayer = PlayerControl.LocalPlayer;
            if (localPlayer)
            {
                Vector3 pos = localPlayer.transform.position;
                Vector2 truePos = localPlayer.GetTruePosition();
                GUILayout.Label($"Pos XY: ({truePos.x:F2}, {truePos.y:F2}) | Z: {pos.z:F4}");
                GUILayout.Label($"Current Room: {DetectCurrentRoom(truePos)}");
            }
            else
            {
                GUILayout.Label("LocalPlayer: (Menu / Lobby loading)");
            }

            GUILayout.Label($"Props: {_themeManager?.SpawnedPropCount ?? 0} | Anims: {_themeManager?.ActiveAnimationCount ?? 0}");
            GUILayout.Label($"Sabotage: {FormatSabotageStatus(_lastSabotage)}");
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reload skeld.json"))
            {
                _themeManager?.ReloadActiveConfig();
            }

            if (GUILayout.Button("Dump Anchors"))
            {
                SceneAnchorResolver.DumpSceneAnchorsToLog(_themeManager?.Context?.Log);
            }

            GUILayout.EndHorizontal();

            string status = _themeManager?.LastReloadStatus ?? string.Empty;
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label($"Status: {status}");
            }
        }

        [HideFromIl2Cpp]
        private static Vector3 ResolveBurstOrigin()
        {
            PlayerControl? localPlayer = PlayerControl.LocalPlayer;
            if (localPlayer)
            {
                return localPlayer.transform.position;
            }

            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }

        [HideFromIl2Cpp]
        private static string FormatSabotageStatus(SabotageSnapshot s)
        {
            if (!s.AnyActive)
            {
                return "All Systems Normal";
            }

            string text = string.Empty;
            if (s.Lights) text += "Lights ";
            if (s.Reactor) text += "Reactor ";
            if (s.O2) text += "O2 ";
            if (s.Comms) text += "Comms ";
            return text.Trim();
        }

        [HideFromIl2Cpp]
        private static string ShortThemeLabel(string displayName)
        {
            if (displayName.Contains("2027", StringComparison.OrdinalIgnoreCase))
            {
                return "NY 2027";
            }

            if (displayName.Contains("Christmas", StringComparison.OrdinalIgnoreCase))
            {
                return "Christmas";
            }

            return "None";
        }

        [HideFromIl2Cpp]
        private static string DetectCurrentRoom(Vector2 point)
        {
            ShipStatus? ship = ShipStatus.Instance;
            if (!ship || ship.AllRooms is null)
            {
                return "Hallway / Outside";
            }

            var rooms = ship.AllRooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                PlainShipRoom? room = rooms[i];
                if (room && room.roomArea && room.roomArea.OverlapPoint(point))
                {
                    return room.RoomId.ToString();
                }
            }

            return "Hallway / Outside";
        }
    }
}
