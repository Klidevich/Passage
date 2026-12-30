using System;
using System.Collections.Generic;
using System.IO;

// Placement keys identify authored poses, material overrides and optional loot.
// Resolve their source separately. The scene and Transform IDs changed in 48982.
internal static class SceneSources501
{
    internal readonly record struct Source(int Level, int Id, string Name);
    static readonly Dictionary<(string Kind, int Level, int Id, string Name),Source> Catalog = Read();

    static Dictionary<(string, int, int, string),Source> Read()
    {
        var items = new Dictionary<(string, int, int, string),Source>();
        using var file = typeof(SceneSources501).Assembly.GetManifestResourceStream("Passage.Sources501");
        using var input = new StreamReader(file);
        while (input.ReadLine() is string line)
        {
            var a = line.Split('\t');
            items.Add((a[0],int.Parse(a[1]),int.Parse(a[2]),a[3]),new(int.Parse(a[4]),int.Parse(a[5]),a[6]));
        }
        return items;
    }

    internal static Source Find(int level, int id, string name, string kind = "go")
    {
        if (Catalog.TryGetValue((kind,level,id,name),out var source)) return source;
        throw new InvalidDataException($"No 48982 source for {kind} {level}/{id}/{name}");
    }

    internal static Source Placement(string[] row) =>
        Find(int.Parse(row[0]),int.Parse(row[1]),row[2]);
}
