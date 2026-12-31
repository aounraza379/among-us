using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Resolves prop placements against real runtime Unity scene geometry on The Skeld and
/// Dropship Lobby (PlainShipRoom colliders, MeetingSpawnCenter, AllConsoles, AllVents,
/// wall colliders, and LobbyBehaviour laptop/spawn bounds) so props never float in empty
/// space, half-clip into walls, or obstruct doorways/vents/tasks.
/// Shared across all themes (Christmas, Happy New Year 2027, and future themes).
/// </summary>
public static class SceneAnchorResolver
{
    private const float MinVentDistance = 1.15f;
    private const float MinConsoleDistance = 0.85f;
    private const float MinConsoleAnchoredDistance = 0.55f;
    private const float MaxCorridorProbeDistance = 4.5f;
    private const float CorridorWallMargin = 0.42f;

    public readonly struct ResolvedPlacement
    {
        public readonly bool IsValid;
        public readonly Vector2 Position;

        public ResolvedPlacement(bool isValid, Vector2 position)
        {
            IsValid = isValid;
            Position = position;
        }
    }

    public readonly struct LobbyAnchors
    {
        public readonly Vector2 Center;
        public readonly Vector2 TopWallCenter;
        public readonly Vector2 LaptopPosition;
        public readonly Vector2 TopLeftCorner;
        public readonly Vector2 TopRightCorner;
        public readonly Vector2 BottomLeftCorner;
        public readonly Vector2 BottomRightCorner;

        public LobbyAnchors(
            Vector2 center,
            Vector2 topWallCenter,
            Vector2 laptopPosition,
            Vector2 topLeftCorner,
            Vector2 topRightCorner,
            Vector2 bottomLeftCorner,
            Vector2 bottomRightCorner)
        {
            Center = center;
            TopWallCenter = topWallCenter;
            LaptopPosition = laptopPosition;
            TopLeftCorner = topLeftCorner;
            TopRightCorner = topRightCorner;
            BottomLeftCorner = bottomLeftCorner;
            BottomRightCorner = bottomRightCorner;
        }
    }

    public static ResolvedPlacement ResolveSkeldProp(ShipStatus shipStatus, PropPlacementConfig prop)
    {
        if (!shipStatus || prop is null)
        {
            return new ResolvedPlacement(false, Vector2.zero);
        }

        PropAnchorConfig? anchor = prop.Anchor;
        if (anchor is null || string.Equals(anchor.Type, "absolute", StringComparison.OrdinalIgnoreCase))
        {
            return new ResolvedPlacement(true, new Vector2(prop.X, prop.Y));
        }

        string roomKey = !string.IsNullOrWhiteSpace(anchor.Room) ? anchor.Room : prop.Room;
        string anchorType = anchor.Type.ToLowerInvariant();

        switch (anchorType)
        {
            case "meeting_table":
            {
                Vector2 tableCenter = shipStatus.MeetingSpawnCenter;
                Vector2 candidate = new(tableCenter.x + anchor.OffsetX, tableCenter.y + anchor.OffsetY);
                if (anchor.RequireWalkable && TryFindRoom(shipStatus, "Cafeteria", out PlainShipRoom? caf) && caf != null && caf.roomArea != null)
                {
                    if (TryFindSafeFloorPoint(shipStatus, caf, candidate, anchor.ClearanceRadius, MinConsoleDistance, out Vector2 safe))
                    {
                        return new ResolvedPlacement(true, safe);
                    }

                    return new ResolvedPlacement(false, candidate);
                }

                return new ResolvedPlacement(true, candidate);
            }

            case "room_wall_top":
            {
                if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? room) || room == null || room.roomArea == null)
                {
                    return new ResolvedPlacement(true, new Vector2(prop.X, prop.Y));
                }

                Bounds bounds = room.roomArea.bounds;
                float insetX = Mathf.Min(0.8f, bounds.size.x * 0.16f);
                float targetX = Mathf.Lerp(bounds.min.x + insetX, bounds.max.x - insetX, Mathf.Clamp01(anchor.NormX)) + anchor.OffsetX;
                float wallSeamY = FindUpperRoomEdgeY(room.roomArea, targetX, bounds);
                return new ResolvedPlacement(true, new Vector2(targetX, wallSeamY + anchor.OffsetY));
            }

