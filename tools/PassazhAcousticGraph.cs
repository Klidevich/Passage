using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Audio.SpatialSystem;
using Audio.SpatialSystem.Data;
using EFT.Interactive;
using TarkovSDK.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Spatial = TarkovSDK.Editor.TarkovSpatialAudio;
using PortalKind = Audio.SpatialSystem.BaseSpatialAudioPortal.PortalType;
using V = UnityEngine.Vector3;
using P = UnityEngine.Vector2;

// Run after the stair, service-yard and basement edits. All acoustic components and
// the bake are native EFT objects. There is no second listener or runtime scanner.
internal sealed class PassazhAcousticGraph
{
    const string Outside = "out";
    const int RouteLimit = 8;
    static byte[] verifiedBytes;
    readonly Dictionary<string, SpatialAudioRoom> rooms = new Dictionary<string, SpatialAudioRoom>();
    readonly Dictionary<string, P[]> outlines = new Dictionary<string, P[]>();
    readonly Dictionary<SpatialAudioPortal, string> expected = new Dictionary<SpatialAudioPortal, string>();
    readonly Dictionary<int, List<Door>> leaves = new Dictionary<int, List<Door>>();
    readonly Dictionary<Door, V> centres = new Dictionary<Door, V>();
    Transform roomRoot, portalRoot;
    int windows, stairs, tunnelEnds;

