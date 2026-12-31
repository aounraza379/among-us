using System;
using System.Collections.Generic;
using AmongUsChristmasTheme.Core.ThemeEngine;
using AmongUsChristmasTheme.Themes.NewYear2027;
using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.ImGui;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.DebugInspector
{
    /// <summary>
    /// Always-accessible on-screen Theme Switcher button + F8/F9-toggled Inspector window.
    /// Lets players switch live between None (Vanilla), Christmas, and Happy New Year 2027
    /// with a single mouse click in Main Menu, Lobby, Freeplay, or live matches.
    /// </summary>
    [RegisterInIl2Cpp]
    public sealed class DebugInspector : MonoBehaviour
    {
        private ThemeManager? _themeManager;
        private DragWindow? _window;

        public DebugInspector(IntPtr ptr) : base(ptr)
        {
        }

        [HideFromIl2Cpp]
        public void Initialize(ThemeManager themeManager)
        {
            _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));
            _window = new DragWindow(
                new Rect(20f, 110f, 360f, 390f),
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
        }

        private void OnGUI()
        {
            if (_window is null)
            {
                return;
            }

            // Always-visible compact toggle button positioned cleanly below the top-right Map/Settings icons.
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

            if (GUILayout.Button("Test Party Popper Burst") && _themeManager?.Context != null)
            {
                Vector3 burstPos = localPlayer
                    ? localPlayer.transform.position
                    : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                _themeManager.Context.Weather.TriggerConfettiBurst(new Vector3(burstPos.x, burstPos.y + 0.3f, 0f), 45);
            }

            string status = _themeManager?.LastReloadStatus ?? string.Empty;
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label($"Status: {status}");
            }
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
