using System;
using System.Collections.Generic;
using System.Linq;
using EFT.Ballistics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

internal static class PassazhContacts
{
    const string MeshFile = "Assets/Maps/passazh/ContactGeometry.asset";
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

    internal static Mesh Save(Mesh mesh)
    {
        if (AssetDatabase.LoadMainAssetAtPath(MeshFile))
            AssetDatabase.AddObjectToAsset(mesh, MeshFile);
        else AssetDatabase.CreateAsset(mesh, MeshFile);
        return mesh;
    }

    // Only the top and the vertical skirts of each slab were collidable.
    // Copy the actual triangulated footprint to the underside. This retains
    // shafts, courtyards, angled walls and the existing ballistic material.
    static void CloseSlab(MeshCollider hit)
    {
        var src = hit.sharedMesh;
        var points = src.vertices;
        var tris = src.triangles;
        var solid = new List<V>(points);
        var closed = new List<int>(tris);
        var tr = hit.transform;
        var offset = tr.InverseTransformVector(V.down * .16f);
        for (int i = 0; i < tris.Length; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            V normal = V.Cross(points[b] - points[a], points[c] - points[a]).normalized;
            if (tr.TransformDirection(normal).y < .999f) continue;
            // The cross hall's ramps and upper landing already have an underside.
            if (src.name == "1:02|1:02|floor" && tr.TransformPoint(points[a]).y > .01f) continue;
            closed.Add(solid.Count);
            closed.Add(solid.Count + 1);
            closed.Add(solid.Count + 2);
            solid.Add(points[c] + offset);
            solid.Add(points[b] + offset);
            solid.Add(points[a] + offset);
        }
        if (closed.Count == tris.Length) throw new InvalidOperationException("No slab top " + src.name);
        hit.sharedMesh = Save(new Mesh {
            name = src.name + " solid", indexFormat = src.indexFormat,
            vertices = solid.ToArray(), triangles = closed.ToArray()
        });
    }

    static void Steel(GameObject obj)
    {
        obj.layer = LayerMask.NameToLayer("Terrain");
        var material = obj.AddComponent<BallisticCollider>();
        material._typeOfMaterial = MaterialType.MetalThin;
        material.SurfaceSound = BaseBallistic.ESurfaceSound.MetalThin;
    }

    static void SteelBox(Transform parent, string name, V center, V size, Quaternion rotation)
    {
        var obj = new GameObject(name);
        obj.transform.SetPositionAndRotation(center, rotation);
        obj.transform.SetParent(parent, true);
        obj.AddComponent<BoxCollider>().size = size;
        Steel(obj);
    }

    static void FitServiceVehicle(Transform root,bool van)
    {
        var body=root.GetComponentsInChildren<BoxCollider>().OrderByDescending(c=>c.size.x).ToArray();
        if(body.Length!=2 || body[0].bounds.size.x<5.9f)throw new InvalidOperationException("Unexpected vehicle "+root.name);
        V pivot=body[0].bounds.center;pivot.y=0f;
        foreach(var old in body)old.enabled=false;
        var rotation=Quaternion.Euler(0,180f,0);
        if(van){
            SteelBox(root,"UAZ chassis",pivot+V.up*.65f,new V(4.53f,1.04f,1.86f),rotation);
            SteelBox(root,"UAZ cargo",pivot+V.up*1.6f,new V(4.22f,.86f,1.76f),rotation);
        }else{
            SteelBox(root,"Ford chassis",pivot+V.up*.51f,new V(4.21f,.79f,1.74f),rotation);
            SteelBox(root,"Ford cabin",pivot+new V(-.42f,1.17f,0),new V(2.42f,.53f,1.51f),rotation);
        }
    }

