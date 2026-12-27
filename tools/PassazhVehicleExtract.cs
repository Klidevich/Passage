using System;
using System.Linq;
using EFT.Interactive;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// The SDK exports the scene component to sdk_export.json. EFT then matches
// Settings.Name and instantiates its own TransferItemRequirement in raid.
internal static class PassazhVehicleExtract
{
    const string Key = "Passage_ServiceVEx";
    const string Roubles = "5449016a4bdc2d6f028b456f";

    internal static void Install(Scene scene)
    {
        var exits = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ExfiltrationPoint>(true)).ToArray();
        if (exits.Length != 3 || exits.Any(exit => exit.Settings.Name == Key))
            throw new InvalidOperationException("Unexpected original Passazh extraction points");
        var rear = exits.Single(exit => exit.Settings.Name == "Passage_Rear");
        var zone = new GameObject(Key) { layer = rear.gameObject.layer };
        zone.transform.SetParent(rear.transform.parent, true);
        zone.transform.position = new Vector3(-65.85f, 0, 42);
        var trigger = zone.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, 2, 0);
        trigger.size = new Vector3(4, 4, 4.6f);

        // A vehicle uses the regular point with a shared timer. The SDK's
        // SharedExfiltrationPoint subtype is for cooperative PMC/scav exits.
        var point = zone.AddComponent<ExfiltrationPoint>();
        point.Settings = new ExitTriggerSettings {
            Name = Key, EntryPoints = "Main", Chance = 100f,
            ExfiltrationType = EExfiltrationType.SharedTimer,
            ExfiltrationTime = 60f, PlayersCount = 4
        };
        point.EligibleEntryPoints = new[] { "main" };
        point.Reusable = false;
        point.Requirements = new[] {
            new ExfiltrationRequirement {
                Requirement = ERequirementState.TransferItem,
                Id = Roubles, Count = 5000, RequirementTip = "EXFIL_Item"
            }
        };

        // Keep a standing spot behind the boot, even if the car body is
        // included in a future navigation bake.
        if (!NavMesh.SamplePosition(new Vector3(-65, .05f, 42), out var spot, .75f, 1)
            || Mathf.Abs(spot.position.y) > .25f)
            throw new InvalidOperationException("No walkable ground in the service road exit");
        Debug.Log($"PASSAZH V-EX {Key} position={zone.transform.position} size={trigger.size} nav={spot.position}");
    }
}