    static float F(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    static IEnumerable<string[]> Rows(string file) =>
        File.ReadLines(Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Data", file)))
            .Where(s => s.Length > 0 && s[0] != '#').Select(s => s.Split('\t'));

    static P[] Points(string[] row, int start)
    {
        if ((row.Length - start) % 2 != 0) throw new InvalidDataException(row[0]);
        return Enumerable.Range(0, (row.Length - start) / 2)
            .Select(i => new P(F(row[start + i * 2]), F(row[start + i * 2 + 1]))).ToArray();
    }

    // AudioRoomStorage tests BoxCollider.bounds, not the oriented box. An angled
    // trigger spanning a whole gallery would also claim the open courtyard.
    // Keep rectangular rooms exact. Tile only curved/diagonal plans in a common
    // 32 cm grid, merging identical spans along Z. No grid is kept in the raid.
    static List<Bounds> Cover(P[] poly, float bottom, float top)
    {
        float minX = poly.Min(p => p.x), maxX = poly.Max(p => p.x);
        float minZ = poly.Min(p => p.y), maxZ = poly.Max(p => p.y);
        Bounds Box(float x0, float z0, float x1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new V(x0, bottom, z0), new V(x1, top, z1));
            return b;
        }
        if (poly.Length == 4 && poly.All(p => (p.x == minX || p.x == maxX) &&
                                             (p.y == minZ || p.y == maxZ)))
            return new List<Bounds> { Box(minX, minZ, maxX, maxZ) };

        const float cell = .32f;
        var areas = new List<Bounds>();
        var spans = new Dictionary<(int, int), int>();
        var cuts = new List<float>();
        for (int j = Mathf.FloorToInt(minZ / cell); j < Mathf.CeilToInt(maxZ / cell); ++j)
        {
            float z = (j + .5f) * cell;
            cuts.Clear();
            for (int i = 0; i < poly.Length; ++i)
            {
                P a = poly[i], b = poly[(i + 1) % poly.Length];
                if ((a.y > z) != (b.y > z)) cuts.Add(a.x + (z - a.y) * (b.x - a.x) / (b.y - a.y));
            }
            cuts.Sort();
            for (int i = 0; i < cuts.Count; i += 2)
            {
                int l = Mathf.RoundToInt(cuts[i] / cell), r = Mathf.RoundToInt(cuts[i + 1] / cell);
                if (l >= r) continue;
                if (spans.TryGetValue((l, r), out int n) && Mathf.Abs(areas[n].max.z - j * cell) < .001f)
                    areas[n] = Box(l * cell, areas[n].min.z, r * cell, (j + 1) * cell);
                else
                {
                    spans[(l, r)] = areas.Count;
                    areas.Add(Box(l * cell, j * cell, r * cell, (j + 1) * cell));
                }
            }
        }
        return areas;
    }

    void Room(string id, P[] poly)
    {
        // Split stacked storeys inside their deck, including the raised food preparation floor.
        float y0, y1;
        switch (id[0])
        {
            case 'b': y0 = -2.72f; y1 = -.08f; break;
            case '1': y0 = -.08f; y1 = 4.12f; break;
            case '2': y0 = 4.12f; y1 = 8.82f; break;
            case 'r': y0 = 8.82f; y1 = 11.88f; break;
            case 'a': y0 = -.08f; y1 = 4.08f; break;
            default: throw new InvalidDataException(id);
        }
        outlines.Add(id, poly);
        var areas = Cover(poly, y0, y1);
        if (areas.Count == 0) throw new InvalidDataException("Empty audio room " + id);
        var type = id.Contains("Л") ? EAudioRoomTypeMask.IndoorStairs : EAudioRoomTypeMask.IndoorGeneric;
        rooms.Add(id, Spatial.CreateRoom(roomRoot, "Passazh " + id, areas, false, type));
    }

    void Join(string id, string a, string b, V point, Quaternion rotation, float width, float height, Door door = null)
    {
        if (a == b || width <= .1f || height <= .1f) throw new InvalidDataException("Bad audio opening " + id);
        var portal = Spatial.CreatePortal(portalRoot, id, point, rotation, new P(width, height),
            door ? PortalKind.Opening : PortalKind.Static, rooms[a], rooms[b]);
        if (door)
        {
            portal.DoorID = door.Id;
            expected.Add(portal, door.Id);
        }
    }

    // A portal is in the plane of the frame even when its leaf starts swung
    // through 90 degrees. The SDK binds by nearest renderer centre (<2 m).
    void Leaf(string id, string a, string b, V centre, Quaternion q, Door door)
    {
        Transform tr = door.transform.Find("HighPoly");
        var panel = tr.GetComponent<BoxCollider>();
        float width = Mathf.Max(tr.TransformVector(V.right * panel.size.x).magnitude,
                                tr.TransformVector(V.forward * panel.size.z).magnitude);
        float height = tr.TransformVector(V.up * panel.size.y).magnitude;
        V along = q * V.right;
        float hinge = V.Dot(door.transform.position - centre, along);
        V target = centre + along * (hinge - Mathf.Sign(hinge) * width * .5f);
        target.y = tr.TransformPoint(panel.center).y;
        // On wide service gates the trim can lie closer to the pivot than to
        // the centreline. Use the smallest adjustment necessary for LinkOpening.
        V at = target;
        for (int i = 0; i <= 20; ++i)
        {
            at = V.Lerp(target, centres[door], i / 20f);
            float d = V.Distance(at, centres[door]);
            if (d < 1.97f && centres.All(c => c.Key == door || V.Distance(at, c.Value) > d + .01f)) break;
            if (i == 20) throw new InvalidDataException("Ambiguous acoustic leaf " + door.Id);
        }
        Join(id + " " + door.Id, a, b, at, q, width, height, door);
    }

    void Openings(Scene scene)
    {
        foreach (var door in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Door>()))
        {
            if (string.IsNullOrEmpty(door.Id) || !door.Id.StartsWith("passazh_", StringComparison.Ordinal)) continue;
            int id = int.Parse(door.Id.Split('_')[2], CultureInfo.InvariantCulture);
            if (id == 170 || id == 171) continue;
            if (!leaves.TryGetValue(id, out var group)) leaves.Add(id, group = new List<Door>());
            group.Add(door);
            centres.Add(door, Spatial.DoorCenter(door));
        }
        foreach (string[] row in Rows("acousticLinks.tsv"))
        {
            string key = row[0];
            var p = new V(F(row[3]), F(row[4]), F(row[5]));
            var q = Quaternion.Euler(0, F(row[6]), 0);
            if (key[0] == 'Д' && leaves.TryGetValue(int.Parse(key.Substring(1)), out var doors))
            {
                foreach (var door in doors.OrderBy(x => x.Id, StringComparer.Ordinal))
                    Leaf(key, row[1], row[2], p, q, door);
            }
            else
            {
                if (key.StartsWith("ОК", StringComparison.Ordinal)) ++windows;
                Join(key, row[1], row[2], p, q, F(row[7]), F(row[8]));
            }
        }
        if (expected.Count != 130 || expected.Values.Distinct().Count() != centres.Count || windows != 25)
            throw new InvalidDataException($"Passazh acoustic openings: {expected.Count} doors, {windows} open lights");
    }

