using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using V = UnityEngine.Vector3;

internal static class PassazhNavigation
{
    static string Data => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Data"));

    // The scene stores the physical contacts, but set19 meshes are placed
    // from anchors63 at load time. Keep the two in register before baking.
    internal static void AlignFurniture(UnityEngine.SceneManagement.Scene scene)
    {
        var placements = File.ReadLines(Path.Combine(Data, "anchors63.tsv"))
            .Select(l => l.Split('\t')).Where(r => r.Length >= 12 && r[4] == "set19" &&
                r[3].StartsWith("V19_", StringComparison.Ordinal))
            .ToDictionary(r => r[3], StringComparer.Ordinal);
        int moved = 0;
        foreach (var c in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BoxCollider>())) {
            if (c.gameObject.layer != 0 || !c.enabled || c.isTrigger ||
                !c.name.StartsWith("V19_", StringComparison.Ordinal) ||
                !placements.TryGetValue(c.name.Split(' ')[0], out var row)) continue;
            float F(int i) => float.Parse(row[i], CultureInfo.InvariantCulture);
            V target = new V(F(5), F(6), F(7));
            if ((c.transform.position - target).sqrMagnitude <= .01f) continue;
            c.transform.position = target;
            moved++;
        }
        Debug.Log($"PASSAZH aligned contacts={moved}");
    }

    // Default also contains triggers and gameplay helpers. Only include the
    // standing V19 furniture. A step-height box plus the baker's voxel
    // tolerance is a low prop, not an obstruction at torso height.
    internal static bool Furniture(Collider c) => c.gameObject.layer == 0 &&
        c is BoxCollider && c.name.StartsWith("V19_", StringComparison.Ordinal) &&
        c.bounds.size.y >= .45f;

    internal static void AddFootprints(List<NavMeshBuildSource> sources)
    {
        int furniture = 0, contacts = 0;
        int blocked = NavMesh.GetAreaFromName("Not Walkable");
        if (blocked < 0) throw new InvalidDataException("Missing Not Walkable area");
        for (int i = 0; i < sources.Count; ++i) {
            var source = sources[i];
            if (!(source.component is Collider c) || !Furniture(c)) continue;
            source.area = blocked;
            // A corner can lose half a grid cell during rasterisation.
            if (source.shape == NavMeshBuildSourceShape.Box)
                source.size += new V(.08f, 0, .08f);
            sources[i] = source;
            furniture++;
        }
        foreach (var file in new[] { "scene-links.tsv", "anchors63.tsv" })
        foreach (var line in File.ReadLines(Path.Combine(Data, file))) {
            var row = line.Split('\t');
            if (row.Length < 12 || LocalLibrary.SupportSize104(row[3], V.one) == V.zero) continue;
            float F(int i) => float.Parse(row[i], CultureInfo.InvariantCulture);
            V size = LocalLibrary.SupportSize104(row[3], new V(F(9), F(11), F(10)));
            if (size.y <= .32f) continue;
            V center = new V(F(5), F(6) + size.y * .5f, F(7));
            sources.Add(new NavMeshBuildSource {
                shape = NavMeshBuildSourceShape.Box, area = blocked, size = size + new V(.08f, 0, .08f),
                transform = Matrix4x4.TRS(center, Quaternion.Euler(0, F(8), 0), V.one)
            });
            contacts++;
        }
        // These three collisions are built by the client. The leaf at the
        // post office is permanently on its stop, unlike interactive doors.
        void Segment(V a, V b, float height, float width) {
            sources.Add(new NavMeshBuildSource {
                shape = NavMeshBuildSourceShape.Box, area = blocked,
                size = new V(width, height, V.Distance(a, b) + .04f),
                transform = Matrix4x4.TRS((a + b) * .5f + V.up * (height * .5f),
                    Quaternion.LookRotation(b - a), V.one)
            });
        }
        var hinge = new V(35.477f, .043f, 4.833f);
        Segment(hinge, hinge + Quaternion.Euler(0, 112, 0) * V.right * 1.035f, 2, .10f);
        // Roof127 runs 5.13 and 2.4 meet walkable deck at their ends.
        Segment(new V(-22.384f, 8.9f, 2.391f), new V(-41.708f, 8.9f, .018f), .94f, .18f);
        Segment(new V(-7.17f, 8.9f, 17.83f), new V(1.985f, 8.9f, 17.83f), .94f, .18f);
        // A bot capsule cannot pass between Roof_Radio_02 and rail 3.1.
        // Keep the walk around the inboard side of the radio open.
        Segment(new V(41.55f, 8.9f, 17.44f), new V(43.55f, 8.9f, 17.44f), .9f, .86f);
        // The narrow strip between the wall and the lower L6 flight is a
        // dead end. An agent turning here runs into the side of the ramp.
        // Keep the entire landing, the slope and the floor above clear.
        Segment(new V(33.18f, -2.6f, 5.68f), new V(37.25f, -2.6f, 5.68f), .52f, 1.0f);
        // D119, corridor side of the east jamb. The .30 m bake was cutting
        // this corner with a .366 m character. Reserve turning clearance on
        // the approach only, leaving the threshold and physical frame intact.
        Segment(new V(18.015f, 4.2f, 12.675f), new V(18.54f, 4.2f, 12.675f), 2f, .36f);
        Debug.Log($"PASSAZH navigation props={furniture} localSupports={contacts}");
    }

    // Recorded approach pairs on either side of real obstructions. A
    // complete path alone is insufficient: a sealed lane can produce a
    // technically valid detour around the entire building.
    internal static void CheckRoutes()
    {
        var path = new NavMeshPath();
        void Check(string name, V a, V b, float limit)
        {
            if (!NavMesh.SamplePosition(a, out var from, .25f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(b, out var to, .25f, NavMesh.AllAreas))
                throw new InvalidDataException($"Missing approach at {name}");
            for (int side = 0; side < 2; side++) {
                if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidDataException($"Disconnected route at {name}");
                V[] corners = path.corners;
                if (name == "roof radio")
                    foreach (var corner in corners) {
                        if (corner.y < 8.6f || corner.y > 9.2f)
                            throw new InvalidDataException("Roof radio path changes floor");
                        Debug.Log($"PASSAZH radio corner {side} {corner}");
                    }
                float length = 0;
                for (int j = 1; j < corners.Length; ++j) length += V.Distance(corners[j-1], corners[j]);
                if (length > limit) throw new InvalidDataException($"Long detour at {name}: {length}");
                Debug.Log($"PASSAZH clearance {name} side={side} length={length:F2}");
                (from, to) = (to, from);
            }
        }
        Check("tyre yard", new V(63.72f, .05f, 34.28f), new V(63.72f, .05f, 37f), 5f);
        Check("boiler approach", new V(-59.32f, .05f, 48.24f), new V(-56.60f, .05f, 48.24f), 5f);
        Check("barrels", new V(36.93f, .05f, 45.72f), new V(40.83f, .05f, 45.72f), 7f);
        Check("showroom", new V(17.9614f, .057f, -13.1046f), new V(16.5092f, .057f, -12.155f), 5f);
        Check("trolley", new V(11.9307f, 4.25f, -2.6047f), new V(12.685f, 4.25f, -1.0292f), 5f);
        Check("L6 lower flight", new V(37.70f, -2.603f, 6.946f), new V(35.345f, -1.297f, 6.946f), 3.5f);
        Check("roof radio", new V(40f, 8.9f, 15.85f), new V(45f, 8.9f, 17.02f), 11f);
        Check("D119 diagonal", new V(18.888f, 4.25f, 12.0234f), new V(15.9734f, 4.25f, 15.0661f), 5.6f);
        Check("D119 threshold", new V(17.5f, 4.25f, 11.8f), new V(17.5f, 4.25f, 13.8f), 2.2f);
        if (NavMesh.SamplePosition(new V(42.53f, 8.9f, 17.37f), out _, .26f, NavMesh.AllAreas))
            throw new InvalidDataException("Roof radio gap still walkable");
        if (NavMesh.SamplePosition(new V(35.14f, -2.56f, 5.984f), out _, .35f, NavMesh.AllAreas))
            throw new InvalidDataException("Lower L6 side pocket is walkable again");
    }
}
