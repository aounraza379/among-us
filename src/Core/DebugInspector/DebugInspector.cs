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
    /// F9-toggled in-game Theme Switcher &amp; Debug Inspector displaying LocalPlayer (x, y, z),
    /// current Skeld room, live theme switching (None / Christmas / Happy New Year 2027),
    /// active prop/animation counts, scene anchor dumper, and live reload for <c>skeld.json</c>.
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
                new Rect(20f, 20f, 410f, 340f),
                "Among Us Theme Switcher & Inspector (F9)",
                new Action(DrawWindowContents))
            {
                Enabled = false
            };
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9) && _window is not null)
            {
                _window.Enabled = !_window.Enabled;
            }
        }

        private void OnGUI()
        {
            if (_window is not null && _window.Enabled)
            {
                _window.OnGUI();
            }
        }

        [HideFromIl2Cpp]
        private void DrawWindowContents()
        {
            // Live Theme Switcher section
            if (_themeManager is not null)
            {
                GUILayout.Label($"Active Theme: {_themeManager.ActiveTheme?.DisplayName ?? "None"} ({_themeManager.ActiveThemeId})");
                IReadOnlyList<ITheme> themes = _themeManager.RegisteredThemes;
                if (themes.Count > 0)
                {
                    GUILayout.BeginHorizontal();
                    for (int i = 0; i < themes.Count; i++)
                    {
                        ITheme theme = themes[i];
                        bool isActive = string.Equals(theme.Id, _themeManager.ActiveThemeId, StringComparison.OrdinalIgnoreCase);
                        string label = isActive ? $"[{theme.DisplayName}]" : theme.DisplayName;
                        if (GUILayout.Button(label))
                        {
                            _themeManager.SwitchTheme(theme.Id);
                        }
                    }

                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(6f);
            }

            PlayerControl? localPlayer = PlayerControl.LocalPlayer;
            if (localPlayer)
            {
                Vector3 pos = localPlayer.transform.position;
                Vector2 truePos = localPlayer.GetTruePosition();
                GUILayout.Label($"Transform XYZ: ({pos.x:F2}, {pos.y:F2}, {pos.z:F4})");
                GUILayout.Label($"TruePos XY: ({truePos.x:F2}, {truePos.y:F2}) | YSort Z: {DepthSortUtility.CalculateYSortZ(truePos.y):F4}");
                GUILayout.Label($"Current Room: {DetectCurrentRoom(truePos)}");
            }
            else
            {
                GUILayout.Label("LocalPlayer: (not spawned)");
                GUILayout.Label("Current Room: N/A");
            }

            GUILayout.Space(6f);
            GUILayout.Label($"Spawned Props: {_themeManager?.SpawnedPropCount ?? 0} | Animations: {_themeManager?.ActiveAnimationCount ?? 0}");
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reload skeld.json"))
            {
                _themeManager?.ReloadActiveConfig();
            }

            if (GUILayout.Button("Dump Scene Anchors"))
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
