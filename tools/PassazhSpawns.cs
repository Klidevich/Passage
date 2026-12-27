using System;
using System.Linq;
using EFT;
using EFT.Game.Spawning;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

internal static class PassazhSpawns
{
    // Ground starts outside the player's entry sector. The other floors
    // are reached during play, independently of the two boss routes.
    static readonly V[] Pmc = {
        new V(-61, 0.0f, 46), new V(-48, 0.0f, 51), new V(-28, 0.0f, 51), new V(-8, 0.0f, 53),
        new V(11, 0.0f, 49), new V(30, 0.0f, 54), new V(47, 0.0f, 49), new V(61, 0.0f, 45),
        new V(-62, 0.0f, 35), new V(-47, 0.0f, 36), new V(-29, 0.0f, 34), new V(-15, 0.0f, 37),
        new V(4, 0.0f, 35), new V(23, 0.0f, 38), new V(41, 0.0f, 32), new V(59, 0.0f, 28),
        new V(-58, 0.0f, 13), new V(-41, 0.0f, 12), new V(-27, 0.0f, 15), new V(-15, 0.0f, 8),
        new V(7, 0.0f, 8), new V(24, 0.0f, 15), new V(37, 0.0f, 15), new V(59, 0.0f, 9),
        new V(-62, 0.0f, -12), new V(-42, 0.0f, -5), new V(-15, 0.0f, -8), new V(1, 0.0f, -6),
        new V(23, 0.0f, -5), new V(40, 0.0f, -6), new V(58, 0.0f, -8), new V(16, 0.0f, -29),
        new V(43, 0.0f, -27), new V(58, 0.0f, -38), new V(28, 0.0f, -51),
    };

    static readonly V[] Scav = {
        new V(-50, 0.0f, 42), new V(-21, 0.0f, 47), new V(7, 0.0f, 45), new V(35, 0.0f, 42),
        new V(54, 0.0f, 53), new V(-57, 0.0f, 19), new V(-31, 0.0f, 23), new V(-11, 0.0f, 16),
        new V(11, 0.0f, 28), new V(28, 0.0f, 26), new V(55, 0.0f, 20), new V(-61, 0.0f, 3),
        new V(-36, 0.0f, 3), new V(-3, 0.0f, 8), new V(14, 0.0f, 7), new V(36, 0.0f, 3),
        new V(52, 0.0f, -1), new V(-53, 0.0f, -27), new V(-19, 0.0f, -24), new V(3, 0.0f, -23),
        new V(26, 0.0f, -33), new V(56, 0.0f, -27), new V(39, 0.0f, -44), new V(5, 0.0f, -50),
        new V(-19, 4.2f, 34), new V(-15, 4.2f, 19), new V(-2, 4.2f, 15), new V(17, 4.2f, 15),
        new V(36, 4.2f, 11), new V(-30, 4.2f, -19), new V(-6, 4.2f, -23), new V(12, 4.2f, -4),
        new V(-15, -2.6f, 28), new V(-19, -2.6f, 5), new V(2, -2.6f, 9), new V(30, -2.6f, 11),
        new V(-38, -2.6f, -2), new V(-23, -2.6f, -16), new V(5, -2.6f, -17), new V(-10, -2.6f, 21),
    };

