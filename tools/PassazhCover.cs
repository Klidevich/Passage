using System;
using System.Collections.Generic;
using System.Linq;
using EFT.Ballistics;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

// Keep the rendered corridor and the navigation bake intact. Only partition the
// existing physics faces below the lintels alongside D126, never add end caps.
internal static class PassazhCover
{
    const string Key = "2:01|2:01|wall";
    const float Eps = .001f;

    sealed class Part
    {
        public readonly List<V> Points = new List<V>();
        public double Area;

        public void Add(V a, V b, V c)
        {
            float area = V.Cross(b - a, c - a).magnitude * .5f;
            if (area == 0f) return;
            Points.Add(a);
            Points.Add(b);
            Points.Add(c);
            Area += area;
        }

        public Mesh Save(string name, V pivot)
        {
            if (Points.Count == 0) throw new InvalidOperationException("Empty wall " + name);
            var mesh = new Mesh { name = name };
            mesh.vertices = Points.Select(p => p - pivot).ToArray();
            mesh.triangles = Enumerable.Range(0, Points.Count).ToArray();
            mesh.RecalculateBounds();
            return PassazhContacts.Save(mesh);
        }
    }

    // Work in the corridor's own space. Evaluate a shared edge in the same
    // direction for both halves, including along the original face diagonal.
    static List<V> Clip(List<V> polygon, float x, bool left)
    {
        var result = new List<V>();
        if (polygon.Count == 0) return result;
        V a = polygon[polygon.Count - 1];
        foreach (var b in polygon) {
            if ((a.x < x && b.x > x) || (a.x > x && b.x < x)) {
                V lo = a.x < b.x ? a : b, hi = a.x < b.x ? b : a;
                var point = V.Lerp(lo, hi, (x - lo.x) / (hi.x - lo.x));
                point.x = x;
                result.Add(point);
            }
            if (left ? b.x <= x : b.x >= x) result.Add(b);
            a = b;
        }
        return result;
    }

    static void AddFaces(Part part, List<V> polygon)
    {
        for (int i = 1; i + 1 < polygon.Count; i++)
            part.Add(polygon[0], polygon[i], polygon[i + 1]);
    }

    static void InstallPart(MeshCollider source, BallisticCollider material, Part part, string id)
    {
        var bounds = new Bounds(part.Points[0], V.zero);
        foreach (var p in part.Points) bounds.Encapsulate(p);
        V size = bounds.size;
        if (size.x < 1.6f || size.x > 2f || Mathf.Abs(size.y - 2.2f) > Eps || size.z > .11f)
            throw new InvalidOperationException("Unexpected D126 extent " + id + " " + size);
        V pivot = bounds.center;
        pivot.y = bounds.min.y;
        var obj = new GameObject("D126_" + id) { layer = source.gameObject.layer };
        obj.transform.SetParent(source.transform, false);
        obj.transform.localPosition = pivot;
        GameObjectUtility.SetStaticEditorFlags(obj, GameObjectUtility.GetStaticEditorFlags(source.gameObject));
        var hit = obj.AddComponent<MeshCollider>();
        EditorUtility.CopySerialized(source, hit);
        hit.sharedMesh = part.Save(obj.name, pivot);
        EditorUtility.CopySerialized(material, obj.AddComponent<BallisticCollider>());
    }

    internal static void Install(Scene scene)
    {
        var source = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true))
            .Single(c => c.sharedMesh && c.sharedMesh.name == Key);
        var material = source.GetComponent<BallisticCollider>();
        var mesh = source.sharedMesh;
        var origin = source.transform.position;
        if (!source.enabled || source.isTrigger || source.convex || !material ||
            source.transform.rotation != Quaternion.identity || source.transform.lossyScale != V.one ||
            (origin - new V(12f, 4.2f, 11.5f)).magnitude > Eps)
            throw new InvalidOperationException("Unexpected corridor collider at D126");

        var vertices = mesh.vertices;
        var indices = mesh.triangles;
        var rest = new Part();
        var parts = Enumerable.Range(0, 6).Select(_ => new Part()).ToArray();
        int[] counts = new int[3];
        double originalArea = 0;
        for (int i = 0; i < indices.Length; i += 3) {
            V a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
            originalArea += V.Cross(b - a, c - a).magnitude * .5f;
            var bounds = new Bounds(a, V.zero);
            bounds.Encapsulate(b);
            bounds.Encapsulate(c);
            V lo = bounds.min + origin, hi = bounds.max + origin;
            bool lower = hi.y <= 6.4f + Eps;
            bool south = lower && lo.z >= 10.2f - Eps && hi.z <= 10.31f;
            bool north = lower && lo.z >= 12.69f && hi.z <= 12.8f + Eps;
            if (south && lo.x >= 6.625f - Eps && hi.x <= 12.8f + Eps) {
                counts[0]++;
                var tri = new List<V> { a, b, c };
                AddFaces(rest, Clip(tri, 11f - origin.x, true));
                AddFaces(parts[0], Clip(tri, 11f - origin.x, false));
            } else if (south && lo.x >= 15.2f - Eps && hi.x <= 18.875f + Eps) {
                counts[1]++;
                var tri = new List<V> { a, b, c };
                AddFaces(parts[1], Clip(tri, 17f - origin.x, true));
                AddFaces(parts[2], Clip(tri, 17f - origin.x, false));
            } else if (north && lo.x >= 11.625f - Eps && hi.x <= 16.875f + Eps) {
                counts[2]++;
                var tri = new List<V> { a, b, c };
                var tail = Clip(tri, 13.375f - origin.x, false);
                AddFaces(parts[3], Clip(tri, 13.375f - origin.x, true));
                AddFaces(parts[4], Clip(tail, 15.125f - origin.x, true));
                AddFaces(parts[5], Clip(tail, 15.125f - origin.x, false));
            } else rest.Add(a, b, c);
        }
        double delta = Math.Abs(originalArea - rest.Area - parts.Sum(p => p.Area));
        if (counts.Any(n => n != 12) || delta > .0001)
            throw new InvalidOperationException($"D126 changed, faces={string.Join(",", counts)} area delta={delta}");
        for (int i = 0; i < parts.Length; ++i)
            InstallPart(source, material, parts[i], (i + 1).ToString("00"));
        source.sharedMesh = rest.Save(Key, V.zero);
        Debug.Log($"PASSAZH D126 sections={parts.Length} faces={counts.Sum()} areaDelta={delta:R}");
    }
}
