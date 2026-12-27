using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace TarkovSDK.Editor
{
    public sealed partial class GameSceneTree
    {
        // Older client data may have a different hierarchy. Keep the full
        // SDK path available for that level and retain the caller's name checks.
        internal static GameSceneTree ForPlacement(GameFiles files, int level, IEnumerable<long> transforms)
        {
            try { return ReadTransforms(files, level, transforms); }
            catch (Exception ex) when (ex is InvalidDataException || ex is ArgumentException ||
                                       ex is KeyNotFoundException || ex is EndOfStreamException)
            {
                PassageClimate.Log.LogWarning($"Passazh level {level} using full tree ({ex.GetType().Name})");
                return GameSceneCache.Get(files, level);
            }
        }

        // For GameModelReader.Model(files, tree, root, size) only. No siblings or
        // ancestor nodes are published. Use Read for general map indexing.
        public static GameSceneTree ReadTransforms(GameFiles files, int level, IEnumerable<long> transforms)
        {
            var file = files.Get("level" + level);
            if (file == null) return null;
            var tree = new GameSceneTree { File = file };
            foreach (long id in transforms)
            {
                if (tree.Nodes.ContainsKey(id)) continue;
                if (file.Info(id)?.ClassId != 4 || tree.AddSubtree(files, id, 0) == null)
                    throw new InvalidDataException("Expected a Transform: " + id);
            }

            // Overlapping selections must share the final Node instances. Populate
            // Roots only after AddSubtree has finished inserting all descendants.
            foreach (var node in tree.Nodes.Values)
            {
                if (file.Info(node.Transform)?.ClassId != 4)
                    throw new InvalidDataException("Unsupported Transform: " + node.Transform);
                foreach (long id in node.Children)
                    if (!tree.Nodes.TryGetValue(id, out var child) || child.Parent != node.Transform)
                        throw new InvalidDataException("Incomplete Transform hierarchy: " + id);
                if (!tree.Nodes.ContainsKey(node.Parent)) tree.Roots.Add(node);
            }

            var worlds = new Dictionary<long, Matrix4x4>();
            Matrix4x4 Ancestor(long id, int depth)
            {
                // Read() skips RectTransform and breaks the chain at absent parents.
                if (id == 0 || file.Info(id)?.ClassId != 4) return Matrix4x4.Identity;
                if (worlds.TryGetValue(id, out var cached)) return cached;
                if (depth > 256) throw new InvalidDataException("Unexpected Transform depth: " + id);
                var t = file.Read(id, "m_Father", "m_LocalScale", "m_LocalRotation", "m_LocalPosition");
                if (t == null) throw new InvalidDataException("Missing Transform: " + id);
                var parent = Ancestor(t.Ref("m_Father").PathId, depth + 1);
                // Keep exactly the same order and grouping as SetWorld.
                var world = Matrix4x4.CreateScale(V3(t.Floats("m_LocalScale"))) *
                            Matrix4x4.CreateFromQuaternion(Q(t.Floats("m_LocalRotation"))) *
                            Matrix4x4.CreateTranslation(V3(t.Floats("m_LocalPosition"))) * parent;
                worlds.Add(id, world);
                return world;
            }

            if (tree.Nodes.Count != 0 && tree.Roots.Count == 0)
                throw new InvalidDataException("No subtree roots");
            foreach (var root in tree.Roots)
                tree.SetWorld(root, Ancestor(root.Parent, 0));
            return tree;
        }
    }
}
