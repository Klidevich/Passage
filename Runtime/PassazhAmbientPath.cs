using System;
using Audio.SpatialSystem;
using Comfort.Common;
using EFT.DataProviding;
using EFT.Utilities;
using UnityEngine;

// These nine ambience emitters and the glass clips are plain Unity sources.
// They have no EFT processor. For them only, compare the direct transmission
// with an alternative through the map's live portals. Never modify EFT audio.
internal static class PassazhAmbientPath
{
    internal static void Resolve(Vector3 ear, Vector3 source, ref ISpatialAudioRoom sourceRoom,
                                 ref float gain, ref float cutoff)
    {
        if (gain >= .99f || !SpatialAudioSystem.Initialized ||
            !MonoBehaviourSingleton<SpatialAudioSystem>.Instantiated) return;
        var system = MonoBehaviourSingleton<SpatialAudioSystem>.Instance;
        if (!system || system.ListenerCurrentRoom == null ||
            !DataProvider.TryGetData<SpatialAudioDataContainer>(out var data) || data == null || data.IsDisposed) return;

        if (sourceRoom == null || !sourceRoom.IsValid)
            sourceRoom = Locate(data, source);
        if (sourceRoom == null || !sourceRoom.IsValid || sourceRoom.ID == system.ListenerCurrentRoom.ID ||
            !system.TryGetMatchingRoomPair(sourceRoom, out var pair, out var reversed) ||
            pair?.Routes == null) return;

        // Pair order is fixed in the bake. Walk from the emitter towards
        // the listener. Prefer short detours with open doors. Never amplify
        // a clear direct path or apply two filters to the same signal.
        float direct = Vector3.Distance(source, ear);
        foreach (var route in pair.Routes)
        {
            var ids = route.PortalIDs;
            if (ids == null || ids.Length == 0) continue;
            float travel = 0f, closure = 0f;
            var point = source;
            for (int n = 0; n < ids.Length; n++)
            {
                short id = ids[reversed ? ids.Length - 1 - n : n];
                if (!data.PortalsByID.TryGetValue(id, out var portal) || !portal)
                {
                    travel = float.PositiveInfinity;
                    break;
                }
                var next = portal.transform.position;
                travel += Vector3.Distance(point, next);
                closure += Mathf.Clamp01(portal.PortalClosureLevel);
                point = next;
            }
            float extra = Mathf.Max(0, travel + Vector3.Distance(point, ear) - direct);
            // Metres of detour, bends and door state share one loss budget.
            float loss = .13f * extra + .16f * ids.Length + 1.65f * closure;
            float alternative = Mathf.Exp(-loss);
            if (alternative <= gain) continue;
            gain = alternative;
            cutoff = Mathf.Max(cutoff, 16500f * Mathf.Exp(-1.28f * loss));
        }
    }

    // Called once per fixed emitter, and for each isolated glass impact.
    static ISpatialAudioRoom Locate(SpatialAudioDataContainer data, Vector3 point)
    {
        SpatialAudioRoom result = null;
        foreach (var entry in data.RoomsByID)
        {
            if (!(entry.Value is SpatialAudioRoom room) || !room || !room.IsValid || room.Colliders == null) continue;
            if (result && (room.IsOutdoor || (!result.IsOutdoor && room.RoomSize >= result.RoomSize))) continue;
            foreach (var area in room.Colliders)
            {
                if (!area || !area.enabled || !area.bounds.Contains(point)) continue;
                var local = area.transform.InverseTransformPoint(point) - area.center;
                var half = area.size * .5f;
                if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y || Mathf.Abs(local.z) > half.z) continue;
                result = room;
                break;
            }
        }
        return result;
    }
}
