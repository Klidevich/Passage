using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using EFT;
using EFT.UI.Matchmaker;
using HarmonyLib;
using JsonType;

// menu.json takes Passage out of the SDK's two-shift list. Reuse the game's
// own conditions panel to show a single read-only time on this map.
internal static class PassageTime
{
    internal static DateTime Day => LocationConditionsPanel.FactoryDayTime;
    internal static bool Here(string id) => string.Equals(id, "passazh", StringComparison.OrdinalIgnoreCase);

    [HarmonyPatch(typeof(MatchMakerSelectionLocationScreen), nameof(MatchMakerSelectionLocationScreen.OnLocationSelected))]
    internal static class Selection
    {
        static void Prefix(LocationSettings.Location location, ref EDateTime ____selectedDateTime)
        {
            if (Here(location?.Id)) ____selectedDateTime = EDateTime.CURR;
        }

        static void Postfix(MatchMakerSelectionLocationScreen __instance, RaidSettings ____raidSettings)
        {
            var selected = __instance.SelectedLocation;
            if (!Here(selected?.Id) || selected.Locked || !__instance._conditions) return;
            var controller = Traverse.Create(__instance).Property("ScreenController")
                .GetValue<MatchMakerSelectionLocationScreen.SelectionLocationScreenController>();
            if (controller?.Session != null)
                __instance._conditions.Set(controller.Session, ____raidSettings, true);
        }
    }

    [HarmonyPatch(typeof(LocationConditionsPanel), nameof(LocationConditionsPanel.Set))]
    internal static class Conditions
    {
        sealed class State
        {
            public bool current, next, label;
        }
        static readonly ConditionalWeakTable<LocationConditionsPanel, State> saved = new();

        // The same panel is reused for other locations, including night Factory.
        static void Prefix(LocationConditionsPanel __instance)
        {
            var p = __instance;
            if (!saved.TryGetValue(p, out var old)) return;
            if (p._amTimeToggle) p._amTimeToggle.interactable = old.current;
            if (p._pmTimeToggle) p._pmTimeToggle.gameObject.SetActive(old.next);
            if (p._nextPhaseTime) p._nextPhaseTime.gameObject.SetActive(old.label);
            saved.Remove(p);
        }

        static void Postfix(LocationConditionsPanel __instance, RaidSettings raidSettings, ref bool ____needTimerUpdate)
        {
            if (!Here(raidSettings?.SelectedLocation?.Id)) return;
            var p = __instance;
            ____needTimerUpdate = false;
            saved.Add(p, new State {
                current = p._amTimeToggle && p._amTimeToggle.interactable,
                next = p._pmTimeToggle && p._pmTimeToggle.gameObject.activeSelf,
                label = p._nextPhaseTime && p._nextPhaseTime.gameObject.activeSelf
            });
            if (p._amTimeToggle) p._amTimeToggle.interactable = false;
            if (p._pmTimeToggle) p._pmTimeToggle.gameObject.SetActive(false);
            if (p._nextPhaseTime) p._nextPhaseTime.gameObject.SetActive(false);
            if (p._weatherIcon) p._weatherIcon.gameObject.SetActive(false);
            if (p._currentPhaseTime) p._currentPhaseTime.text = Day.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
