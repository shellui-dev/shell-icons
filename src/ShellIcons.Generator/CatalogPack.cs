namespace ShellIcons.Generator;

/// <summary>Which catalog folder an icon comes from. For the same id, custom wins over lucide and lucide over retired.</summary>
internal static class CatalogPack
{
    public const string Lucide = "lucide";
    public const string Custom = "custom";
    public const string Retired = "retired";

    public static string FromPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        if (normalized.Contains("/catalog/custom/")) return Custom;
        return normalized.Contains("/catalog/retired/") ? Retired : Lucide;
    }

    public static bool Overrides(string pack, string existing) => Rank(pack) > Rank(existing);

    /// <summary>What the catalog reports as an icon's source: a retired icon is still Lucide's drawing.</summary>
    public static string Source(string pack) => pack == Custom ? Custom : Lucide;

    /// <summary>The <c>[Obsolete]</c> message of an icon Lucide removed.</summary>
    public static string RetiredMessage(string kebab) =>
        $"Lucide removed '{kebab}'. It still works, but the next major version of ShellIcons drops it.";

    private static int Rank(string pack) => pack == Custom ? 2 : pack == Lucide ? 1 : 0;
}