    // The local +X end of the open Gazelle includes the swung door. The
    // bumper ends at 0.389 of the 6.2 m envelope behind the placement pivot.
    static void OpenVan(Transform root)
    {
        var body = root.GetComponentsInChildren<BoxCollider>().OrderByDescending(c => c.size.x).ToArray();
        if (body.Length != 2 || body[0].bounds.size.x < 5.9f)
            throw new InvalidOperationException("Unexpected van " + root.name);
        V pivot = body[0].bounds.center;
        pivot.y = 0;
        var rot = Quaternion.Euler(0, 180, 0);
        // Keep the front bumper fixed. Do not box in the space behind the left door.
        var lower = body[0];
        V size = lower.size;
        float cut = lower.bounds.size.x * .5f - 2.405f;
        size.x -= cut / Mathf.Abs(lower.transform.lossyScale.x);
        lower.size = size;
        lower.center += lower.transform.InverseTransformVector(rot * (V.left * (.5f * cut)));
        V hinge = new V(2.34f, 1.35f, .819f), edge = new V(3.075f, 1.35f, .408f);
        SteelBox(root, "Open rear door", pivot + rot * ((hinge + edge) * .5f),
            new V((edge - hinge).magnitude, 1.57f, .061f), rot * Quaternion.FromToRotation(V.right, edge - hinge));
    }

    // The former press placeholder had a low, wide collider. The actual
    // scale consists of a foot plate, a column, and a raised round dial.
    static void ScaleBody(MeshFilter placeholder, BoxCollider anchor)
    {
        placeholder.GetComponent<MeshCollider>().enabled = false;
        anchor.enabled = false;
        var bounds = placeholder.GetComponent<Renderer>().bounds;
        V origin = new V(bounds.center.x, bounds.min.y, bounds.center.z);
        bool rotated = placeholder.sharedMesh.name.StartsWith("a:16-");
        V dims = rotated ? new V(1.2371f, 1.6376f, .6942f) : new V(1.39f, 1.84f, .78f);
        var rot = Quaternion.Euler(0, rotated ? 270 : 0, 0);
        void Part(string name, V center, V size) => SteelBox(placeholder.transform.parent, name,
            origin + rot * V.Scale(center, dims), V.Scale(size, dims), rot);
        Part("Platform", new V(-.01f, .04f, 0), new V(.96f, .08f, .96f));
        Part("Column", new V(.374f, .336f, 0), new V(.162f, .57f, .80f));
        Part("Dial", new V(.369f, .809f, 0), new V(.166f, .374f, .80f));
    }

    // Each missing carton left two crossed strips and a vertical label.
    // Match all three boxes as a group. Keep the adjacent loose papers
    // and the original vertex layout used by the printed sheets at the bar.
    static int Paper(MeshFilter f)
    {
        var m = f.sharedMesh;
        if (m.subMeshCount != 1 || m.vertexCount % 36 != 0) return 0;
        V[] v = m.vertices;
        var boxes = new Bounds[v.Length / 36];
        for (int i = 0; i < v.Length; i++) {
            V p = f.transform.TransformPoint(v[i]);
            if (i % 36 == 0) boxes[i / 36] = new Bounds(p, V.zero);
            else boxes[i / 36].Encapsulate(p);
        }
        var omit = new HashSet<int>();
        for (int i = 0; i + 2 < boxes.Length; i++) {
            Bounds a = boxes[i], b = boxes[i + 1], label = boxes[i + 2];
            if (Mathf.Abs(a.size.y - .003f) > .0001f || Mathf.Abs(b.size.y - .003f) > .0001f ||
                Mathf.Abs(label.size.y - .070f) > .0001f ||
                a.center.y - label.center.y < .08f || a.center.y - label.center.y > .19f ||
                (a.center - b.center).sqrMagnitude > .00001f ||
                (label.center - a.center).sqrMagnitude > .08f) continue;
            omit.Add(i); omit.Add(i + 1); omit.Add(i + 2);
        }
        if (omit.Count == 0) return 0;
        var copy = UnityEngine.Object.Instantiate(m);
        copy.name = m.name;
        copy.triangles = m.triangles.Where(i => !omit.Contains(i / 36)).ToArray();
        f.sharedMesh = Save(copy);
        return omit.Count / 3;
    }

