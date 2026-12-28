using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace PassazhLoot;

// CustomMapLoader 1.9.3 installs locale.json for every language at Preload + 90000.
// Leave its Russian entries intact. Use the English base.json for all other locales.
[Injectable(typePriority: OnLoadOrder.Preload + 90001)]
public sealed class PassageLocales(LocationTable locations, LocaleTable locales) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var map = locations.GetLocation("passazh")?.Base
            ?? throw new InvalidDataException("Passage: CustomMapLoader did not register the map");
        var id = map.IdField.ToString();
        var preview = map.Banners?.FirstOrDefault()?.Id;
        var name = map.Name ?? throw new InvalidDataException("Passage: missing English name");
        var description = map.Description ?? throw new InvalidDataException("Passage: missing English description");

        foreach (var (language, table) in locales.Global)
        {
            if (language.Equals("ru", StringComparison.OrdinalIgnoreCase) ||
                language.StartsWith("ru-", StringComparison.OrdinalIgnoreCase) ||
                language.StartsWith("ru_", StringComparison.OrdinalIgnoreCase))
                continue;

            table.AddTransformer(entries =>
            {
                if (entries == null)
                    return entries;

                entries[map.Id] = name;
                entries[$"{id} Name"] = name;
                entries[$"{id} Description"] = description;
                // The SDK assigns the preview its own key. Other slides may have their own copy.
                if (preview == $"{id}_banner0")
                {
                    entries[$"{preview} Name"] = name;
                    entries[$"{preview} Description"] = description;
                }
                entries["Passage_Square"] = "West Square";
                entries["Passage_East"] = "East Street";
                entries["Passage_Rear"] = "Behind the Factory";
                entries["Passage_ServiceVEx"] = "Service Road V-Ex";
                return entries;
            });
        }
        return Task.CompletedTask;
    }
}
