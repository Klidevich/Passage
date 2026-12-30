using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using TarkovSDK.Editor;

// Only the thirteen verified static placements. Other uses of the same model
// include replacements and searchable fixtures that own their own physics.
internal static class CaseworkSource501
{
    internal static int Expected(string slot, string name) => (slot, name) switch
    {
        ("V19_b:06_0370" or "V19_1:31_1035" or "V19_r:04_1628", "cupboard_metal_01") => 3,
        ("V19_a:08_1776" or "V19_a:08_1938" or "V19_a:08_1940", "Washing_machine_01") => 2,
        ("V19_b:20_0510" or "V19_1:38_1112" or "V19_2:24_1372", "Locker_ceaning_closed") => 1,
        ("V19_2:10_1222", "refrigerator_2door_metal") => 3,
        ("V19_1:10_0794" or "V19_1:34_1066" or "V19_1:37_1102", "oven_01_closed") => 2,
        _ => 0
    };

    internal readonly record struct Surface(int Sound, int Preset, int Hit, int Material,
        float Penetration, float Chance, float Ricochet, float Fragmentation, float DeviationChance, float Deviation);
    internal sealed record Part(string Name, int Layer, int Cooking, Matrix4x4 Matrix, GameMeshData Mesh, Surface Ballistics);

    static Surface ReadSurface(GameFiles files, GameSerializedFile file, GameSceneTree.Node node)
    {
        foreach (var (kind, id) in node.Components)
        {
            if (kind != 114 || !file.ScriptHeader(id, out _, out var enabled, out var script) || !enabled ||
                files.Script(file, script).Name != "EFT.Ballistics.BallisticCollider") continue;
            // 48982 BaseBallistic + BallisticCollider, after the MonoBehaviour header.
            return file.ReadScript(id, out _, (r, length) =>
            {
                if (length != 44) throw new InvalidDataException("Unrecognized BallisticCollider layout");
                int sound = r.I32(), preset = r.I32(), netId = r.I32(), hit = r.I32(), material = r.I32();
                if (netId != 0) throw new InvalidDataException("Networked collider is not static casework");
                return new Surface(sound, preset, hit, material, r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32());
            });
        }
        throw new InvalidDataException("Missing ballistic material on " + node.Name);
    }

    internal static Part[] Read(GameFiles files, GameSceneTree tree, GameSceneTree.Node root, int expected)
    {
        var parts = new List<Part>(expected);
        // Use exactly the same donor space as GameModelReader.Model. The live
        // placement applies its own rotation, scaling and pivot correction.
        var w = root.World;
        var scale = Matrix4x4.CreateScale(new Vector3(w.M11, w.M12, w.M13).Length(),
            new Vector3(w.M21, w.M22, w.M23).Length(), new Vector3(w.M31, w.M32, w.M33).Length());
        var matrices = new Dictionary<long, Matrix4x4>();
        foreach (var node in tree.Subtree(root))
        {
            if (!node.Active) continue;
            var matrix = scale;
            if (node != root)
            {
                if (!matrices.TryGetValue(node.Parent, out var parent)) continue;
                matrix = Matrix4x4.CreateScale(node.Scale) * Matrix4x4.CreateFromQuaternion(node.Rotation)
                    * Matrix4x4.CreateTranslation(node.Position) * parent;
            }
            matrices[node.Transform] = matrix;
            // Only high-poly / transparent ray targets. The map already has
            // walk blockers, so never import the donor's low-poly layer.
            if (node.Layer != 12 && node.Layer != 30) continue;
            foreach (var (kind, id) in node.Components)
            {
                if (kind != 64) continue;
                var collider = tree.File.Read(id);
                if (!collider.Bool("m_Enabled") || collider.Bool("m_IsTrigger")) continue;
                if (collider.Bool("m_Convex") || !collider.Ref("m_Material").IsNull)
                    throw new InvalidDataException("Unsupported collider shape or physics material");
                var mesh = GameModelReader.Mesh(files, tree.File, collider.Ref("m_Mesh"), out var error);
                if (mesh == null) throw new InvalidDataException("Missing collision mesh: " + error);
                parts.Add(new Part(node.Name, node.Layer, collider.Int("m_CookingOptions"), matrix, mesh,
                    ReadSurface(files, tree.File, node)));
            }
        }
        if (parts.Count != expected) throw new InvalidDataException($"Expected {expected} original meshes, got {parts.Count}");
        return parts.ToArray();
    }
}
