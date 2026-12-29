using System;
using System.Linq;
using System.IO;
using System.Globalization;
using EFT;
using EFT.Game.Spawning;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

internal static class PassazhSpawns
{
    // Each group contains alternative starts. The actual ingress remains Main
    // because eligibility for all four extractions is keyed by that string.
    sealed class Start
    {
        public readonly string Role, Area, Landmark, Id;
        public readonly int Slot;
        public readonly V Seed;
        public readonly float Yaw;

        public Start(string row)
        {
            var a = row.Split('\t');
            if (a.Length != 10) throw new InvalidOperationException("Bad spawn row: " + row);
            Role = a[0];
            Area = a[1];
            Slot = int.Parse(a[2], CultureInfo.InvariantCulture);
            Landmark = a[3];
            Seed = new V(Number(a[5]), Number(a[6]), Number(a[7]));
            Yaw = Number(a[8]);
            Id = Guid.Parse(a[9]).ToString();
        }

        static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }

    static V Resolve(Start s, V entry, NavMeshPath path)
    {
        if (!NavMesh.SamplePosition(s.Seed, out var h, .4f, NavMesh.AllAreas) ||
            Mathf.Abs(h.position.y - s.Seed.y) > .16f ||
            Physics.CheckCapsule(h.position + V.up * .51f, h.position + V.up * 1.52f,
                                 .42f, ~0, QueryTriggerInteraction.Ignore) ||
            !NavMesh.CalculatePath(h.position, entry, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException($"Obstructed or disconnected {s.Role} {s.Id} at {s.Seed}");
        return h.position;
    }

    static V SpawnFeet(V ground) => ground + V.up * .02f;

    static void SetStart(SpawnPointMarker marker, Start s, V ground, string name)
    {
        marker.name = name;
        var point = marker._spawnPoint;
        point.Id = s.Id;
        point.Name = name;
        point.Position = SpawnFeet(ground);
        point.Rotation = Quaternion.Euler(0, s.Yaw, 0);
        marker.transform.SetPositionAndRotation(point.Position, point.Rotation);
        EditorUtility.SetDirty(marker);
    }

    // Test the standing and lowered sightlines in both directions. Movable
    // leaves, windows and rails do not count as permanent separation.
    static readonly RaycastHit[] Hits = new RaycastHit[80];
    static bool Shielded(V a, V b, int mask)
    {
        var d = b - a;
        int count = Physics.RaycastNonAlloc(a, d.normalized, Hits, d.magnitude, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; ++i)
        {
            var c = Hits[i].collider;
            if (c.GetComponentInParent<EFT.Interactive.Door>()) continue;
            var name = c.name.ToLowerInvariant();
            if (name.Contains("glass") || name.Contains("window") || name.Contains("rail") ||
                name.Contains("fence") || name.Contains("окн") || name.Contains("стекл")) continue;
            return true;
        }
        return false;
    }

    static bool Screened(V bot, V player, int mask)
    {
        V a = bot + V.up * 1.63f, b = player + V.up * 1.63f;
        var side = V.Cross(player - bot, V.up).normalized * .32f;
        // A sill can hide the eyes yet expose the crown of the head.
        return Shielded(a, b, mask) && Shielded(a, player + V.up * 1.77f, mask) &&
               Shielded(a - V.up * .45f, b, mask) &&
               Shielded(a, b - V.up * .45f, mask) &&
               Shielded(a + side, b, mask) && Shielded(a - side, b, mask) &&
               Shielded(a, b + side, mask) && Shielded(a, b - side, mask);
    }

    // EFT duplicates a squad leader's anchor. Mirror SeparatePartner here so
    // a safe leader cannot give a companion a view around a corner.
    static void CheckPartners(V spawn, System.Collections.Generic.List<V> starts, int solid, string name)
    {
        bool any = false;
        foreach (float radius in new[] {2f, 1.35f, 2.7f})
        for (int angle = 0; angle < 360; angle += 5)
        {
            V target = spawn + Quaternion.Euler(0, angle, 0) * V.forward * radius;
            if (!NavMesh.SamplePosition(target, out var hit, .30f, NavMesh.AllAreas) ||
                Mathf.Abs(hit.position.y - spawn.y) > .2f ||
                NavMesh.Raycast(spawn, hit.position, out _, NavMesh.AllAreas) ||
                Physics.CheckCapsule(hit.position + V.up * .5f, hit.position + V.up * 1.52f,
                                     .4f, ~0, QueryTriggerInteraction.Ignore)) continue;
            any = true;
            V partner = SpawnFeet(hit.position);
            foreach (V start in starts)
                if (!Screened(partner, start, solid))
                    throw new InvalidOperationException($"Exposed partner at {name}, angle {angle}, radius {radius}, player {start}");
        }
        if (!any) throw new InvalidOperationException($"No room for partner at {name}");
    }

    // The underground spawns share ZoneMain with the yard. Keep the existing
    // six routes in their original order, including their point ids.
    static void AddBasementWays(BotZone zone, V entry)
    {
        if (zone.PatrolWays == null || zone.PatrolWays.Length != 6 ||
            zone.PatrolWays.Any(w => !w || w.Points.Count != 5))
            throw new InvalidOperationException("Unexpected source patrol layout");
        var ways = zone.PatrolWays.ToList();
        var parent = ways[0].transform.parent;
        var path = new NavMeshPath();
        int nextId = 100;
        V At(float x, float z) => new V(x, -2.57f, z);
        V ClearPoint(V seed)
        {
            for (int ring = 0; ring <= 4; ring++)
            for (int i = 0; i < (ring == 0 ? 1 : 16); i++)
            {
                var test = seed + Quaternion.Euler(0, i * 112.5f, 0) * V.forward * (.32f * ring);
                if (!NavMesh.SamplePosition(test, out var h, .25f, NavMesh.AllAreas) ||
                    Mathf.Abs(h.position.y - seed.y) > .15f ||
                    Physics.CheckCapsule(h.position + V.up * .48f, h.position + V.up * 1.48f,
                        .4f, ~0, QueryTriggerInteraction.Ignore) ||
                    !NavMesh.CalculatePath(h.position, entry, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                return h.position;
            }
            throw new InvalidOperationException($"No clear basement patrol point near {seed}");
        }
        void CheckLeg(V from, V to, string name)
        {
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Disconnected patrol leg {name} {from} -> {to}");
            var corners = path.corners;
            float length = 0;
            for (int i = 1; i < corners.Length; i++)
                length += V.Distance(corners[i-1], corners[i]);
            if (corners.Length < 2 || corners.Any(c => c.y > -2.1f || c.y < -2.95f) ||
                length > V.Distance(from, to) * 2f + 3f)
                throw new InvalidOperationException($"Patrol detour {name} {from} -> {to} length={length}");
        }
        void Add(string name, params V[] seeds)
        {
            var obj = new GameObject("Route128_Basement_" + name);
            obj.transform.SetParent(parent, false);
            var way = obj.AddComponent<PatrolWay>();
            way.PatrolType = PatrolType.patrolling;
            way._maxPersons = 2;
            way.CoefSubPoints = 1f;
            foreach (V seed in seeds)
            {
                var node = new GameObject("PatrolPoint_" + way.Points.Count);
                node.transform.SetParent(obj.transform, false);
                node.transform.position = ClearPoint(seed);
                var point = node.AddComponent<PatrolPoint>();
                point.Id = nextId++;
                point._corePointId = ways[0].Points[0]._corePointId;
                point.PatrolWay = way;
                point.CanUseByBoss = false;
                way.Points.Add(point);
            }
            for (int i = 0; i < way.Points.Count; i++)
            {
                V from = way.Points[i].transform.position;
                V to = way.Points[(i+1) % way.Points.Count].transform.position;
                CheckLeg(from, to, name);
                CheckLeg(to, from, name);
            }
            ways.Add(way);
            Debug.Log($"PASSAZH basement patrol {name} anchors={way.Points.Count} both directions");
        }
        Add("Heat", At(-32,56.5f), At(-15,55), At(-15,41), At(-15,30), At(-15,18));
        Add("Stores", At(-6,11.5f), At(6,11.5f), At(17,11.5f), At(28,11.5f), At(41,11.5f));
        Add("West", At(-45,-4.8f), At(-36,-1), At(-21,5), At(-15,7), At(-12,2));
        Add("Sauna", At(-18,1), At(-25,-22.6f), At(-20,-24), At(-5.9f,-22.4f), At(5,-18));
        zone.PatrolWays = ways.ToArray();
        EditorUtility.SetDirty(zone);
    }

    static void AddPatrolPositions(Scene scene, V playerEntry)
    {
        var anchors = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<PatrolPoint>(true))
            .Where(p => p.transform.parent && p.transform.parent.GetComponent<PatrolWay>()).ToArray();
        if (anchors.Length != 50) throw new InvalidOperationException($"Unexpected patrol anchors {anchors.Length}");
        int count = 0;
        var path = new NavMeshPath();
        foreach (var anchor in anchors)
        {
            string key = anchor.transform.parent.name + "/" + anchor.name;
            if (key == "Route128_West/PatrolPoint_2") {
                // Move the leader clear of the end of the park bench.
                var target = anchor.transform.position + V.right * .25f;
                if (!NavMesh.SamplePosition(target, out var clear, .16f, NavMesh.AllAreas))
                    throw new InvalidOperationException("West patrol cannot clear the bench");
                anchor.transform.position = clear.position;
            }
            V center = anchor.transform.position;
            if (!NavMesh.SamplePosition(center, out var from, 1.1f, NavMesh.AllAreas))
                throw new InvalidOperationException($"Patrol anchor off NavMesh {center}");
            if (!NavMesh.CalculatePath(from.position, playerEntry, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Incomplete patrol route to entry at {key}");
            anchor.subPoints = new System.Collections.Generic.List<PatrolPoint>();
            anchor.SubManual = true;
            foreach (float radius in new[]{1.7f, 2.5f, 3.4f, 1.2f})
            {
                for (int step = 0; step < 24 && anchor.subPoints.Count < 4; step++)
                {
                    V offset = Quaternion.Euler(0, step * 105f, 0) * V.forward * radius;
                    if (radius == 1.7f) {
                        // Keep the squad clear of both leaf positions of D186,
                        // the tyre pile, and the other end of the west bench.
                        if (key == "Route128_Laundry/PatrolPoint_1" && step == 0)
                            offset = new V(1.2f, 0, 1.2f);
                        if (key == "Route128_Garage/PatrolPoint_2" && step == 1)
                            offset += new V(.177f, 0, .177f);
                        // The south-west corner gives intermittent partial
                        // paths across the yard when nearby doors are open.
                        if (key == "Route128_Garage/PatrolPoint_2" && step == 2)
                            offset = new V(.65f, 0, -1.6f);
                        if (key == "Route128_West/PatrolPoint_2" && step == 3)
                            offset = new V(-69.288f - from.position.x, 0, -27.774f - from.position.z);
                    }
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
                    if (!NavMesh.CalculatePath(h.position, playerEntry, NavMesh.AllAreas, path) ||
                        path.status != NavMeshPathStatus.PathComplete) continue;
                    var obj = new GameObject("SubPoint_" + (anchor.subPoints.Count + 1));
                    obj.transform.SetParent(anchor.transform, false);
                    obj.transform.position = h.position;
                    var follower = obj.AddComponent<PatrolPoint>();
                    follower._corePointId = anchor._corePointId;
                follower.CanUseByBoss = anchor.CanUseByBoss;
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
        var data = File.ReadAllLines(Path.Combine(Application.dataPath, "Editor", "starts.tsv"))
            .Skip(1).Where(row => row.Length > 0).Select(row => new Start(row)).ToArray();
        var players = data.Where(s => s.Role == "Player").GroupBy(s => s.Area).ToArray();
        var bots = data.Where(s => s.Role == "Bot").OrderBy(s => s.Slot)
            .Concat(data.Where(s => s.Role == "BotPmc").OrderBy(s => s.Slot)).ToArray();
        if (existing.Length != 10 || markers.Length != 11 || data.Length != 105 ||
            players.Length != 6 || players.Any(group => group.Count() != 5) ||
            bots.Length != 75 || bots.Count(s => s.Role == "Bot") != 40 ||
            data.Select(s => s.Id).Distinct().Count() != data.Length ||
            !NavMesh.SamplePosition(entry.transform.position, out var target, 1f, NavMesh.AllAreas))
            throw new InvalidOperationException("Unexpected source spawn layout or player outside NavMesh");
        Physics.SyncTransforms();
        var path = new NavMeshPath();
        var zone = existing[0].transform.parent;
        if (zone.name != "ZoneMain" || !zone.GetComponent<BotZone>())
            throw new InvalidOperationException("Missing ZoneMain");
        AddBasementWays(zone.GetComponent<BotZone>(), target.position);
        AddPatrolPositions(scene, target.position);

        var parent = entry.transform.parent;
        var starts = new System.Collections.Generic.List<V>();
        foreach (var group in players)
        {
            string label = $"PMCspawn_Passage_Area_{group.Key}_{group.First().Landmark}";
            var root = new GameObject(label + " Group").transform;
            if (parent) root.SetParent(parent, false);
            else SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            foreach (var s in group)
            {
                var marker = starts.Count == 0 ? entry : UnityEngine.Object.Instantiate(entry, root, false);
                marker.transform.SetParent(root, true);
                V ground = Resolve(s, target.position, path);
                SetStart(marker, s, ground, $"{label} ({s.Slot})");
                starts.Add(SpawnFeet(ground));
            }
        }

        int solid = LayerMask.GetMask("Terrain", "LowPolyCollider");
        for (int i = 0; i < bots.Length; i++)
        {
            var s = bots[i];
            bool pmc = s.Role == "BotPmc";
            string name = (pmc ? "Passage_PMC_" : "Passage_Scav_") + s.Slot.ToString("D2") + "_" + s.Landmark;
            V ground = Resolve(s, target.position, path);
            V feet = SpawnFeet(ground);
            foreach (var player in starts)
                if (V.Distance(feet, player) < (pmc ? 35f : 26f) || !Screened(feet, player, solid))
                    throw new InvalidOperationException($"Unsafe spawn {name} at {ground} for {player}");
            if (pmc) CheckPartners(feet, starts, solid, name);
            var marker = i < existing.Length ? existing[i] :
                UnityEngine.Object.Instantiate(existing[0], zone, false);
            SetStart(marker, s, ground, name);
            marker._spawnPoint.Categories = pmc ? ESpawnCategoryMask.BotPmc : ESpawnCategoryMask.Bot;
            marker._spawnPoint.Sides = pmc ? EPlayerSideMask.All : EPlayerSideMask.Savage;
        }
        Debug.Log($"PASSAZH starts pmc=35 scav=40 player={starts.Count} groups={players.Length} screened={starts.Count * bots.Length}");
    }
}
