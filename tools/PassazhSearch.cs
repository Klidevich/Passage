// Editor-only. Call Install(scene) after PassazhContacts.Apply and before saving the
// scene. Call VerifyExport(def.OutputFolder) after TarkovMapBuilder.Build succeeds.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EFT.Interactive;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PassazhSearch
{
    const string RootName = "Passazh_SearchBindings";
    const string MapId = "passazh";

#pragma warning disable 0649 // Filled by JsonUtility.
    [Serializable] sealed class Manifest { public Binding[] rows; }
    [Serializable] sealed class Binding
    {
        public string id, anchor, template, kind, group;
        public int min, max;
        public float[] xyz, wdh;
        public float yaw;
        public string[] topLoot;
    }
    [Serializable] sealed class MapExport
    {
        public string MapId;
        public Entry[] Containers;
    }
    [Serializable] sealed class Entry
    {
        public string Id, Template, Group;
        public float Probability;
        public bool AlwaysSpawn;
    }
#pragma warning restore 0649

    static bool Finite(float v) => !float.IsInfinity(v) && !float.IsNaN(v);
    static bool Triple(float[] v) => v != null && v.Length == 3 && v.All(Finite);

    static Binding[] ReadBindings()
    {
        string path = Path.Combine(Application.dataPath, "Editor", "Bindings.json");
        var data = JsonUtility.FromJson<Manifest>("{\"rows\":" + File.ReadAllText(path) + "}");
        if (data?.rows == null || data.rows.Length != 150)
            throw new InvalidDataException("Expected 150 search bindings in " + path);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in data.rows)
        {
            if (b == null || string.IsNullOrWhiteSpace(b.anchor) || !anchors.Add(b.anchor)
                || !Regex.IsMatch(b.id ?? "", @"^passazh_search_[a-z0-9_]+$") || !ids.Add(b.id)
                || !Regex.IsMatch(b.template ?? "", @"^[a-f0-9]{24}$")
                || !Triple(b.xyz) || !Triple(b.wdh) || b.wdh.Any(n => n <= 0f)
                || !Finite(b.yaw) || string.IsNullOrWhiteSpace(b.kind))
                throw new InvalidDataException("Invalid or duplicate search binding: " + b?.anchor);
        }
        return data.rows;
    }

    // LocalScenes fits the visual by its bottom centre, with local X along width.
    // The exported object's pivot is the search centre, not the foot of the model.
    static Bounds SearchBounds(Binding b)
    {
        float w = b.wdh[0], d = b.wdh[1], h = b.wdh[2];
        if (b.kind == "corpse")
        {
            // Single torso/hip box. Offsets follow the upper vertices of each pose,
            // in fractions of the fitted footprint, avoiding gaps between the limbs.
            float x, z;
            bool seated = false;
            switch (b.anchor)
            {
                case "After_41":   x =  .13f; z =  .13f; break;
                case "Hub81_15":   x =  .12f; z =  .00f; break;
                case "Late82_13":  x = -.13f; z =  .03f; break;
                case "Late82_14":  x =  .24f; z = -.16f; seated = true; break;
                case "Late82_15":  x =  .12f; z =  .00f; break;
                case "W81_09_025": x =  .27f; z =  .11f; seated = true; break;
                default: throw new InvalidDataException("Unknown corpse pose: " + b.anchor);
            }
            return new Bounds(new Vector3(x * w, h * .5f + .02f, z * d),
                new Vector3((seated ? .44f : .65f) * w, h + .04f, .68f * d));
        }

        // Side faces protrude 5 cm past the model, per SDK InteractMargin.
        // Leave the top clear where there are loose pickups, including on drawers.
        bool side = b.kind == "medicine_cabinet" || b.kind == "wooden_crate" || b.kind == "safe" || b.kind == "rolling_tool_chest" || b.topLoot?.Length > 0;
        float bottom = side ? h * .10f : 0f;
        float top = side ? h * .82f : h + .05f;
        return new Bounds(Vector3.up * ((bottom + top) * .5f),
            new Vector3(w + .10f, top - bottom, d + .10f));
    }

    static T[] Components<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    public static void Install(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open the Passazh scene before installing search bindings.");
        int layer = LayerMask.NameToLayer("Interactive");
        if (layer < 0) throw new InvalidOperationException("Tarkov SDK Interactive layer is missing.");
        var bindings = ReadBindings();
        var shapes = bindings.Select(SearchBounds).ToArray();
        var scenes = Components<LocationScene>(scene);
        if (scenes.Length > 1)
            throw new InvalidOperationException("Multiple LocationScene components in " + scene.name);

        // A repeated editor pass owns only the previously generated subtree.
        var old = scene.GetRootGameObjects().SingleOrDefault(o => o.name == RootName);
        var used = new HashSet<string>(Components<WorldInteractiveObject>(scene)
            .Where(o => !old || !o.transform.IsChildOf(old.transform)).Select(o => o.Id),
            StringComparer.Ordinal);
        foreach (var b in bindings)
            if (!used.Add(b.id))
                throw new InvalidDataException("Existing interactive object already uses " + b.id);

        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        var groups = new Dictionary<string, LootableContainersGroup>();
        try
        {
            for (int i = 0; i < bindings.Length; i++)
            {
                var b = bindings[i];
                var shape = shapes[i];
                var anchor = new GameObject("Search_" + b.anchor).transform;
                bool optional = !string.IsNullOrEmpty(b.group);
                Transform parent = root.transform;
                if (optional)
                {
                    if (!groups.TryGetValue(b.group, out var group))
                    {
                        var node = new GameObject(b.group);
                        node.transform.SetParent(parent, false);
                        group = node.AddComponent<LootableContainersGroup>();
                        group.Id = b.group;
                        group.Min = b.min;
                        group.Max = b.max;
                        groups.Add(b.group,group);
                    }
                    if (group.Min != b.min || group.Max != b.max || b.min < 0 || b.max < b.min)
                        throw new InvalidDataException("Mismatched group " + b.group);
                    parent = group.transform;
                }
                anchor.SetParent(parent, false);
                anchor.localPosition = new Vector3(b.xyz[0], b.xyz[1], b.xyz[2]);
                anchor.localRotation = Quaternion.Euler(0f, b.yaw, 0f);

                var go = new GameObject(b.id) { layer = layer };
                go.transform.SetParent(anchor, false);
                go.transform.localPosition = shape.center;
                // SDK MakeContainer uses a raycast box on Interactive. Player movement
                // ignores this layer. Don't add another solid, HighPoly or nav obstacle.
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = false;
                box.center = Vector3.zero;
                box.size = shape.size;

                var c = go.AddComponent<LootableContainer>();
                c.Id = b.id;
                c.Template = b.template;
                c.SpawnType = optional ? ELootableContainerSpawnType.MayNotSpawn : ELootableContainerSpawnType.CanBeEmpty;
                c.SpawnChance = (byte)(optional ? 50 : 100);
                c._isConverted = true;
                c.LootableContainersGroupId = b.group ?? "";
                c._doorState = EDoorState.Shut;
                c.Operatable = true;
                c._openInteraction = EInteraction.ContainerOpenDefault;
                c._closeInteraction = EInteraction.ContainerCloseDefault;
                c.GameObjectsToDestroy = new List<GameObject>();
                // The runtime mesh is loaded from the local data after scene load.
                // Give it an independent target that EFT can remove with this roll.
                if (optional)
                {
                    var view = new GameObject("View_" + b.anchor);
                    view.transform.SetParent(go.transform, false);
                    c.GameObjectsToDestroy.Add(view);
                }
                c.FilterExtended = new List<LootableContainerParameters>();
                c.ClosedPosition = c.OpenPosition = go.transform.localPosition;
                c._keepRotation = true;
                c.DoorAxis = WorldInteractiveObject.EDoorAxis.Y;
                c.DoorForward = WorldInteractiveObject.EDoorAxis.X;
                c.Snap = EDoorState.None;
                float stand = b.wdh[1] * .5f + .6f;
                c.interactPosition1 = new Vector3(0f, 0f, -stand) - shape.center;
                c.interactPosition2 = new Vector3(0f, 0f,  stand) - shape.center;
                c.viewTarget1 = Vector3.zero;
            }
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(root);
            throw;
        }

        if (old) UnityEngine.Object.DestroyImmediate(old);
        // TarkovScenePreparer creates LocationScene when absent and refreshes all
        // arrays from scene roots. Keep a pre-existing component consistent too.
        if (scenes.Length == 1)
            scenes[0].LootableContainers = Components<LootableContainer>(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Passazh: installed {bindings.Length} searchable props.");
    }

    // Check the file actually consumed by CML. The SDK can silently rename duplicate
    // IDs and skip invalid templates. Other map containers may coexist with ours.
    public static void VerifyExport(string outputFolder)
    {
        string path = Path.Combine(outputFolder, "maps", MapId, "sdk_export.json");
        var map = JsonUtility.FromJson<MapExport>(File.ReadAllText(path));
        if (map?.MapId != MapId || map.Containers == null)
            throw new InvalidDataException("No Passazh container export in " + path);
        var entries = map.Containers.ToDictionary(e => e.Id, StringComparer.Ordinal);
        foreach (var b in ReadBindings())
            if (!entries.TryGetValue(b.id, out var item) || item.Template != b.template
                || item.AlwaysSpawn != string.IsNullOrEmpty(b.group) || !Mathf.Approximately(item.Probability, item.AlwaysSpawn ? 1f : .5f)
                || (item.Group ?? "") != (b.group ?? ""))
                throw new InvalidDataException("Missing or altered search export: " + b.id);
        Debug.Log("Passazh: all search bindings verified in " + path);
    }
}
