using System;
using System.Collections.Generic;
using EFT;
using EFT.UI.Matchmaker;
using HarmonyLib;
using JsonType;

// menu.json takes Passage out of the SDK's two-shift list. Reuse the game's
// own conditions panel to show a single read-only time on this map.
internal static class PassageTime
{
    internal const int Minutes = 15 * 60 + 28;
    internal const string Label = "15:28";
    internal static bool Here(string id) => string.Equals(id, "passazh", StringComparison.OrdinalIgnoreCase);

    // OnLocationSelected is inlined in ShowInternal in 48982.
    [HarmonyPatch(typeof(MatchMakerSelectionLocationScreen), nameof(MatchMakerSelectionLocationScreen.ShowInternal),
        new[] { typeof(RaidSettings) })]
    internal static class Selection
    {
        static void Prefix(MatchMakerSelectionLocationScreen __instance, RaidSettings __0)
        {
            if (!Here(__0?.SelectedLocation?.Id)) return;
            __instance._selectedDateTime = EDateTime.CURR;
            __0.SelectedDateTime = EDateTime.CURR;
        }
    }

    [HarmonyPatch(typeof(LocationConditionsPanel), nameof(LocationConditionsPanel.Set),
        new[] { typeof(IMatchmakerSession<RaidSettings>), typeof(RaidSettings), typeof(bool) })]
    internal static class Conditions
    {
        sealed class State
        {
            public bool current, next, label, weather, timer;
        }
        // Managed IL2CPP wrappers can be recreated between selections.
        static readonly Dictionary<int, State> saved = new();

        // The same panel is reused for other locations, including night Factory.
        static void Prefix(LocationConditionsPanel __instance, RaidSettings __1)
        {
            var p = __instance;
            if (saved.Remove(p.GetInstanceID(), out var old))
            {
                if (p._amTimeToggle) p._amTimeToggle.interactable = old.current;
                if (p._pmTimeToggle) p._pmTimeToggle.gameObject.SetActive(old.next);
                if (p._nextPhaseTime) p._nextPhaseTime.gameObject.SetActive(old.label);
                if (p._weatherIcon) p._weatherIcon.gameObject.SetActive(old.weather);
                p._needTimerUpdate = old.timer;
            }
            if (!Here(__1?.SelectedLocation?.Id)) return;
            __1.SelectedDateTime = EDateTime.CURR;
            p._selectedDateTime = EDateTime.CURR;
            var screen = p.GetComponentInParent<MatchMakerSelectionLocationScreen>();
            if (screen) screen._selectedDateTime = EDateTime.CURR;
        }

        static void Postfix(LocationConditionsPanel __instance, RaidSettings __1)
        {
            if (!Here(__1?.SelectedLocation?.Id)) return;
            var p = __instance;
            saved[p.GetInstanceID()] = new State {
                weather = p._weatherIcon && p._weatherIcon.gameObject.activeSelf,
                timer = p._needTimerUpdate,
                current = p._amTimeToggle && p._amTimeToggle.interactable,
                next = p._pmTimeToggle && p._pmTimeToggle.gameObject.activeSelf,
                label = p._nextPhaseTime && p._nextPhaseTime.gameObject.activeSelf
            };
            p._needTimerUpdate = false;
            if (p._amTimeToggle) p._amTimeToggle.interactable = false;
            if (p._pmTimeToggle) p._pmTimeToggle.gameObject.SetActive(false);
            if (p._nextPhaseTime) p._nextPhaseTime.gameObject.SetActive(false);
            if (p._weatherIcon) p._weatherIcon.gameObject.SetActive(false);
            if (p._currentPhaseTime) p._currentPhaseTime.text = Label;
        }
    }
}