            case "room_corner":
            {
                if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? room) || room == null || room.roomArea == null)
                {
                    return new ResolvedPlacement(false, new Vector2(prop.X, prop.Y));
                }

                Bounds bounds = room.roomArea.bounds;
                float insetX = Mathf.Min(0.85f, bounds.size.x * 0.22f);
                float insetY = Mathf.Min(0.85f, bounds.size.y * 0.22f);
                string corner = (anchor.Corner ?? "top_left").ToLowerInvariant();

                Vector2 cornerSeed = corner switch
                {
                    "top_right" => new Vector2(bounds.max.x - insetX, bounds.max.y - insetY),
                    "bottom_left" => new Vector2(bounds.min.x + insetX, bounds.min.y + insetY),
                    "bottom_right" => new Vector2(bounds.max.x - insetX, bounds.min.y + insetY),
                    _ => new Vector2(bounds.min.x + insetX, bounds.max.y - insetY),
                };

                cornerSeed += new Vector2(anchor.OffsetX, anchor.OffsetY);

                if (TryFindSafeFloorPoint(shipStatus, room, cornerSeed, anchor.ClearanceRadius, MinConsoleDistance, out Vector2 safe))
                {
                    return new ResolvedPlacement(true, safe);
                }

                return new ResolvedPlacement(false, cornerSeed);
            }

            case "room_floor":
            {
                if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? room) || room == null || room.roomArea == null)
                {
                    return new ResolvedPlacement(false, new Vector2(prop.X, prop.Y));
                }

                Bounds bounds = room.roomArea.bounds;
                Vector2 seed = new(
                    Mathf.Lerp(bounds.min.x, bounds.max.x, Mathf.Clamp01(anchor.NormX)) + anchor.OffsetX,
                    Mathf.Lerp(bounds.min.y, bounds.max.y, Mathf.Clamp01(anchor.NormY)) + anchor.OffsetY);

                if (TryFindSafeFloorPoint(shipStatus, room, seed, anchor.ClearanceRadius, MinConsoleDistance, out Vector2 safe))
                {
                    return new ResolvedPlacement(true, safe);
                }

                return new ResolvedPlacement(false, seed);
            }

            case "console":
            {
                if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? room) || room == null || room.roomArea == null)
                {
                    return new ResolvedPlacement(false, new Vector2(prop.X, prop.Y));
                }

                Console? targetConsole = FindRoomConsole(shipStatus, room.RoomId, anchor.ConsoleIndex);
                if (targetConsole == null)
                {
                    return new ResolvedPlacement(false, new Vector2(prop.X, prop.Y));
                }

                Vector3 cPos = targetConsole.transform.position;
                Vector2 seed = new(cPos.x + anchor.OffsetX, cPos.y + anchor.OffsetY);
                if (TryFindSafeFloorPoint(shipStatus, room, seed, anchor.ClearanceRadius, MinConsoleAnchoredDistance, out Vector2 safe))
                {
                    return new ResolvedPlacement(true, safe);
                }

                return new ResolvedPlacement(false, seed);
            }

            case "hallway_midpoint":
            {
                return ResolveHallwayMidpoint(shipStatus, roomKey, anchor, prop);
            }

            case "space_window":
            {
                if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? room) || room == null || room.roomArea == null)
                {
                    return new ResolvedPlacement(true, new Vector2(prop.X, prop.Y));
                }

                Bounds b = room.roomArea.bounds;
                Vector2 windowPos = new(b.center.x + anchor.OffsetX, b.max.y + anchor.OffsetY);
                return new ResolvedPlacement(true, windowPos);
            }

            default:
                return new ResolvedPlacement(true, new Vector2(prop.X, prop.Y));
        }
    }

    /// <summary>
    /// Resolves a hallway prop strictly inside a verified walkable corridor between two rooms
    /// (handling both straight corridors like Cafeteria ↔ Weapons and L-shaped corridors like
    /// Weapons ↔ Navigation), clamping offsets inside real wall raycast bounds so overhead
    /// string lights never drift into hull walls or outer space.
    /// </summary>
    private static ResolvedPlacement ResolveHallwayMidpoint(
        ShipStatus shipStatus,
        string roomKey,
        PropAnchorConfig anchor,
        PropPlacementConfig prop)
    {
        if (!TryFindRoom(shipStatus, roomKey, out PlainShipRoom? roomA) || roomA == null || roomA.roomArea == null ||
            string.IsNullOrWhiteSpace(anchor.TargetRoom) ||
            !TryFindRoom(shipStatus, anchor.TargetRoom, out PlainShipRoom? roomB) || roomB == null || roomB.roomArea == null)
        {
            return new ResolvedPlacement(false, new Vector2(prop.X, prop.Y));
        }

        Vector2 centerA = roomA.roomArea.bounds.center;
        Vector2 centerB = roomB.roomArea.bounds.center;
        Vector2 straightMid = (centerA + centerB) * 0.5f;
        Vector2 hintPoint = new(prop.X, prop.Y);

        // Candidate seeds ordered from most direct to L-bend / hint fallbacks:
        // 1. Straight midpoint between room centers
        // 2. Config hint point (great for L-shaped corridors like Weapons <-> Navigation)
        // 3. Upper/lower L-bend elbows
        // 4. Quarter points along the segment
        Vector2[] seeds =
        {
            straightMid,
            hintPoint,
            new Vector2(centerB.x, centerA.y),
            new Vector2(centerA.x, centerB.y),
            Vector2.Lerp(centerA, centerB, 0.38f),
            Vector2.Lerp(centerA, centerB, 0.62f)
        };

        for (int i = 0; i < seeds.Length; i++)
        {
            if (TryFindBoundedCorridorPoint(seeds[i], 0.32f, 2.0f, out Vector2 corridorCenter, out float minX, out float maxX, out float minY, out float maxY))
            {
                // Clamp requested offset strictly inside the detected corridor wall bounds.
                float targetX = MidnightCountdownState.ClampToCorridorSpan(corridorCenter.x + anchor.OffsetX, minX, maxX, CorridorWallMargin);
                float targetY = MidnightCountdownState.ClampToCorridorSpan(corridorCenter.y + anchor.OffsetY, minY, maxY, CorridorWallMargin);

                Vector2 finalPos = new(targetX, targetY);
                if (!IsBlockedBySolidCollider(finalPos, 0.18f))
                {
                    return new ResolvedPlacement(true, finalPos);
                }

                return new ResolvedPlacement(true, corridorCenter);
            }
        }

        // Last resort: check if the config hint itself is unblocked inside a bounded corridor.
        if (IsInsideBoundedCorridor(hintPoint, 0.25f, out _, out _, out _, out _))
        {
            return new ResolvedPlacement(true, hintPoint);
        }

        return new ResolvedPlacement(false, straightMid);
    }

    private static bool TryFindBoundedCorridorPoint(
        Vector2 seed,
        float clearanceRadius,
        float maxSearchRadius,
        out Vector2 corridorCenter,
        out float minX,
        out float maxX,
        out float minY,
        out float maxY)
    {
        if (IsInsideBoundedCorridor(seed, clearanceRadius, out minX, out maxX, out minY, out maxY))
        {
            corridorCenter = ComputeCorridorCenter(seed, minX, maxX, minY, maxY);
            return true;
        }

        const int rings = 4;
        const int angles = 8;
        for (int r = 1; r <= rings; r++)
        {
            float dist = (r / (float)rings) * maxSearchRadius;
            for (int a = 0; a < angles; a++)
            {
                float rad = (a / (float)angles) * Mathf.PI * 2f;
                Vector2 candidate = new(seed.x + Mathf.Cos(rad) * dist, seed.y + Mathf.Sin(rad) * dist);
                if (IsInsideBoundedCorridor(candidate, clearanceRadius, out minX, out maxX, out minY, out maxY))
                {
                    corridorCenter = ComputeCorridorCenter(candidate, minX, maxX, minY, maxY);
                    return true;
                }
            }
        }

        corridorCenter = seed;
        minX = float.NegativeInfinity;
        maxX = float.PositiveInfinity;
        minY = float.NegativeInfinity;
        maxY = float.PositiveInfinity;
        return false;
    }

    private static Vector2 ComputeCorridorCenter(Vector2 point, float minX, float maxX, float minY, float maxY)
    {
        float cx = (float.IsFinite(minX) && float.IsFinite(maxX)) ? (minX + maxX) * 0.5f : point.x;
        float cy = (float.IsFinite(minY) && float.IsFinite(maxY)) ? (minY + maxY) * 0.5f : point.y;
        return new Vector2(cx, cy);
    }

    /// <summary>
    /// Verifies that <paramref name="point"/> is walkable (not inside a solid wall) AND enclosed
    /// between real ship walls either vertically (horizontal hallway) or horizontally (vertical hallway),
    /// rejecting empty outer space outside the hull.
    /// </summary>
    private static bool IsInsideBoundedCorridor(
        Vector2 point,
        float clearanceRadius,
        out float minX,
        out float maxX,
        out float minY,
        out float maxY)
    {
        minX = float.NegativeInfinity;
        maxX = float.PositiveInfinity;
        minY = float.NegativeInfinity;
        maxY = float.PositiveInfinity;

        if (IsBlockedBySolidCollider(point, clearanceRadius))
        {
            return false;
        }

        bool hitUp = TryRaycastSolidWall(point, Vector2.up, MaxCorridorProbeDistance, out float upDist);
        bool hitDown = TryRaycastSolidWall(point, Vector2.down, MaxCorridorProbeDistance, out float downDist);
        bool hitLeft = TryRaycastSolidWall(point, Vector2.left, MaxCorridorProbeDistance, out float leftDist);
        bool hitRight = TryRaycastSolidWall(point, Vector2.right, MaxCorridorProbeDistance, out float rightDist);

        if (hitUp) maxY = point.y + upDist;
        if (hitDown) minY = point.y - downDist;
        if (hitLeft) minX = point.x - leftDist;
        if (hitRight) maxX = point.x + rightDist;

        bool boundedVertically = hitUp && hitDown && (upDist + downDist) >= 0.9f && (upDist + downDist) <= 5.5f;
        bool boundedHorizontally = hitLeft && hitRight && (leftDist + rightDist) >= 0.9f && (leftDist + rightDist) <= 5.5f;

        return boundedVertically || boundedHorizontally;
    }

    private static bool TryRaycastSolidWall(Vector2 origin, Vector2 direction, float maxDistance, out float distance)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, maxDistance, Constants.ShipAndObjectsMask);
        if (hits != null)
        {
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D? col = hits[i].collider;
                if (col != null && !col.isTrigger && hits[i].distance > 0.05f && hits[i].distance < best)
                {
                    best = hits[i].distance;
                }
            }

            if (best < float.MaxValue)
            {
                distance = best;
                return true;
            }
        }

        distance = maxDistance;
        return false;
    }

    public static List<Vector3> ResolveSkeldFireworkAnchors(ShipStatus shipStatus)
    {
        var anchors = new List<Vector3>(8);
        if (!shipStatus)
        {
            return anchors;
        }

        // Cafeteria top panoramic space window (left & right arcs)
        if (TryFindRoom(shipStatus, "Cafeteria", out PlainShipRoom? caf) && caf != null && caf.roomArea != null)
        {
            Bounds b = caf.roomArea.bounds;
            anchors.Add(new Vector3(b.center.x - 1.4f, b.max.y + 1.8f, 0.5f));
            anchors.Add(new Vector3(b.center.x + 1.4f, b.max.y + 1.8f, 0.5f));
        }

        // Weapons upper-right panoramic space window
        if (TryFindRoom(shipStatus, "Weapons", out PlainShipRoom? weap) && weap != null && weap.roomArea != null)
        {
            Bounds b = weap.roomArea.bounds;
            anchors.Add(new Vector3(b.max.x + 1.4f, b.max.y + 1.2f, 0.5f));
            anchors.Add(new Vector3(b.center.x + 0.4f, b.max.y + 1.6f, 0.5f));
        }

        // Navigation far-right panoramic nose window (upper & lower)
        if (TryFindRoom(shipStatus, "Navigation", out PlainShipRoom? nav) && nav != null && nav.roomArea != null)
        {
            Bounds b = nav.roomArea.bounds;
            anchors.Add(new Vector3(b.max.x + 1.9f, b.center.y + 0.9f, 0.5f));
            anchors.Add(new Vector3(b.max.x + 1.9f, b.center.y - 0.8f, 0.5f));
        }

        // Shields lower-right space window
        if (TryFindRoom(shipStatus, "Shields", out PlainShipRoom? shields) && shields != null && shields.roomArea != null)
        {
            Bounds b = shields.roomArea.bounds;
            anchors.Add(new Vector3(b.max.x + 1.3f, b.min.y - 1.2f, 0.5f));
        }

        // Hallway / O2 outer space vista
        if (TryFindRoom(shipStatus, "O2", out PlainShipRoom? o2) && o2 != null && o2.roomArea != null)
        {
            Bounds b = o2.roomArea.bounds;
            anchors.Add(new Vector3(b.max.x + 2.2f, b.max.y + 1.1f, 0.5f));
        }

        return anchors;
    }

    public static LobbyAnchors ResolveLobbyAnchors(LobbyBehaviour lobby)
    {
        // Compute real walkable bounds from LobbyBehaviour.SpawnPositions.
        float minX = -2.2f, maxX = 2.2f, minY = -0.8f, maxY = 2.2f;
        if (lobby != null && lobby.SpawnPositions != null && lobby.SpawnPositions.Length > 0)
        {
            minX = float.MaxValue;
            maxX = float.MinValue;
            minY = float.MaxValue;
            maxY = float.MinValue;

            for (int i = 0; i < lobby.SpawnPositions.Length; i++)
            {
                Vector2 sp = lobby.SpawnPositions[i];
                if (sp.x < minX) minX = sp.x;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.y > maxY) maxY = sp.y;
            }
        }

        Vector2 center = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        Vector2 laptopPos = new(center.x, maxY + 0.35f);

        // Locate the actual customization laptop console inside LobbyBehaviour hierarchy.
        if (lobby != null)
        {
            Console[] consoles = lobby.GetComponentsInChildren<Console>(true);
            for (int i = 0; i < consoles.Length; i++)
            {
                Console c = consoles[i];
                if (!c)
                {
                    continue;
                }

                string n = c.gameObject.name.ToLowerInvariant();
                if (n.Contains("customize") || n.Contains("laptop") || n.Contains("wardrobe") || n.Contains("panel"))
                {
                    Vector3 pos = c.transform.position;
                    laptopPos = new Vector2(pos.x, pos.y);
                    break;
                }
            }
        }

        // Anchor top wall marquee/wreath cleanly above the interior upper frame.
        Vector2 topWall = new(center.x, Mathf.Max(maxY + 1.15f, laptopPos.y + 0.85f));

        // Ground corner props inside the real spawnable interior, nudged clear of walls.
        Vector2 tl = FindNearestOpenPoint(new Vector2(minX - 0.35f, maxY + 0.15f), 0.35f, 1.0f);
        Vector2 tr = FindNearestOpenPoint(new Vector2(maxX + 0.35f, maxY + 0.15f), 0.35f, 1.0f);
        Vector2 bl = FindNearestOpenPoint(new Vector2(minX - 0.35f, minY - 0.15f), 0.35f, 1.0f);
        Vector2 br = FindNearestOpenPoint(new Vector2(maxX + 0.35f, minY - 0.15f), 0.35f, 1.0f);

        return new LobbyAnchors(center, topWall, laptopPos, tl, tr, bl, br);
    }

    public static void DumpSceneAnchorsToLog(ManualLogSource? log)
    {
        if (log is null)
        {
            return;
        }

        ShipStatus? ship = ShipStatus.Instance;
        if (ship != null)
        {
            log.LogInfo($"[SceneDump] ShipStatus='{ship.name}', MeetingSpawnCenter=({ship.MeetingSpawnCenter.x:F2}, {ship.MeetingSpawnCenter.y:F2})");
            if (ship.AllRooms != null)
            {
                for (int i = 0; i < ship.AllRooms.Count; i++)
                {
                    PlainShipRoom? room = ship.AllRooms[i];
                    if (room && room.roomArea)
                    {
                        Bounds b = room.roomArea.bounds;
                        log.LogInfo($"[SceneDump] Room {room.RoomId}: X=[{b.min.x:F2}..{b.max.x:F2}] Y=[{b.min.y:F2}..{b.max.y:F2}] Center=({b.center.x:F2}, {b.center.y:F2})");
                    }
                }
            }
        }

        LobbyBehaviour? lobby = LobbyBehaviour.Instance;
        if (lobby != null)
        {
            LobbyAnchors la = ResolveLobbyAnchors(lobby);
            log.LogInfo($"[SceneDump] Lobby Center=({la.Center.x:F2}, {la.Center.y:F2}) TopWall=({la.TopWallCenter.x:F2}, {la.TopWallCenter.y:F2}) Laptop=({la.LaptopPosition.x:F2}, {la.LaptopPosition.y:F2})");
        }
    }

    public static bool TryMapRoomName(string? roomName, out SystemTypes systemType)
    {
        if (string.IsNullOrWhiteSpace(roomName))
        {
            systemType = default;
            return false;
        }

        string normalized = roomName.Trim().ToLowerInvariant();
        switch (normalized)
        {
            case "cafeteria": systemType = SystemTypes.Cafeteria; return true;
            case "admin": systemType = SystemTypes.Admin; return true;
            case "weapons": systemType = SystemTypes.Weapons; return true;
            case "navigation":
            case "nav": systemType = SystemTypes.Nav; return true;
            case "medbay": systemType = SystemTypes.MedBay; return true;
            case "electrical": systemType = SystemTypes.Electrical; return true;
            case "storage": systemType = SystemTypes.Storage; return true;
            case "o2":
            case "lifesupp": systemType = SystemTypes.LifeSupp; return true;
            case "shields": systemType = SystemTypes.Shields; return true;
            case "comms":
            case "communications": systemType = SystemTypes.Comms; return true;
            case "security": systemType = SystemTypes.Security; return true;
            case "upperengine": systemType = SystemTypes.UpperEngine; return true;
            case "lowerengine": systemType = SystemTypes.LowerEngine; return true;
            case "reactor": systemType = SystemTypes.Reactor; return true;
            default:
                return Enum.TryParse(roomName, true, out systemType);
        }
    }

    private static bool TryFindRoom(ShipStatus shipStatus, string? roomName, out PlainShipRoom? foundRoom)
    {
        foundRoom = null;
        if (!shipStatus || shipStatus.AllRooms == null || !TryMapRoomName(roomName, out SystemTypes targetType))
        {
            return false;
        }

        for (int i = 0; i < shipStatus.AllRooms.Count; i++)
        {
            PlainShipRoom? room = shipStatus.AllRooms[i];
            if (room && room.RoomId == targetType)
            {
                foundRoom = room;
                return true;
            }
        }

        return false;
    }

    private static Console? FindRoomConsole(ShipStatus shipStatus, SystemTypes roomId, int index)
    {
        if (!shipStatus || shipStatus.AllConsoles == null)
        {
            return null;
        }

        int matchCount = 0;
        for (int i = 0; i < shipStatus.AllConsoles.Length; i++)
        {
            Console? console = shipStatus.AllConsoles[i];
            if (!console || console.Room != roomId)
            {
                continue;
            }

            if (matchCount == index)
            {
                return console;
            }

            matchCount++;
        }

        return null;
    }

    private static float FindUpperRoomEdgeY(Collider2D roomArea, float x, Bounds bounds)
    {
        const int steps = 20;
        float topY = bounds.max.y;
        float midY = bounds.center.y;

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float sampleY = Mathf.Lerp(topY, midY, t);
            if (roomArea.OverlapPoint(new Vector2(x, sampleY)))
            {
                return sampleY;
            }
        }

        return topY;
    }

    private static bool TryFindSafeFloorPoint(
        ShipStatus shipStatus,
        PlainShipRoom room,
        Vector2 seed,
        float clearanceRadius,
        float minConsoleDist,
        out Vector2 resolved)
    {
        Collider2D? area = room.roomArea;
        if (area == null)
        {
            resolved = seed;
            return false;
        }

        Vector2 center = area.bounds.center;

        // Try direct seed first, then march smoothly toward room center while sampling small lateral offsets.
        for (int step = 0; step <= 8; step++)
        {
            float t = step / 8f;
            Vector2 basePt = Vector2.Lerp(seed, center, t);
            if (IsSafeFloorPoint(shipStatus, area, basePt, clearanceRadius, minConsoleDist))
            {
                resolved = basePt;
                return true;
            }

            if (step > 0 && step < 7)
            {
                Vector2 perp = new(-(center.y - seed.y), center.x - seed.x);
                if (perp.sqrMagnitude > 0.001f)
                {
                    perp.Normalize();
                    Vector2 leftPt = basePt + perp * 0.45f;
                    if (IsSafeFloorPoint(shipStatus, area, leftPt, clearanceRadius, minConsoleDist))
                    {
                        resolved = leftPt;
                        return true;
                    }

                    Vector2 rightPt = basePt - perp * 0.45f;
                    if (IsSafeFloorPoint(shipStatus, area, rightPt, clearanceRadius, minConsoleDist))
                    {
                        resolved = rightPt;
                        return true;
                    }
                }
            }
        }

        resolved = seed;
        return false;
    }

    private static bool IsSafeFloorPoint(
        ShipStatus shipStatus,
        Collider2D roomArea,
        Vector2 point,
        float clearanceRadius,
        float minConsoleDist)
    {
        if (!roomArea.OverlapPoint(point))
        {
            return false;
        }

        if (IsBlockedBySolidCollider(point, clearanceRadius))
        {
            return false;
        }

        // Keep vents 100% unobstructed.
        if (shipStatus.AllVents != null)
        {
            float minVentSq = MinVentDistance * MinVentDistance;
            for (int i = 0; i < shipStatus.AllVents.Length; i++)
            {
                Vent? vent = shipStatus.AllVents[i];
                if (!vent)
                {
                    continue;
                }

                Vector3 vp = vent.transform.position;
                float dx = point.x - vp.x;
                float dy = point.y - vp.y;
                if ((dx * dx + dy * dy) < minVentSq)
                {
                    return false;
                }
            }
        }

        // Keep task consoles 100% readable and clickable.
        if (shipStatus.AllConsoles != null && minConsoleDist > 0f)
        {
            float minConsoleSq = minConsoleDist * minConsoleDist;
            for (int i = 0; i < shipStatus.AllConsoles.Length; i++)
            {
                Console? console = shipStatus.AllConsoles[i];
                if (!console)
                {
                    continue;
                }

                Vector3 cp = console.transform.position;
                float dx = point.x - cp.x;
                float dy = point.y - cp.y;
                if ((dx * dx + dy * dy) < minConsoleSq)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsBlockedBySolidCollider(Vector2 point, float radius)
    {
        if (radius <= 0.01f)
        {
            return false;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(point, radius, Constants.ShipAndObjectsMask);
        if (hits == null)
        {
            return false;
        }

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D? col = hits[i];
            if (col != null && !col.isTrigger)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 FindNearestOpenPoint(Vector2 seed, float radius, float maxSearchRadius)
    {
        if (!IsBlockedBySolidCollider(seed, radius))
        {
            return seed;
        }

        const int rings = 4;
        const int angles = 8;
        for (int r = 1; r <= rings; r++)
        {
            float dist = (r / (float)rings) * maxSearchRadius;
            for (int a = 0; a < angles; a++)
            {
                float rad = (a / (float)angles) * Mathf.PI * 2f;
                Vector2 candidate = new(seed.x + Mathf.Cos(rad) * dist, seed.y + Mathf.Sin(rad) * dist);
                if (!IsBlockedBySolidCollider(candidate, radius))
                {
                    return candidate;
                }
            }
        }

        return seed;
    }
}
