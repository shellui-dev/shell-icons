using System.Collections.Generic;
using System.Linq;
using System.Text;
using ShellIcons.Generator;

namespace ShellIcons.Generator.Xaml;

/* Emits the parts every XAML target shares: IconName, IconData, IconInfo/IconCatalog and the typed
   controls. Only the namespace differs, so MAUI and Avalonia get the same names and behavior.
   Lucide renames icons between versions, so a name must keep its public shape when it turns from an
   icon into a former name: enum values come from the member's name, and every control derives
   straight from IconView. */
internal static class CatalogEmitter
{
    public static string Enum(string ns, XamlIcon[] icons, IReadOnlyList<IconAlias> aliases)
    {
        var sb = Header();
        sb.AppendLine($"namespace {ns};");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Every icon in the ShellIcons catalog. PascalCase of the Lucide file name (<c>chevron-right</c> → <c>ChevronRight</c>).</summary>");
        sb.AppendLine("/// <remarks>A name keeps its value in every version, also when Lucide renames the icon. The values have no order.</remarks>");
        sb.AppendLine("public enum IconName");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>No icon. The <c>Icon</c> control renders nothing.</summary>");
        sb.AppendLine("    None = 0,");
        foreach (var icon in icons)
        {
            sb.AppendLine($"    /// <summary><c>{icon.Kebab}</c> ({CatalogPack.Source(icon.Pack)}).</summary>");
            if (icon.Retired)
            {
                sb.AppendLine($"    [global::System.Obsolete({Literal(CatalogPack.RetiredMessage(icon.Kebab))})]");
                sb.AppendLine("    [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
            }
            sb.AppendLine($"    {icon.Pascal} = {StableValue.Of(icon.Pascal)},");
        }
        foreach (var a in aliases)
        {
            sb.AppendLine($"    /// <summary>Former name of <see cref=\"{a.TargetPascal}\"/> (<c>{a.Kebab}</c> → <c>{a.TargetKebab}</c>).</summary>");
            if (a.Deprecated)
            {
                sb.AppendLine($"    [global::System.Obsolete(\"{IconAliases.ObsoleteMessage(a, "IconName." + a.TargetPascal)}\")]");
                sb.AppendLine("    [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
            }
            sb.AppendLine($"    {a.Pascal} = {StableValue.Of(a.Pascal)},");
        }
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string Data(string ns, XamlIcon[] icons, IReadOnlyList<IconAlias> aliases)
    {
        var sb = Header(suppressObsolete: true);
        sb.AppendLine($"namespace {ns};");
        sb.AppendLine();
        sb.AppendLine("// Path data for the Icon dispatcher. Referencing it keeps the whole catalog.");
        sb.AppendLine("internal static class IconData");
        sb.AppendLine("{");
        sb.AppendLine("    public static (string Stroke, string? Fill) Get(IconName name) => name switch");
        sb.AppendLine("    {");
        foreach (var icon in icons)
            sb.AppendLine($"        IconName.{icon.Pascal} => ({Literal(icon.Shapes.StrokeData)}, {LiteralOrNull(icon.Shapes.FillData)}),");
        foreach (var a in aliases)
            sb.AppendLine($"        IconName.{a.Pascal} => Get(IconName.{a.TargetPascal}),");
        sb.AppendLine("        _ => (string.Empty, null),");
        sb.AppendLine("    };");
        sb.AppendLine();
        sb.AppendLine("    // The current name for a former one (Trash2 → Trash); any other value as is.");
        sb.AppendLine("    public static IconName Resolve(IconName name) => name switch");
        sb.AppendLine("    {");
        foreach (var a in aliases)
            sb.AppendLine($"        IconName.{a.Pascal} => IconName.{a.TargetPascal},");
        sb.AppendLine("        _ => name,");
        sb.AppendLine("    };");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string Catalog(string ns, XamlIcon[] icons, IReadOnlyList<IconAlias> aliases)
    {
        var cases = new StringBuilder();
        foreach (var icon in icons)
        {
            cases.Append($"        IconName.{icon.Pascal} => new IconInfo(IconName.{icon.Pascal}, {Literal(icon.Kebab)}, {Literal(CatalogPack.Source(icon.Pack))}, ");
            cases.Append(Array(icon.Meta.Tags)).Append(", ").Append(Array(icon.Meta.Categories)).Append(", ").Append(Array(icon.Meta.Aliases));
            cases.AppendLine(icon.Retired ? ") { IsRetired = true }," : "),");
        }
        foreach (var a in aliases)
            cases.AppendLine($"        IconName.{a.Pascal} => Create(IconName.{a.TargetPascal}),");

        var names = new StringBuilder();
        foreach (var icon in icons)
            names.AppendLine($"        IconName.{icon.Pascal},");

        var aliasNames = new StringBuilder();
        foreach (var a in aliases)
            aliasNames.AppendLine($"        [{Literal(a.Pascal)}] = IconName.{a.TargetPascal},");

        return $$"""
            // <auto-generated/>
            #nullable enable
            #pragma warning disable CS0618 // former icon names are [Obsolete]

            using System;
            using System.Collections.Generic;
            using System.Linq;

            namespace {{ns}};

            /// <summary>Metadata for one icon, from its Lucide (or custom) JSON sidecar.</summary>
            /// <param name="Name">The enum value.</param>
            /// <param name="Id">Kebab-case catalog id, e.g. <c>chevron-right</c>.</param>
            /// <param name="Source"><c>lucide</c> or <c>custom</c>.</param>
            /// <param name="Tags">Search keywords.</param>
            /// <param name="Categories">Lucide categories.</param>
            /// <param name="Aliases">Former or alternative ids, e.g. <c>home</c> for <c>house</c>.</param>
            public sealed record IconInfo(
                IconName Name,
                string Id,
                string Source,
                IReadOnlyList<string> Tags,
                IReadOnlyList<string> Categories,
                IReadOnlyList<string> Aliases)
            {
                /// <summary>Lucide removed this icon. It still renders, but the next major version of ShellIcons drops it, so icon pickers should leave it out.</summary>
                public bool IsRetired { get; init; }
            }

            /// <summary>Maps ids, names and Lucide aliases to <see cref="IconName"/>, with tags and search. Former names resolve to the current icon.</summary>
            public static class IconCatalog
            {
                /// <summary>Number of icons in the catalog (excluding <see cref="IconName.None"/>).</summary>
                public static int Count => {{icons.Length}};

                private static readonly Lazy<IReadOnlyList<IconInfo>> AllLazy = new(() => new[]
                {
            {{names}}    }.Select(name => Create(name)!).ToArray());

                private static readonly Lazy<(Dictionary<string, IconName> Exact, Dictionary<string, IconName> AnyCase)> Lookup = new(BuildLookup);

                private static readonly Dictionary<string, IconName> AliasNames = new(StringComparer.Ordinal)
                {
            {{aliasNames}}    };

                /// <summary>Every icon, in catalog order.</summary>
                public static IReadOnlyList<IconInfo> All => AllLazy.Value;

                /// <summary>Metadata for <paramref name="name"/>; a former name gives the current icon's.</summary>
                /// <exception cref="ArgumentOutOfRangeException"><paramref name="name"/> is <see cref="IconName.None"/> or undefined.</exception>
                public static IconInfo Get(IconName name) =>
                    Create(name) ?? throw new ArgumentOutOfRangeException(nameof(name), name, "Not an icon in the catalog.");

                /// <summary>Resolves <c>chevron-right</c>, <c>ChevronRight</c> or an alias like <c>home</c> (→ <c>House</c>). Case-insensitive.</summary>
                public static bool TryParse(string? value, out IconName name)
                {
                    name = IconName.None;
                    if (string.IsNullOrWhiteSpace(value)) return false;

                    // Exact case first: LetterS and Letters are different icons.
                    var key = value.Trim();
                    return Lookup.Value.Exact.TryGetValue(key, out name) || Lookup.Value.AnyCase.TryGetValue(key, out name);
                }

                /// <summary>Icons whose id, alias, tag or category contains <paramref name="query"/> (case-insensitive). The exact id first, then other id matches.</summary>
                public static IEnumerable<IconInfo> Search(string? query)
                {
                    if (string.IsNullOrWhiteSpace(query)) return All;
                    var q = query.Trim();

                    return All
                        .Select(i => (Info: i, Rank: Rank(i, q)))
                        .Where(x => x.Rank >= 0)
                        .OrderBy(x => x.Rank)
                        .Select(x => x.Info);
                }

                private static int Rank(IconInfo info, string q)
                {
                    if (info.Id.Equals(q, StringComparison.OrdinalIgnoreCase)) return 0;
                    if (info.Id.Contains(q, StringComparison.OrdinalIgnoreCase)) return 1;
                    if (info.Aliases.Any(a => a.Contains(q, StringComparison.OrdinalIgnoreCase))) return 2;
                    if (info.Tags.Any(t => t.Contains(q, StringComparison.OrdinalIgnoreCase))) return 3;
                    if (info.Categories.Any(c => c.Contains(q, StringComparison.OrdinalIgnoreCase))) return 4;
                    return -1;
                }

                private static (Dictionary<string, IconName>, Dictionary<string, IconName>) BuildLookup()
                {
                    var exact = new Dictionary<string, IconName>(StringComparer.Ordinal);
                    var anyCase = new Dictionary<string, IconName>(StringComparer.OrdinalIgnoreCase);

                    void Add(string key, IconName value)
                    {
                        exact.TryAdd(key, value);
                        anyCase.TryAdd(key, value);
                    }

                    // Current names first so a former name can never shadow a real icon.
                    foreach (var info in All)
                    {
                        Add(info.Id, info.Name);
                        Add(info.Name.ToString(), info.Name);
                    }
                    foreach (var info in All)
                    {
                        foreach (var alias in info.Aliases)
                            Add(alias, info.Name);
                    }
                    foreach (var pair in AliasNames)
                        Add(pair.Key, pair.Value);

                    return (exact, anyCase);
                }

                private static IconInfo? Create(IconName name) => name switch
                {
            {{cases}}        _ => null,
                };
            }
            """;
    }

    public static string TypedControl(string ns, XamlIcon icon)
    {
        var sb = Header();
        sb.AppendLine($"namespace {ns}.Icons;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Icon <c>{icon.Kebab}</c> ({CatalogPack.Source(icon.Pack)}). Carries its own path data, so unused icons are trimmed.</summary>");
        if (icon.Retired) sb.AppendLine($"[global::System.Obsolete({Literal(CatalogPack.RetiredMessage(icon.Kebab))})]");
        sb.AppendLine($"public sealed class {icon.Pascal} : global::{ns}.IconView");
        sb.AppendLine("{");
        // Properties, not constants: a constant is stored a second time as the field's value.
        sb.AppendLine($"    internal static string StrokePath => {Literal(icon.Shapes.StrokeData)};");
        sb.AppendLine($"    internal static string? FillPath => {LiteralOrNull(icon.Shapes.FillData)};");
        sb.AppendLine();
        sb.AppendLine($"    /// <summary>Creates the <c>{icon.Kebab}</c> icon.</summary>");
        sb.AppendLine($"    public {icon.Pascal}() : base(global::{ns}.IconName.{icon.Pascal}, StrokePath, FillPath) {{ }}");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string AliasControls(string ns, IReadOnlyList<IconAlias> aliases)
    {
        var sb = Header();
        sb.AppendLine($"namespace {ns}.Icons;");
        foreach (var a in aliases)
        {
            sb.AppendLine();
            sb.AppendLine($"/// <summary>Former name of <see cref=\"{a.TargetPascal}\"/> (<c>{a.Kebab}</c> → <c>{a.TargetKebab}</c>).</summary>");
            if (a.Deprecated)
                sb.AppendLine($"[global::System.Obsolete(\"{IconAliases.ObsoleteMessage(a, a.TargetPascal)}\")]");
            sb.AppendLine($"public sealed class {a.Pascal} : global::{ns}.IconView");
            sb.AppendLine("{");
            sb.AppendLine($"    /// <summary>Creates the <c>{a.TargetKebab}</c> icon.</summary>");
            sb.AppendLine($"    public {a.Pascal}() : base(global::{ns}.IconName.{a.TargetPascal}, {a.TargetPascal}.StrokePath, {a.TargetPascal}.FillPath) {{ }}");
            sb.AppendLine("}");
        }
        return sb.ToString();
    }

    private static StringBuilder Header(bool suppressObsolete = false)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        if (suppressObsolete) sb.AppendLine("#pragma warning disable CS0618 // former icon names are [Obsolete]");
        sb.AppendLine();
        return sb;
    }

    private static string Array(IReadOnlyList<string> values) =>
        values.Count == 0
            ? "global::System.Array.Empty<string>()"
            : "new[] { " + string.Join(", ", values.Select(Literal)) + " }";

    private static string LiteralOrNull(string? value) => value is null ? "null" : Literal(value);

    private static string Literal(string value)
    {
        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }
}
