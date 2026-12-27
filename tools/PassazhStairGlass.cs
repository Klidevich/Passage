using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

internal static class PassazhStairGlass
{
    static Mesh Fit(Mesh source, Transform owner, bool upper)
    {
        var points = source.vertices;
        var faces = source.triangles;
        var outward = new Dictionary<V, V>();
        for (int i = 0; i < points.Length; i++)
            points[i] = owner.TransformPoint(points[i]);

        // Each chord has its own direction. Find the horizontal edges of
        // the upright broad faces, ignoring the 12 mm returns and caps.
        // Match by position so split normals and UV seams stay closed.
        for (int i = 0; i < faces.Length; i += 3)
        {
            for (int j = 0; j < 3; j++)
            {
                V a = points[faces[i+j]], b = points[faces[i+(j+1)%3]];
                V c = points[faces[i+(j+2)%3]];
                if (Mathf.Abs(a.y-b.y) > .001f || Mathf.Abs(a.y-c.y) < .3f) continue;
                V span = b-a;
                span.y = 0;
                if (span.sqrMagnitude < .04f*.04f) continue;
                outward[a] = -span.normalized;
                outward[b] = span.normalized;
            }
        }

        // Layout's lower two rows stop 40 mm short of the transoms.
        // Seat their heads 16 mm into the 80 mm rails. The next pane
        // starts 19 mm farther up, safely inside the same rail.
        float low = upper ? 5.793f : 1.4705f;
        float mid = upper ? 7.425f : 2.8625f;
        for (int i = 0; i < points.Length; i++)
        {
            V p = points[i];
            if (!outward.TryGetValue(p, out V side))
                throw new InvalidOperationException("Unexpected stair glazing profile " + source.name);
            if (Mathf.Abs(p.y-low) < .001f || Mathf.Abs(p.y-mid) < .001f)
                p.y += .056f;
            // Increase minimum seating from 6 to 10 mm on both jambs.
            points[i] = owner.InverseTransformPoint(p + side*.004f);
        }

        var result = UnityEngine.Object.Instantiate(source);
        result.name = source.name;
        result.vertices = points;
        result.RecalculateBounds();
        return result;
    }

    internal static void Install(GameObject[] roots)
    {
        int fitted = 0;
        foreach (var root in roots)
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh source = filter.sharedMesh;
            if (!source || !source.name.EndsWith("|stairglass", StringComparison.Ordinal)) continue;
            var key = source.name.Split('|');
            if (key.Length != 3 || key[0] != key[1] || key[0].Length != 4 ||
                key[0][1] != ':' || key[0][2] != 'Л' || key[0][3] < '1' || key[0][3] > '3' ||
                (key[0][0] != '1' && key[0][0] != '2')) continue;
            filter.sharedMesh = Fit(source, filter.transform, key[0][0] == '2');
            foreach (var hit in filter.GetComponents<MeshCollider>())
                if (hit.sharedMesh == source) hit.sharedMesh = filter.sharedMesh;
            fitted++;
        }
        if (fitted != 6) throw new InvalidOperationException("Expected six stair glazing meshes, found " + fitted);
    }
}
