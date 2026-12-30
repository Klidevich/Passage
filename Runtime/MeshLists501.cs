using System.Collections.Generic;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

// Keep the scene builders in managed code. Copy each completed channel once into Unity.
internal static class MeshLists501
{
    internal static void SetVertices(this Mesh m, List<Vector3> v) => m.vertices = v.ToArray();
    internal static void SetNormals(this Mesh m, List<Vector3> v) => m.normals = v.ToArray();
    internal static void SetColors(this Mesh m, List<Color> v) => m.colors = v.ToArray();
    internal static void SetColors(this Mesh m, List<Color32> v) => m.colors32 = v.ToArray();
    internal static void SetUVs(this Mesh m, int channel, List<Vector2> v)
    {
        if (channel == 0) m.uv = v.ToArray();
        else if (channel == 1) m.uv2 = v.ToArray();
        else throw new System.ArgumentOutOfRangeException(nameof(channel));
    }
    internal static void SetUVs(this Mesh m, int channel, List<Vector4> v) =>
        m.SetUVs(channel, (Il2CppStructArray<Vector4>)v.ToArray());
    internal static void SetTriangles(this Mesh m, List<int> v, int submesh, bool bounds = true) =>
        m.SetTriangles((Il2CppStructArray<int>)v.ToArray(), submesh, bounds, 0);
}
