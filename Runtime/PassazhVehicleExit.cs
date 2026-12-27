using System;
using EFT.Interactive;
using UnityEngine.SceneManagement;

// The moving car is a separate scene object. EFT disables the trigger
// before raising its final event, so do not attach the car to that trigger.
internal static class PassazhVehicleExit
{
    internal const string Key = "Passage_ServiceVEx";

    internal static ExfiltrationPoint Find(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var point in root.GetComponentsInChildren<ExfiltrationPoint>(true))
                if (point.Settings?.Name == Key) return point;
        return null;
    }

    // Observe the shared exit, not the local player's entry or cancellation.
    // A paying player may leave the zone and still see the vehicle depart.
    // No second timer, inventory manipulation or change of exit status here.
    internal static Action Subscribe(ExfiltrationPoint point, Action depart, Action hide)
    {
        if (!point || point.Settings?.Name != Key || point.Status == EExfiltrationStatus.NotPresent)
        {
            hide();
            return () => { };
        }

        void Changed(ExfiltrationPoint exit, EExfiltrationStatus previous)
        {
            if (exit.Status != EExfiltrationStatus.NotPresent) return;
            exit.OnStatusChanged -= Changed;
            if (previous == EExfiltrationStatus.Countdown) depart();
            else hide();
        }
        point.OnStatusChanged += Changed;
        return () => { if (point) point.OnStatusChanged -= Changed; };
    }
}
