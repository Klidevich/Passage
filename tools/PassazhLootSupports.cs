using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EFT.Ballistics;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

internal static class PassazhLootSupports
{
    [Serializable] sealed class ListData { public Point[] rows = null; }
    [Serializable] sealed class Point
    {
        public string id = "", name = "", model = "", propType = "";
        public float x = 0, v = 0, top = 0, yaw = 0, centerX = 0, centerZ = 0, width = 0, depth = 0, margin = 0;
    }

    static bool Supported(Point p)
    {
        var origin = new V(p.x, p.top + .075f, p.v);
        return Physics.RaycastAll(origin, V.down, .108f, ~0, QueryTriggerInteraction.Ignore)
            .Any(h => h.normal.y > .85f && Math.Abs(h.point.y - p.top) <= .028f);
    }

    internal static void Install(Scene scene)
    {
        var file = Path.Combine(Application.dataPath, "Editor/LootSupports.json");
        var data = JsonUtility.FromJson<ListData>(File.ReadAllText(file));
        if (data.rows.Length != 310 || data.rows.Select(p => p.id).Distinct().Count() != data.rows.Length)
            throw new InvalidDataException("Unexpected elevated placements");
        var root = new GameObject("PassageLedgeSupports");
        SceneManager.MoveGameObjectToScene(root, scene);
        var terrain = LayerMask.NameToLayer("Terrain");
        if (terrain < 0) throw new InvalidDataException("No Terrain layer");
        Physics.SyncTransforms();
        var missing = data.rows.Where(p => !Supported(p)).GroupBy(p => p.name).ToArray();
        foreach (var group in missing)
        {
            var p = group.First();
            if (group.Any(a => a.margin < .08f || Math.Abs(a.top - p.top) > .02f))
                throw new InvalidDataException("Bad surface for " + p.id);
            var obj = new GameObject("Top_" + p.name) {layer = terrain};
            obj.transform.SetParent(root.transform, false);
            obj.transform.SetPositionAndRotation(new V(p.centerX,p.top-.012f,p.centerZ),Quaternion.Euler(0,p.yaw,0));
            bool wood = p.propType == "wood130" || p.model.ToLowerInvariant().Contains("wood") ||
                        p.model.StartsWith("Box_closed") || p.model.Contains("cardboard") || p.model.StartsWith("stool");
            var hit = obj.AddComponent<BallisticCollider>();
            hit._typeOfMaterial = wood ? MaterialType.WoodThin : MaterialType.MetalThin;
            hit.SurfaceSound = wood ? BaseBallistic.ESurfaceSound.Wood : BaseBallistic.ESurfaceSound.MetalThin;
            var col = obj.AddComponent<BoxCollider>();
            col.size = new V(p.width-.05f,.024f,p.depth-.05f);
        }
        Physics.SyncTransforms();
        var failed = data.rows.Where(p => !Supported(p)).ToArray();
        Debug.Log($"PASSAZH LOOT 310 checked; {missing.Length} tops added; {failed.Length} missing. " +
            string.Join(", ", missing.Select(g=>g.Key)));
        if(failed.Length > 0) throw new InvalidDataException("Unbacked loot marker " + failed[0].id);
    }
}
