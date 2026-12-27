using System;
using AmongUsChristmasTheme.Core.ThemeEngine;
using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.ImGui;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.DebugInspector
{
    /// <summary>
    /// F9-toggled in-game Debug Inspector displaying LocalPlayer (x, y, z), current Skeld room,
    /// active theme/prop/animation counts, and a live reload button for <c>skeld.json</c>.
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
                new Rect(20f, 20f, 380f, 270f),
                "Christmas Theme Inspector (F9)",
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

            string themeId = _themeManager?.ActiveThemeId ?? string.Empty;
            GUILayout.Label($"Active Theme: {(string.IsNullOrEmpty(themeId) ? "none" : themeId)}");
            GUILayout.Label($"Spawned Props: {_themeManager?.SpawnedPropCount ?? 0} | Animations: {_themeManager?.ActiveAnimationCount ?? 0}");

            GUILayout.Space(6f);

            if (GUILayout.Button("Reload skeld.json"))
            {
                _themeManager?.ReloadActiveConfig();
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
