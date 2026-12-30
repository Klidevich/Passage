using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using EFT;
using EFT.Interactive;
using UnityEngine;

// SPT can leave unselected MayNotSpawn objects in the scene with no ItemOwner.
// A live Interactive collider there intercepts the search ray, even when the
// optional mesh has already been removed. Reconcile once, after raid loot init.
internal static class PassazhSearchSelection
{
    internal static void Apply(GameWorld world)
    {
        if (!world || world.LootList == null || !world.MainPlayer ||
            !string.Equals(world.MainPlayer.Location, "passazh", StringComparison.OrdinalIgnoreCase)) return;
        var root = GameObject.Find("Passazh_SearchBindings");
        if (!root) return;

        var selected = new HashSet<int>();
        foreach (var loot in world.LootList)
        {
            var container = (loot as Il2CppObjectBase)?.TryCast<LootableContainer>();
            if (container) selected.Add(container.GetInstanceID());
        }
        int active = 0, hidden = 0;
        foreach (var box in root.GetComponentsInChildren<LootableContainer>(true))
        {
            if (!box || box.Id == null || !box.Id.StartsWith("passazh_search_s150_", StringComparison.Ordinal)) continue;
            if (selected.Contains(box.GetInstanceID()) || box.IsInitialized || box.ItemOwner != null)
            {
                active++;
                continue;
            }
            // Both the Interactive box and the runtime View_S150_* are children
            // of this per-raid object. No fixed scenery or other containers move.
            box.gameObject.SetActive(false);
            hidden++;
        }
        PassageClimate.Log.LogInfo($"PASSAZH SEARCH optional selected={active} hidden={hidden}");
    }
}
