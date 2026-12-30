using System;
using System.IO;
using System.Linq;
using EFT.Ballistics;
using PassagePreview;
using TarkovSDK.Editor;
using UnityEngine;

internal static partial class LocalLibrary
{
    sealed partial class LocalSet09
    {
        sealed record CaseworkMesh(CaseworkSource501.Part Source, Mesh Shape);

        // These targets supplement the existing movement blockers. No change
        // to the map's Default boxes, triggers, visual meshes or loot bindings.
        void AttachCasework(GameFiles files, GameSceneTree tree, GameSceneTree.Node source,
            GameObject host, string[] row, ref CaseworkMesh[] shared)
        {
            int expected = CaseworkSource501.Expected(row[3], row[2]);
            if (expected == 0) return;
            GameObject targets = null;
            try
            {
                var pose = host.transform.Find("pose");
                if (!pose) throw new InvalidDataException("Missing visual pose");
                // Shared for the matching placement group, released with LocalSet09.
                shared ??= CaseworkSource501.Read(files, tree, source, expected)
                    .Select(p => new CaseworkMesh(p, Temp(RuntimeMesh.CreateMesh(p.Mesh)))).ToArray();
                targets = Node("Casework501", pose);
                targets.SetActive(false);
                foreach (var (part, shape) in shared)
                {
                    if (!System.Numerics.Matrix4x4.Decompose(part.Matrix, out var scale, out var rotation, out var position))
                        throw new InvalidDataException("Invalid collider transform");
                    var child = Node("Casework501 " + row[3] + " · " + part.Name, targets.transform);
                    child.layer = part.Layer;
                    var tr = child.transform;
                    tr.localPosition = V(position);
                    tr.localRotation = Q(rotation);
                    tr.localScale = V(scale);
                    var collider = child.AddComponent<MeshCollider>();
                    collider.cookingOptions = (MeshColliderCookingOptions)part.Cooking;
                    collider.sharedMesh = shape;
                    var material = child.AddComponent<BallisticCollider>();
                    var data = part.Ballistics;
                    material.SurfaceSound = (BaseBallistic.ESurfaceSound)data.Sound;
                    material._presetId = data.Preset;
                    material.HitType = (EFT.NetworkPackets.EHitType)data.Hit;
                    material._typeOfMaterial = (MaterialType)data.Material;
                    material.PenetrationLevel = data.Penetration;
                    material.PenetrationChance = data.Chance;
                    material.RicochetChance = data.Ricochet;
                    material.FragmentationChance = data.Fragmentation;
                    material.TrajectoryDeviationChance = data.DeviationChance;
                    material.TrajectoryDeviation = data.Deviation;
                }
                // Awake sees populated material values on every piece.
                targets.SetActive(true);
            }
            catch (Exception ex)
            {
                if (targets) targets.SetActive(false);
                PassageClimate.Log.LogWarning($"Passage casework {row[3]} kept movement only: {ex.Message}");
            }
        }
    }
}