    // The upper slab's four internal corners locate the real opening, after
    // PassazhStairs.MoveWell has repositioned the three public stair flights.
    void Stairs(Scene scene)
    {
        foreach (var f in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)))
        {
            if (!f.sharedMesh) continue;
            var key = f.sharedMesh.name.Split('|');
            if (key.Length != 3 || key[0] != key[1] || key[2] != "floor" || !key[0].Contains(":Л")) continue;
            string upper = key[0];
            if (upper[0] == 'b') continue;
            string lower = (upper[0] == 'r' ? "2" : upper[0] == '2' ? "1" : "b") + upper.Substring(1);
            var poly = outlines[upper];
            var vertices = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
            float top = vertices.Max(v => v.y);
            var corners = new List<V>();
            foreach (V v in vertices)
            {
                if (v.y < top - .003f || corners.Any(p => (v - p).sqrMagnitude < .0001f)) continue;
                var xz = new P(v.x, v.z);
                bool inside = true;
                for (int i = 0; i < poly.Length; ++i)
                {
                    P a = poly[i], edge = poly[(i + 1) % poly.Length] - a;
                    float t = Mathf.Clamp01(P.Dot(xz - a, edge) / Mathf.Max(.000001f, edge.sqrMagnitude));
                    if ((xz - a - edge * t).sqrMagnitude < .01f) { inside = false; break; }
                }
                if (inside) corners.Add(v);
            }
            if (corners.Count != 4) throw new InvalidDataException($"Stair {upper} has {corners.Count} inner corners");
            V center = corners.Aggregate(V.zero, (sum, p) => sum + p) * .25f;
            V[] sides = corners.Skip(1).Select(c => c - corners[0]).OrderBy(v => v.sqrMagnitude).ToArray();
            Join("Well " + upper, lower, upper, center, Quaternion.LookRotation(V.up, sides[1]),
                sides[0].magnitude, sides[1].magnitude);
            ++stairs;
        }
        if (stairs != 17) throw new InvalidDataException("Passazh stair apertures " + stairs);
    }

    void Tunnels()
    {
        foreach (string[] row in Rows("subways.tsv"))
        {
            string id = "b:" + row[0];
            P[] path = Points(row, 3);
            int last = path.Length - 1;
            var poly = new P[path.Length * 2];
            // Use the same miter and half-span as PassazhTunnels.Build.
            for (int i = 0; i <= last; ++i)
            {
                P left = (path[Math.Max(i, 1)] - path[Math.Max(i - 1, 0)]).normalized;
                P right = (path[Math.Min(i + 1, last)] - path[Math.Min(i, last - 1)]).normalized;
                P axis = (left + right) * (1.21f / (1 + P.Dot(left, right)));
                P side = new P(-axis.y, axis.x);
                poly[i] = path[i] + side;
                poly[poly.Length - 1 - i] = path[i] - side;
            }
            Room(id, poly);
            void Mouth(int i, int j, string from)
            {
                P d = path[j] - path[i];
                Join(id + " from " + from, "b:" + from, id, new V(path[i].x, -1.51f, path[i].y),
                    Quaternion.LookRotation(new V(d.x, 0, d.y)), 1.78f, 2.18f);
                ++tunnelEnds;
            }
            Mouth(0, 1, row[1]);
            Mouth(last, last - 1, row[2]);
        }
    }

    // The SDK's depth-first search can exhaust its per-pair budget inside
    // a single gallery. Grow fronts by door count instead. Keeping each
    // room's first arrival guarantees the shortest hop path survives.
    sealed class Route
    {
        public SpatialAudioRoom room;
        public Route previous;
        public BaseSpatialAudioPortal via;
        public V point;
        public float travelled;
        public int depth;
        public bool outside;
        public float Cost => travelled + (room.Outdoor ? 0f : V.Distance(point, room._bounds.center));
        public bool Visits(SpatialAudioRoom r)
        {
            for (var p = this; p != null; p = p.previous) if (p.room == r) return true;
            return false;
        }
        public short[] IDs()
        {
            var ids = new short[depth];
            for (var p = this; p.via; p = p.previous) ids[p.depth - 1] = p.via._iD;
            return ids;
        }
    }

    static Dictionary<SpatialAudioRoom, List<Route>> Search(SpatialAudioRoom first)
    {
        // Once outdoors, never re-enter this same connected building. In
        // particular a basement sound must not skip floors via the sky.
        var interior = new HashSet<SpatialAudioRoom>();
        var queue = new Queue<SpatialAudioRoom>();
        if (!first.Outdoor) { queue.Enqueue(first); interior.Add(first); }
        while (queue.Count > 0)
            foreach (var c in queue.Dequeue().roomConnections)
                if (!c.connectedRoom.Outdoor && interior.Add(c.connectedRoom))
                    queue.Enqueue(c.connectedRoom);

        var arrived = new Dictionary<SpatialAudioRoom, List<Route>>();
        var wave = new List<Route> { new Route { room = first, point = first._bounds.center } };
        while (wave.Count > 0)
        {
            var next = new List<Route>();
            foreach (var path in wave)
            foreach (var c in path.room.roomConnections)
            {
                var to = c.connectedRoom;
                if (path.Visits(to) || (path.outside && interior.Contains(to))) continue;
                if (arrived.TryGetValue(to, out var existing) && existing.Count >= RouteLimit) continue;
                foreach (var p in c.connectingPortals)
                {
                    var q = Spatial.PortalCenter(p);
                    float step = path.room == first && first.Outdoor ? 0f : V.Distance(path.point, q);
                    next.Add(new Route {
                        previous = path, via = p, room = to, point = q,
                        depth = path.depth + 1, travelled = path.travelled + step,
                        outside = path.outside || to.Outdoor
                    });
                }
            }
            wave.Clear();
            foreach (var p in next.OrderBy(t => t.Cost).ThenBy(t => t.via._iD))
            {
                if (!arrived.TryGetValue(p.room, out var paths))
                    arrived.Add(p.room, paths = new List<Route>());
                if (paths.Count >= RouteLimit) continue;
                paths.Add(p);
                wave.Add(p);
            }
        }
        return arrived;
    }

    // Only the route search is bespoke. Keep the SDK writer authoritative for
    // pair ordering, packed route indices, capacities and bake-settings layout.
    // Its Route struct and Write method are internal implementation details in
    // this SDK revision. Fail on schema drift, never emit a guessed file format.
    sealed class NativeWriter
    {
        readonly MethodInfo write = typeof(TarkovAudioBake).GetMethod("Write", BindingFlags.Static | BindingFlags.NonPublic);
        readonly Type route = typeof(TarkovAudioBake).GetNestedType("Route", BindingFlags.NonPublic);
        readonly FieldInfo ids, distance;
        readonly Type pair, list;
        readonly IList pairs;
        public readonly TarkovAudioBake.Result Stats = new TarkovAudioBake.Result();
        public int Longest, IndoorOutdoor, ViaOutside, Direct;

        public NativeWriter()
        {
            ids = route?.GetField("Portals");
            distance = route?.GetField("Distance");
            if (ids?.FieldType != typeof(short[]) || distance?.FieldType != typeof(float) || write == null)
                throw new InvalidDataException("Incompatible TarkovAudioBake route schema");
            list = typeof(List<>).MakeGenericType(route);
            pair = typeof(ValueTuple<,,,>).MakeGenericType(typeof(uint), typeof(SpatialAudioRoom), typeof(SpatialAudioRoom), list);
            var pairList = typeof(List<>).MakeGenericType(pair);
            var args = write.GetParameters();
            if (args.Length != 4 || args[0].ParameterType != typeof(string) || args[1].ParameterType != pairList ||
                args[2].ParameterType != typeof(LocationBakeSettings) || args[3].ParameterType != typeof(TarkovAudioBake.Result))
                throw new InvalidDataException("Incompatible TarkovAudioBake.Write");
            pairs = (IList)Activator.CreateInstance(pairList);
        }

        public void Add(SpatialAudioRoom a, SpatialAudioRoom b, List<Route> routes)
        {
            bool exterior = a.Outdoor || b.Outdoor;
            bool viaOutside = !exterior && routes[0].outside;
            var items = (IList)Activator.CreateInstance(list);
            int total = 0;
            // Do not fill the alternative paths of a detached building with
            // every permutation of distant windows along the main facade.
            foreach (var p in routes.OrderBy(t => t.Cost).ThenBy(t => t.depth).Take(viaOutside ? 2 : RouteLimit))
            {
                object entry = Activator.CreateInstance(route);
                ids.SetValue(entry, p.IDs());
                distance.SetValue(entry, p.Cost);
                items.Add(entry);
                if (p.depth == 1) ++Direct;
                if (exterior) IndoorOutdoor = Math.Max(IndoorOutdoor, p.depth);
                else Longest = Math.Max(Longest, p.depth);
                total += p.depth;
            }
            if (viaOutside) ++ViaOutside;
            ++Stats.Pairs;
            Stats.Routes += items.Count;
            Stats.MaxRoutes = Math.Max(Stats.MaxRoutes, items.Count);
            Stats.MaxPortals = Math.Max(Stats.MaxPortals, total);
            pairs.Add(Activator.CreateInstance(pair, (uint)Stats.Pairs, a, b, items));
        }

        public void Save(string path, SpatialAudioLocationInfo info)
        {
            var s = info.bakeSettings;
            s.maxDepthIndoorToIndoor = Longest;
            s.maxDepthIndoorToOutdoor = IndoorOutdoor;
            write.Invoke(null, new object[] { path, pairs, s, Stats });
            info.roomsCount = (uint)Stats.Rooms;
            info.portalsCount = (uint)Stats.Portals;
            info.routesCount = (uint)Stats.Routes;
            info.roomPairsCount = (uint)Stats.Pairs;
            info.maxRoutesCount = (uint)Stats.MaxRoutes;
            info.maxRoutePortalsCount = (uint)Stats.MaxPortals;
            EditorUtility.SetDirty(info);
        }
    }

    void Bake(Scene scene, SpatialAudioSystem system)
    {
        string Prepare(bool force)
        {
            var report = new TarkovScenePreparer.Report();
            string path = Spatial.Prepare(scene, report, force);
            if (string.IsNullOrEmpty(path) || report.Errors.Count > 0)
                throw new InvalidDataException("Passazh spatial audio: " + string.Join(", ", report.Errors));
            foreach (var item in expected)
                if (item.Key.DoorID != item.Value)
                    throw new InvalidDataException($"Audio link {item.Value} resolved to {item.Key.DoorID}");
            return path;
        }

        // Let Prepare assign authoritative IDs, populate the cross-scene group,
        // reconcile door state, set bounds and validate the graph. Use only a
        // one-hop seed bake, replaced below before any assets are bundled.
        var info = system._locationInfo;
        info.bakeSettings.maxDepthIndoorToIndoor = info.bakeSettings.maxDepthIndoorToOutdoor = 1;
        string path = Prepare(true);
        var ordered = rooms.Values.OrderBy(r => r._iD).ToArray();
        var writer = new NativeWriter();
        var stats = writer.Stats;
        stats.Rooms = ordered.Length;
        stats.Portals = system.GetComponentsInChildren<BaseSpatialAudioPortal>().Length;
        if (stats.Rooms != 176 || stats.Portals != 273 || tunnelEnds != 12)
            throw new InvalidDataException($"Passazh audio census: {stats.Rooms}/{stats.Portals}/{tunnelEnds}");
        for (int i = 0; i < ordered.Length; ++i)
        {
            if (ordered[i]._iD != i + 1) throw new InvalidDataException("Non-contiguous acoustic room IDs");
            var routes = Search(ordered[i]);
            for (int j = i + 1; j < ordered.Length; ++j)
            {
                if (!routes.TryGetValue(ordered[j], out var choices))
                    throw new InvalidDataException($"Disconnected sound path {ordered[i].name} -> {ordered[j].name}");
                writer.Add(ordered[i], ordered[j], choices);
            }
        }
        if (writer.Direct != stats.Portals)
            throw new InvalidDataException($"Only {writer.Direct}/{stats.Portals} direct acoustic paths");
        writer.Save(path, info);
        var state = TarkovAudioBakeState.Load(scene);
        state.Routes = TarkovAudioBakeState.RoutesHash(system);
        // The builder reloads the scene before Prepare. Float round trips
        // in a portal rotation can change its hash without changing the map.
        // Freeze just this disposable SDK copy. Every Install starts with
        // an explicit force bake, even when reusing the working directory.
        state.RoutesOnBuild = TarkovAudioBakeState.RouteMode.Never;
        state.Save(scene);

        // TarkovScenePreparer runs this same non-forced preparation in the SDK
        // build. Prove that its cache key accepts our file and all route IDs.
        byte[] baked = File.ReadAllBytes(path);
        string checkedPath = Prepare(false);
        if (path != checkedPath || info.routesCount != stats.Routes ||
            !baked.SequenceEqual(File.ReadAllBytes(path)) || state.Routes != TarkovAudioBakeState.RoutesHash(system))
            throw new InvalidDataException("SDK replaced the verified Passazh sound routes");
        verifiedBytes = baked;
        Debug.Log($"PASSAZH ACOUSTICS rooms={stats.Rooms} areas={ordered.Sum(t => t.Areas.Count)} " +
            $"portals={stats.Portals} doors={expected.Count} stairs={stairs} windows={windows} tunnelEnds={tunnelEnds} " +
            $"outdoor={system.GetComponentsInChildren<BaseSpatialAudioPortal>().Count(p => p.ToOutdoor)} " +
            $"pairs={stats.Pairs} viaOutdoor={writer.ViaOutside} routes={stats.Routes} maxRoutes={stats.MaxRoutes} " +
            $"depth={writer.Longest}/{writer.IndoorOutdoor} bytes={baked.Length} verified=1");
    }

    public static void VerifyBake()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath,
            "../../bundles/maps/passazh_audio/passazh.audiobakedata"));
        if (verifiedBytes == null || !File.ReadAllBytes(path).SequenceEqual(verifiedBytes))
            throw new InvalidDataException("Shipped spatial audio differs from the verified room graph");
        Debug.Log($"PASSAZH ACOUSTICS shipped={verifiedBytes.Length} verified=1");
        verifiedBytes = null;
    }

    public static void Install(Scene scene)
    {
        var system = Spatial.Find(scene);
        if (!system || !system._locationInfo) throw new InvalidDataException("Missing Passazh spatial audio system");
        var graph = new PassazhAcousticGraph { roomRoot = Spatial.Rooms(system), portalRoot = Spatial.Portals(system) };
        var original = system.GetComponentsInChildren<SpatialAudioRoom>(true);
        var outdoor = original.Single(Spatial.IsOutdoor);
        foreach (var p in system.GetComponentsInChildren<BaseSpatialAudioPortal>(true))
            UnityEngine.Object.DestroyImmediate(p.gameObject);
        foreach (var room in original)
            if (room != outdoor) UnityEngine.Object.DestroyImmediate(room.gameObject);
        outdoor.roomConnections.Clear();
        EditorUtility.SetDirty(outdoor);
        graph.rooms.Add(Outside, outdoor);
        foreach (string[] row in Rows("rooms130.tsv").Concat(Rows("acousticRooms.tsv")))
            graph.Room(row[0], Points(row, 1));
        graph.Tunnels();
        graph.Stairs(scene);
        graph.Openings(scene);
        graph.Bake(scene, system);
    }
}
