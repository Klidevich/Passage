using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Services.Modding.Custom;
using Version = SemanticVersioning.Version;
using Range = SemanticVersioning.Range;

namespace PassazhLoot;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.klidedemana.passage";
    public string Name { get; init; } = "Passage Loot";
    public string Author { get; init; } = "Klidevich";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("0.8.7");
    public Range SptVersion { get; init; } = new("~5.0.1");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; } =
        new() { ["com.mizmii.custommaploader"] = new("~1.10.0 || ~2.0.0") };
    public string? Url { get; init; } = "https://github.com/Klidevich/Passage";
    public string License { get; init; } = "NOASSERTION";
}

// Register before profiles load, even if the player already has this key in their stash.
[Injectable(typePriority: OnLoadOrder.Preload)]
public sealed class PassazhKey(CustomItemService items, ItemFilterService filter, TradersTable traders,
    ISptLogger<PassazhKey> log) : IOnLoad
{
    public const string Id = "674dfaa744b6cfcc5b9e1101";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = items.CreateItemFromClone(new NewItemFromCloneDetails
        {
            NewId = Id,
            NewItemName = "passazh_marked_room_key",
            ItemTplToClone = "5780cf7f2459777de4559322",
            ParentId = BaseClasses.KEY_MECHANICAL,
            HandbookParentId = "5c518ec986f7743b68682ce2",
            HandbookPriceRoubles = 1,
            AddToFleaPriceDb = false,
            AddToWeaponShelf = false,
            OverrideProperties = new TemplateItemProperties
            {
                CanSellOnRagfair = false,
                CanRequireOnRagfair = false,
                IsUnbuyable = true
            },
            Locales = new()
            {
                ["en"] = new LocaleDetails
                {
                    Name = "Passage marked room key",
                    ShortName = "Passage mrk.",
                    Description = "A key to the marked room in the basement of Passage. The door is currently unlocked."
                },
                ["ru"] = new LocaleDetails
                {
                    Name = "Ключ от меченой комнаты «Пассажа»",
                    ShortName = "Пассаж меч.",
                    Description = "Ключ от меченой комнаты в подвале «Пассажа». Сейчас дверь не заперта."
                }
            }
        });
        if (!result.Success)
            throw new InvalidDataException($"Passazh key {Id}: {string.Join(", ", result.Errors)}");

        // AddToFleaPriceDb=false also excludes the clone from SPT's PMC loot pool.
        // Keep the loose-loot blacklist untouched so the map can still spawn the key.
        filter.GetBlacklistedItems().Add(Id);
        filter.AddItemToBlacklistCache([Id]);
        foreach (var trader in traders.Values)
        {
            if (trader.Base.ItemsBuy is null)
                continue;
            var blocked = trader.Base.ItemsBuyProhibited ??= new ItemBuyData { Category = [], IdList = [] };
            blocked.IdList.Add(Id);
        }
        log.Info($"Passazh registered marked room key {Id}");
        return Task.CompletedTask;
    }
}

public static class WeaponTrees
{
    private static readonly string[] Slots = ["A1", "A2", "A3", "B1", "B2"];

    private static string? Slot(string? id) =>
        Slots.FirstOrDefault(slot => id?.StartsWith($"Passage b:11-{slot} [", StringComparison.Ordinal) == true);

    // CML generates a fresh set of roots for every raid. Only roots participate in the
    // weighted draw. SPT collects the chosen root's descendants by ParentId afterwards.
    public static int Attach(Spawnpoint point, Func<MongoId, Preset?> findPreset, Func<MongoId, bool> isPistol)
    {
        var template = point.Template;
        if (template == null || Slot(template.Id) is not { } slot)
            return 0;
        var roots = template.Items?.ToList() ?? [];
        var choices = point.ItemDistribution?.ToList() ?? [];
        var keys = roots.Select(i => i.ComposedKey).ToHashSet();
        if (roots.Count == 0 || roots.Count != keys.Count || keys.Any(string.IsNullOrEmpty)
            || roots.Select(i => i.Id).Distinct().Count() != roots.Count
            || choices.Count != roots.Count || !keys.SetEquals(choices.Select(c => c.ComposedKey?.Key))
            || choices.Any(c => c.RelativeProbability is not > 0))
            throw new InvalidDataException($"Passazh {slot}: invalid CML roots or distribution");

        var assembled = new List<SptLootItem>();
        int changed = 0;
        foreach (var root in roots)
        {
            if (slot[0] == 'B' && !isPistol(root.Template))
            {
                assembled.Add(root);
                continue;
            }
            var preset = findPreset(root.Template)
                ?? throw new InvalidDataException($"Passazh {slot}: no stock preset for {root.Template}");
            var tree = preset.Items.GetItemWithChildren(preset.Parent);
            if (tree.Count < 2 || tree.Count != preset.Items.Count || tree[0].Template != root.Template)
                throw new InvalidDataException($"Passazh {slot}: incomplete stock preset for {root.Template}");

            // Copy before remapping so repeated draws of the same preset are independent.
            var parts = tree.Select(i => i.ToLootItem()).ToList();
            parts.ReplaceIDs();
            parts.RemapRootItemId(root.Id);
            parts[0].ComposedKey = root.ComposedKey;
            parts[0].Upd ??= root.Upd;
            assembled.AddRange(parts);
            changed++;
        }
        template.Items = assembled;
        return changed;
    }

    internal static LooseLoot Expand(LooseLoot loot, PresetHelper presets, ItemHelper items)
    {
        var seen = new HashSet<string>();
        foreach (var point in loot.Spawnpoints ?? [])
        {
            if (Slot(point.Template?.Id) is not { } slot)
                continue;
            if (!seen.Add(slot))
                throw new InvalidDataException($"Passazh: duplicate marked room point {slot}");
            Attach(point, presets.GetDefaultPreset, tpl =>
                items.IsOfBaseclass(tpl, BaseClasses.PISTOL) || items.IsOfBaseclass(tpl, BaseClasses.REVOLVER));
        }
        if (seen.Count != Slots.Length)
            throw new InvalidDataException($"Passazh: missing marked room points {string.Join(", ", Slots.Except(seen))}");
        return loot;
    }
}

// The loader registers locations at 190000. PresetCallbacks populates SPT's cache at 800000.
[Injectable(typePriority: OnLoadOrder.PresetCallbacks + 1)]
public sealed class PassazhPresets(LocationTable locations, PresetHelper presets, ItemHelper items,
    ISptLogger<PassazhPresets> log) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var loose = locations.GetLocation("passazh")?.LooseLoot
            ?? throw new InvalidDataException("Passazh: CustomMapLoader did not register the map");
        loose.AddTransformer(data => data == null ? null : WeaponTrees.Expand(data, presets, items));
        // CML does not cache this value. Validate once before the first raid.
        _ = loose.Value ?? throw new InvalidDataException("Passazh: no loose loot");
        log.Info("Passazh validated marked room presets A1–A3 and B1–B2");
        return Task.CompletedTask;
    }
}