    // The strand ran beyond the concrete plinth at the height of its top.
    // End the free tail at the last full ring still supported by the plinth.
    static void Cable(MeshFilter f)
    {
        var src = f.sharedMesh;
        var vertices = src.vertices;
        var tri = src.triangles;
        var keep = new List<int>();
        for (int j = 0; j < tri.Length; j += 3) {
            V center = (vertices[tri[j]] + vertices[tri[j + 1]] + vertices[tri[j + 2]]) / 3;
            if (f.transform.TransformPoint(center).z < -12.45f) continue;
            keep.AddRange(new[] {tri[j], tri[j + 1], tri[j + 2]});
        }
        if (keep.Count == 0 || keep.Count == tri.Length) throw new InvalidOperationException("Cable changed");
        var copy = UnityEngine.Object.Instantiate(src);
        copy.name = src.name;
        copy.triangles = keep.ToArray();
        f.sharedMesh = Save(copy);
    }

    // The old machines were replaced, but their buttons and vent slats
    // are in separate, spatially batched meshes. Remove only faces in the
    // narrow control strips of disabled 1.58 x 0.96 m machine placeholders.
    static int Controls(Transform[] objects)
    {
        var strips = new List<Bounds>();
        foreach (var t in objects) {
            if (!t.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || f.sharedMesh.vertexCount != 1116 ||
                !f.sharedMesh.name.EndsWith("|part") || !t.TryGetComponent<MeshRenderer>(out var r) || r.enabled)
                continue;
            Bounds b = r.bounds;
            bool along = b.size.x > b.size.z;
            if (Mathf.Abs(Mathf.Max(b.size.x, b.size.z) - 1.58f) > .001f ||
                Mathf.Abs(Mathf.Min(b.size.x, b.size.z) - .96f) > .001f) continue;
            V side = along ? V.forward : V.right;
            V center = new V(b.center.x, b.min.y + .68f, b.center.z);
            V size = along ? new V(.365f, .72f, .10f) : new V(.10f, .72f, .365f);
            strips.Add(new Bounds(center + .528f * side, size));
            strips.Add(new Bounds(center - .528f * side, size));
        }
        int panels = 0;
        foreach (var t in objects) {
            if (!t.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
            var m = f.sharedMesh;
            if (!(m.name.StartsWith("13_iron_") || m.name.StartsWith("13_green_") ||
                  m.name.StartsWith("13_rust_") || m.name.StartsWith("13_zinc_"))) continue;
            V[] pts = m.vertices.Select(t.TransformPoint).ToArray();
            int[] tri = m.triangles;
            var keep = new List<int>();
            for (int j = 0; j < tri.Length; j += 3) {
                int a = tri[j], b = tri[j+1], c = tri[j+2];
                if (strips.Exists(s => s.Contains(pts[a]) && s.Contains(pts[b]) && s.Contains(pts[c]))) continue;
                keep.Add(a); keep.Add(b); keep.Add(c);
            }
            if (keep.Count == tri.Length) continue;
            if (m.name.StartsWith("13_iron_")) panels += (tri.Length - keep.Count) / 36;
            if (keep.Count == 0) {
                t.GetComponent<Renderer>().enabled = false;
                continue;
            }
            var clean = UnityEngine.Object.Instantiate(m);
            clean.name = m.name;
            clean.triangles = keep.ToArray();
            f.sharedMesh = Save(clean);
        }
        return panels;
    }

    // The local-library renderer uses a bottom-centre pivot and normalized
    // dimensions. Bake from the same rows so physics and AI see that footprint.
    static void RoomFurniture130()
    {
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../Data/anchors63.tsv"));
        var group = new GameObject("Passazh room equipment").transform;
        int bases = 0, props = 0, marked = 0;
        var ids = new HashSet<string>();
        foreach (var line in System.IO.File.ReadLines(path))
        {
            var row = line.Split('\t');
            if (row.Length < 4) continue;
            bool supper = row[3] == "Watch_0";
            bool rack = row[3] == "Watch_33" || row[3] == "P105_b:11-01";
            bool book = row[3] == "Watch_13";
            if (!supper && !rack && !book && !row[3].StartsWith("R130_", StringComparison.Ordinal)) continue;
            if (row.Length != 16 || !ids.Add(row[3])) throw new InvalidOperationException(line);
            if (!rack && !book && (row[14] == "wall130" || row[14] == "low130")) continue;
            if (row[14] == "surface130")
            {
                if (!ids.Contains(row[15])) throw new InvalidOperationException("Missing support " + row[3]);
                props++;
                continue;
            }
            float N(int index) => float.Parse(row[index], System.Globalization.CultureInfo.InvariantCulture);
            V pivot = new V(N(5), N(6), N(7));
            var yaw = Quaternion.Euler(0, N(8), 0);
            float w = N(9), d = N(10), h = N(11);
            if (book ? (row[2] != "notebook" || w < .18f || d < .12f || h < .02f)
                     : (w < .15f || d < .14f || h < .15f)) throw new InvalidOperationException(line);
            var obj = new GameObject(row[3]) {layer = LayerMask.NameToLayer("Terrain")};
            obj.transform.SetParent(group, false);
            obj.transform.SetPositionAndRotation(pivot, yaw);
            var hit = obj.AddComponent<BallisticCollider>();
            if (row[2] == "barrel_plastic1")
            {
                hit._typeOfMaterial = MaterialType.Plastic;
                hit.SurfaceSound = BaseBallistic.ESurfaceSound.Plastic;
            }
            else if (book || row[14] == "wood130")
            {
                hit._typeOfMaterial = MaterialType.WoodThin;
                hit.SurfaceSound = BaseBallistic.ESurfaceSound.Wood;
            }
            else
            {
                hit._typeOfMaterial = MaterialType.MetalThin;
                hit.SurfaceSound = BaseBallistic.ESurfaceSound.MetalThin;
            }
            void Box(float x, float y, float z, float sx, float sy, float sz)
            {
                var box = obj.AddComponent<BoxCollider>();
                box.center = new V(x, y, z);
                box.size = new V(sx, sy, sz);
            }
            if (book)
            {
                // E1 lands on the notebook cover, 2 mm above the table at the binding.
                Box(0, (h-.002f)/2, 0, w, h+.002f, d);
                marked++;
                continue;
            }
            if (supper)
            {
                // Watch_0 has a 22 mm top. Leave the space below the table open.
                Box(0, h-.011f, 0, w-.02f, .022f, d-.02f);
                marked++;
                continue;
            }
            if (rack)
            {
                // Both racks use the same fitted 1.64 m model. Heights are the
                // actual six shelf tops, measured from the foot of the uprights.
                if (row[2] != "shelf_store_small_01" || Mathf.Abs(h-1.64f) > .001f)
                    throw new InvalidOperationException("Unexpected marked room shelf " + row[3]);
                foreach (float top in new[] { .2499f, .4822f, .7139f, .9456f, 1.1774f, 1.4092f })
                    Box(0, top-.0042f, .0035f, w-.008f, .0084f, .331f);
                for (int i = -1; i <= 1; i+=2)
                    for (int j = -1; j <= 1; j+=2)
                    {
                        float post = j > 0 ? h : 1.417f;
                        Box(i*(w/2-.014f), post/2, j*(d/2-.0195f), .028f, post, .039f);
                    }
                marked++;
                continue;
            }
            bool table = row[2].StartsWith("Table_",StringComparison.Ordinal) || row[2]=="Office_Wood_Table_01" ||
                row[2]=="Metal_table_01" || row[2]=="Coffee_table_02";
            if (PassazhFeedback.Drum(obj, row[2], new V(w,h,d)))
            {
                bases++;
                continue;
            }
            if (table)
            {
                Box(0, h-.04f, 0, w-.024f, .08f, d-.024f);
                for (int i = -1; i <= 1; i+=2)
                    for (int j = -1; j <= 1; j+=2)
                        Box(i*(w/2-.078f), (h-.08f)/2, j*(d/2-.075f), .061f, h-.08f, .061f);
            }
            else
            {
                var trim = Mathf.Min(.035f, .055f*Mathf.Min(w,d));
                Box(0,h/2,0,w-trim*2,h,d-trim*2);
            }
            bases++;
        }
        if (marked != 4) throw new InvalidOperationException("Missing marked room furniture");
        Debug.Log($"PASSAZH ROOMS total={ids.Count-marked} contacts={bases} supported={props}");
    }

    static void OpenMarkedCrate(Scene scene)
    {
        // PassazhFeedback replaces the old solid proxy with one stock box.
        // Keep its plastic surface material and pose, but support loot inside.
        var stock = scene.GetRootGameObjects().Single(r => r.name == "Stock collision");
        var crate = stock.transform.Find("Stock V19_b:11_0413");
        if (!crate || !crate.TryGetComponent<BoxCollider>(out var bottom))
            throw new InvalidOperationException("Missing marked room crate");
        V size = bottom.size;
        const float floor = .052f, rim = .036f;
        bottom.center = V.up*(floor*.5f);
        bottom.size = new V(size.x, floor, size.z);
        for (int sign = -1; sign <= 1; sign+=2)
        {
            var end = crate.gameObject.AddComponent<BoxCollider>();
            end.center = new V(sign*(size.x-rim)*.5f, (size.y+floor)*.5f, 0);
            end.size = new V(rim, size.y-floor, size.z);
            var side = crate.gameObject.AddComponent<BoxCollider>();
            side.center = new V(0, (size.y+floor)*.5f, sign*(size.z-rim)*.5f);
            side.size = new V(size.x-2*rim, size.y-floor, rim);
        }
    }

    static void Navigation()
    {
        var bounds = new Bounds(new V(0, 4, 0), new V(150, 24, 150));
        Physics.SyncTransforms();
        var sources = new List<NavMeshBuildSource>();
        var mask = LayerMask.GetMask("Terrain", "LowPolyCollider", "DoorLowPolyCollider");
        UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(item => {
            var c = item.component as Collider;
            if (!c || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy ||
                c.GetComponentInParent<EFT.Interactive.Door>()) return true;
            if ((mask & (1 << c.gameObject.layer)) == 0 && !PassazhNavigation.Furniture(c)) return true;
            var path = PathOf(c.transform);
            // Preserve the original bake exclusions for moving doors and two narrow decorative jambs.
            return path.Contains("/Д170 ") || path.Contains("/Д171 ") ||
                (c.name == "door" && (path.Contains("/Д098 ") || path.Contains("/Д156 ")));
        });
        PassazhNavigation.AddFootprints(sources);
        var settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = .30f;
        settings.agentHeight = 1.77f;
        settings.agentSlope = 46;
        settings.agentClimb = .32f;
        settings.minRegionArea = 1.5f;
        settings.overrideVoxelSize = true;
        // Keep the stair grid. Tile seams also affect the cost of long
        // queries across the yard when several opened leaves are carved.
        settings.voxelSize = .1025f;
        settings.overrideTileSize = true;
        settings.tileSize = 404;
        var baked = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, V.zero, Quaternion.identity);
        if (!baked) throw new InvalidOperationException("Navigation bake failed");
        const string file = "Assets/Maps/passazh/Navigation128.asset";
        var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(file);
        if (!old) throw new InvalidOperationException("Missing navigation asset");
        NavMesh.RemoveAllNavMeshData();
        baked.name = old.name;
        EditorUtility.CopySerialized(baked, old);
        EditorUtility.SetDirty(old);
        NavMesh.AddNavMeshData(old);
        PassazhNavigation.CheckRoutes();
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(new V(37, .05f, 4.4f), new V(41, .05f, 4.4f), 1, path) ||
            path.status != NavMeshPathStatus.PathComplete || !path.corners.Any(v => v.z < 3.75f))
            throw new InvalidOperationException("Bad path around the post office cart");
    }

    public static void Apply(Scene scene)
    {
        if (AssetDatabase.LoadMainAssetAtPath(MeshFile))
            throw new InvalidOperationException("Use a fresh build copy of the scene.");
        var objects = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        int covers = 0, vans = 0, scales = 0, clutter = 0, cartons = 0, cables = 0;
        var decks = new List<MeshCollider>();
        var weights = objects.Where(t => t.name.EndsWith(" · Old_Mechanical_Weigh"))
            .Select(t => t.GetComponent<BoxCollider>()).Where(c => c).ToArray();
        foreach (var t in objects) {
            if (t.name.EndsWith("Bag_cement_01") && t.TryGetComponent<BoxCollider>(out var bag)) {
                var size = bag.size;
                float height = .145f / Mathf.Abs(t.lossyScale.y);
                bag.center += V.up * ((height - size.y) * .5f);
                bag.size = new V(size.x, height, size.z);
            }
            if(t.name=="Contact s:09-01 service" || t.name=="Contact s:09-03 service"){
                FitServiceVehicle(t,t.name=="Contact s:09-01 service"); vans++;
            }
            if (t.name == "Contact s:09-02 service") {
                OpenVan(t); vans++;
            }
            if (t.name == "V19_s:02_0012 · trolley_util" || t.name == "V19_s:02_0014 · cardboard_box") {
                if (!t.TryGetComponent<BoxCollider>(out var c) || !c.enabled) throw new InvalidOperationException(t.name);
                t.gameObject.layer = LayerMask.NameToLayer("LowPolyCollider");
                clutter++;
            }
            if (!t.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
            string key = f.sharedMesh.name;
            // RoomFurniture130 replaces the old four-tier proxy with six decks.
            if (key == "b:11-01|b:11|part") f.GetComponent<MeshCollider>().enabled = false;
            if (key == "a:04-04|a:04|part" || key == "a:17-02|a:17|part" || key == "a:17-03|a:17|part") {
                // Low sacks replacing tall placeholder blocks.
                var old = f.GetComponent<MeshCollider>();
                var shape = UnityEngine.Object.Instantiate(old.sharedMesh);
                var v = shape.vertices;
                for (int i = 0; i < v.Length; i++) {
                    var world = t.TransformPoint(v[i]);
                    world.y *= .18f / .56f;
                    v[i] = t.InverseTransformPoint(world);
                }
                shape.vertices = v;
                shape.RecalculateBounds();
                old.sharedMesh = Save(shape);
            }
            if ((key.EndsWith("|floor") || key.EndsWith("|cap")) &&
                t.TryGetComponent<MeshCollider>(out var slab) && slab.enabled) {
                decks.Add(slab);
            }
            // The individual posts and rails belong to these meshes. Their
            // combined bounds would block the whole market and several exits.
            if (key == "site-fence|s:00|line" || (key.StartsWith("s:14-") && key.EndsWith("|s:14|top")) ||
                key == "s:15-04|s:15|part" || key == "s:15-04|s:15|top") {
                t.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                Steel(t.gameObject);
                covers++;
            }
            if (key == "s:10-11|s:10|part" || key == "1:06-01|1:06|part" || key == "a:16-01|a:16|part") {
                var center = f.GetComponent<Renderer>().bounds.center;
                ScaleBody(f, weights.Single(c => c.enabled && (c.bounds.center - center).sqrMagnitude < 1));
                scales++;
            }
            // YardCargo123 replaces the ten complete dispatch cartons as a set.
            if (key.EndsWith("|paper08") && key!="s:11|s:11|paper08") cartons += Paper(f);
            if (key == "47trim|Площадка связиста|cast") { Cable(f); cables++; }
        }
        int panels = Controls(objects);
        Debug.Log($"PASSAZH CONTROL PANELS removed={panels}");
        int slabs = decks.Count;
        Debug.Log($"PASSAZH CONTACTS slabs={slabs} covers={covers} vans={vans} scales={scales} clutter={clutter} cartons={cartons} cables={cables}");
        if (slabs != 234 || covers != 19 || vans != 3 || scales != 3 || clutter != 2 || cartons != 98 || cables != 1 || panels != 18)
            throw new InvalidOperationException("Unexpected scene geometry");
        PassazhFeedback.Apply(objects);
        OpenMarkedCrate(scene);
        PassazhBreach.Build(scene);
        PassazhYard.Install(scene);
        PassazhEquipment.Install(scene);
        RoomFurniture130();
        PassazhTunnels.Build(scene);
        PassazhNavigation.AlignFurniture(scene);
        PassazhLootSupports.Install(scene);
        Navigation();
        PassazhTunnels.Check();
        PassazhBreach.Check();
        PassazhYard.Check();
        // The extra downward triangles only affect physics, not walkable surfaces.
        foreach (var slab in decks) CloseSlab(slab);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
