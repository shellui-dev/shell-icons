using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShellIcons.Generator;

namespace ShellIcons.Generator.Phosphor;

/// <summary>One path of an icon. Soft paths are the 20% tint of the duotone weight.</summary>
internal readonly struct Layer
{
    public Layer(string data, bool soft) { Data = data; Soft = soft; }
    public string Data { get; }
    public bool Soft { get; }
}

internal sealed class PhosphorIcon
{
    public PhosphorIcon(string id, string info, IReadOnlyDictionary<string, Layer[]> weights)
    {
        Id = id;
        Pascal = Naming.KebabToPascal(id);
        Info = info;
        Weights = weights;
        Aliases = info.Split('\t')[1].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
    }

    public string Id { get; }                                        // "arrow-right"
    public string Pascal { get; }                                    // "ArrowRight"
    public string Info { get; }                                      // its line in icons.txt
    public string[] Aliases { get; }
    public IReadOnlyDictionary<string, Layer[]> Weights { get; }     // by enum member: "Bold"
}

/* Reads catalog/phosphor: icons.txt plus one file per weight (written by scripts/sync-phosphor.ps1).
   A file that doesn't fit throws, which fails the build instead of shipping a hole in the catalog. */
internal static class PhosphorCatalog
{
    // Regular is 0, so it's the default of an unset weight.
    public static readonly string[] Weights = { "Regular", "Thin", "Light", "Bold", "Fill", "Duotone" };

    public static PhosphorIcon[] Read(IEnumerable<KeyValuePair<string, string>> files)
    {
        var byName = files.ToDictionary(f => Path.GetFileNameWithoutExtension(f.Key), f => f.Value, StringComparer.OrdinalIgnoreCase);
        if (byName.Count == 0) return Array.Empty<PhosphorIcon>();

        var weights = Weights.ToDictionary(w => w, w => Lines(byName, w).ToDictionary(l => l.Id, l => l.Fields.Split('\t').Select(ToLayer).ToArray()));

        return Lines(byName, "icons")
            .Select(l => new PhosphorIcon(l.Id, l.Id + "\t" + l.Fields, Weights.ToDictionary(w => w, w => weights[w][l.Id])))
            .OrderBy(i => i.Id, StringComparer.Ordinal)
            .ToArray();
    }

    private static Layer ToLayer(string path) =>
        path[0] == '~' ? new Layer(path.Substring(1), soft: true) : new Layer(path, soft: false);

    private static IEnumerable<(string Id, string Fields)> Lines(Dictionary<string, string> files, string name)
    {
        if (!files.TryGetValue(name, out var text)) throw new InvalidOperationException($"catalog/phosphor/{name.ToLowerInvariant()}.txt is missing.");

        foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var tab = line.IndexOf('\t');
            yield return (line.Substring(0, tab), line.Substring(tab + 1));
        }
    }
}