    // BotFollower calls GetSubPoint when joining a leader on a patrol route.
    // The game rebuilds this list from direct PatrolPoint children in Awake.
    static void AddPatrolPositions(Scene scene)
    {
        var anchors = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<PatrolPoint>(true))
            .Where(p => p.transform.parent && p.transform.parent.GetComponent<PatrolWay>()).ToArray();
        if (anchors.Length != 30) throw new InvalidOperationException($"Unexpected patrol anchors {anchors.Length}");
        int count = 0;
        var path = new NavMeshPath();
        foreach (var anchor in anchors)
        {
            V center = anchor.transform.position;
            if (!NavMesh.SamplePosition(center, out var from, 1.1f, NavMesh.AllAreas))
                throw new InvalidOperationException($"Patrol anchor off NavMesh {center}");
            anchor.subPoints = new System.Collections.Generic.List<PatrolPoint>();
            anchor.SubManual = true;
            foreach (float radius in new[]{1.7f, 2.5f, 3.4f, 1.2f})
            {
                for (int step = 0; step < 24 && anchor.subPoints.Count < 4; step++)
                {
                    V offset = Quaternion.Euler(0, step * 105f, 0) * V.forward * radius;
                    if (!NavMesh.SamplePosition(from.position + offset, out var h, .38f, NavMesh.AllAreas) ||
                        Mathf.Abs(h.position.y - from.position.y) > .3f ||
                        V.Distance(h.position, from.position) < 1f ||
                        anchor.subPoints.Any(p => V.Distance(p.transform.position, h.position) < 1.2f) ||
                        Physics.CheckCapsule(h.position + V.up*.48f, h.position + V.up*1.48f, .36f,
                            ~0, QueryTriggerInteraction.Ignore) ||
                        !NavMesh.CalculatePath(from.position, h.position, NavMesh.AllAreas, path) ||
                        path.status != NavMeshPathStatus.PathComplete) continue;
                    float length = 0;
                    var corners = path.corners;
                    for (int j = 1; j < corners.Length; j++) length += V.Distance(corners[j-1],corners[j]);
                    if (length > radius * 2f) continue;
                    var obj = new GameObject("SubPoint_" + (anchor.subPoints.Count + 1));
                    obj.transform.SetParent(anchor.transform, false);
                    obj.transform.position = h.position;
                    var follower = obj.AddComponent<PatrolPoint>();
                    follower._corePointId = anchor._corePointId;
                    follower.Id = 10000 + count++;
                    follower.PatrolWay = anchor.transform.parent.GetComponent<PatrolWay>();
                    anchor.subPoints.Add(follower);
                }
                if (anchor.subPoints.Count == 4) break;
            }
            if (anchor.subPoints.Count == 0)
                throw new InvalidOperationException($"No clear follower position at {center}");
            EditorUtility.SetDirty(anchor);
        }
        Debug.Log($"PASSAZH patrol anchors={anchors.Length} followerPositions={count}");
    }

    public static void Install(Scene scene)
    {
        var markers = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpawnPointMarker>(true)).ToArray();
        var entry = markers.Single(m => m._spawnPoint.Categories == ESpawnCategoryMask.Player);
        var existing = markers.Where(m => m.name.StartsWith("Passage_Scav_", StringComparison.Ordinal))
            .OrderBy(m => m.name, StringComparer.Ordinal).ToArray();
        if (existing.Length != 10 || markers.Length != 11 || Pmc.Length != 35 || Scav.Length != 40 ||
            !NavMesh.SamplePosition(entry.transform.position, out var target, 1f, NavMesh.AllAreas))
            throw new InvalidOperationException("Unexpected source spawn layout or player outside NavMesh");

        Physics.SyncTransforms();
        AddPatrolPositions(scene);
        var path = new NavMeshPath();
        var zone = existing[0].transform.parent;
        if (zone.name != "ZoneMain" || !zone.GetComponent<BotZone>())
            throw new InvalidOperationException("Missing ZoneMain");
        for (int i = 0; i < Scav.Length + Pmc.Length; i++)
        {
            bool pmc = i >= Scav.Length;
            int index = pmc ? i - Scav.Length : i;
            V seed = pmc ? Pmc[index] : Scav[index];
            string name = (pmc ? "Passage_PMC_" : "Passage_Scav_") + index.ToString("D2");
            if (!NavMesh.SamplePosition(seed, out var h, .4f, NavMesh.AllAreas) ||
                Mathf.Abs(h.position.y - seed.y) > .16f ||
                V.Distance(h.position, target.position) < (pmc ? 45f : 26f) ||
                Physics.CheckCapsule(h.position + V.up * .51f, h.position + V.up * 1.52f,
                    .42f, ~0, QueryTriggerInteraction.Ignore) ||
                !NavMesh.CalculatePath(h.position, target.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Obstructed or disconnected spawn {name} at {seed}");

            var marker = i < existing.Length ? existing[i] :
                UnityEngine.Object.Instantiate(existing[0], zone, false);
            marker.name = name;
            var point = marker._spawnPoint;
            if (i >= existing.Length)
                point.Id = $"36a8e3b2-a10e-4936-bd73-{i:D12}";
            point.Name = name;
            point.Position = h.position + V.up * .02f;
            point.Rotation = Quaternion.LookRotation(new V(-seed.x, 0, -seed.z));
            marker.transform.SetPositionAndRotation(point.Position, point.Rotation);
            point.Categories = pmc ? ESpawnCategoryMask.BotPmc : ESpawnCategoryMask.Bot;
            // The boss-wave scheduler checks Savage before SPT assigns a PMC faction.
            // BotPmc selects the squad starts. The Scav filter runs in PassazhBossFloors.
            point.Sides = pmc ? EPlayerSideMask.All : EPlayerSideMask.Savage;
            EditorUtility.SetDirty(marker);
        }
        Debug.Log($"PASSAZH starts pmc={Pmc.Length} scav={Scav.Length} player=1 reachable=75");
    }
}
