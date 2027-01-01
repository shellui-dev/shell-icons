using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ShellIcons.Blazor.Analyzers;

// The names <ShellIcon Name="…"> accepts, from the package's icons.json.
internal static class IconNames
{
    // One object per icon, written by IconCatalog.ToJson(); ids, names and aliases have no escapes.
    private static readonly Regex Entry = new(@"\{""id"":""([^""]+)"",""name"":""([^""]+)"".*?""aliases"":\[([^\]]*)\]", RegexOptions.Compiled);

    private static readonly Lazy<(Dictionary<string, string> ById, Dictionary<string, string> AnyCase)> Names = new(Load);

    /// <summary>The component for an id or former id: <c>trash-2</c> → <c>Trash</c>.</summary>
    public static bool TryGetComponent(string id, out string component) => Names.Value.ById.TryGetValue(id, out component!);

    /// <summary>The id somebody probably meant: another spelling (<c>ChevronRight</c>) or the closest id, if one is close.</summary>
    public static string? Suggest(string value)
    {
        if (Names.Value.AnyCase.TryGetValue(value, out var spelling)) return spelling;

        var limit = Math.Max(1, Math.Min(3, value.Length / 3));
        return Names.Value.ById.Keys
            .Where(id => Math.Abs(id.Length - value.Length) <= limit)
            .Select(id => (Id: id, Distance: Distance(id, value)))
            .Where(x => x.Distance <= limit)
            .OrderBy(x => x.Distance).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.Id)
            .FirstOrDefault();
    }

    private static (Dictionary<string, string>, Dictionary<string, string>) Load()
    {
        using var stream = typeof(IconNames).Assembly.GetManifestResourceStream("icons.json")!;
        using var reader = new StreamReader(stream);

        var byId = new Dictionary<string, string>(StringComparer.Ordinal);
        var anyCase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var aliases = new List<(string Alias, string Component)>();
        foreach (Match m in Entry.Matches(reader.ReadToEnd()))
        {
            string id = m.Groups[1].Value, name = m.Groups[2].Value;
            byId[id] = name;
            foreach (var key in new[] { id, name, name + "Icon", id.Replace('-', '_') })
                if (!anyCase.ContainsKey(key)) anyCase.Add(key, id);
            aliases.AddRange(m.Groups[3].Value.Split(new[] { ',', '"' }, StringSplitOptions.RemoveEmptyEntries).Select(a => (a, name)));
        }
        // After every current id, so a former one never hides an icon.
        foreach (var (alias, component) in aliases)
            if (!byId.ContainsKey(alias)) byId.Add(alias, component);
        return (byId, anyCase);
    }

    // Edit distance, with a swap of neighbours ("calender", "hosue") as one step.
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        return d[a.Length, b.Length];
    }
}
