using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ShellIcons.Generator.Phosphor;

// Typed components (<PhHeart />), the PhosphorIcon dispatcher and the PhIcon factory.
internal static class BlazorEmitter
{
    private const string Ns = "ShellIcons.Phosphor";

    public static IEnumerable<KeyValuePair<string, string>> Emit(PhosphorIcon[] icons)
    {
        yield return new("PhosphorWeight.g.cs", SharedEmitter.Weight(Ns));
        yield return new("PhosphorCatalog.g.cs", SharedEmitter.Catalog(Ns, icons, CatalogKeys.Id));
        yield return new("PhosphorData.g.cs", Data(icons));
        yield return new("PhIcon.g.cs", Factory(icons));
        foreach (var icon in icons) yield return new($"Icons/{icon.Id}.g.cs", Component(icon));
    }

    private static string Component(PhosphorIcon icon) => SharedEmitter.Header + $$"""
        namespace {{Ns}};

        /// <summary>Phosphor icon <c>{{icon.Id}}</c>.</summary>
        public sealed class Ph{{icon.Pascal}} : PhosphorIconBase
        {
        {{SharedEmitter.Utf8Switch(icon, Markup)}}
            /// <inheritdoc />
            protected override string IconName => "{{icon.Id}}";

            /// <inheritdoc />
            private protected override global::System.ReadOnlySpan<byte> GetMarkup(PhosphorWeight weight) => Data(weight);
        }

        """;

    private static string Markup(Layer[] layers) =>
        string.Concat(layers.Select(l => $"<path d=\"{l.Data}\"{(l.Soft ? " opacity=\"0.2\"" : "")}/>"));

    private static string Data(PhosphorIcon[] icons)
    {
        var sb = new StringBuilder(SharedEmitter.Header);
        sb.Append($"namespace {Ns};\n\n// Icons by id, for <PhosphorIcon Name=\"…\" />. Referencing it keeps every icon.\n");
        sb.Append("internal static class PhosphorData\n{\n");
        sb.Append("    public static global::System.ReadOnlySpan<byte> Get(string? id, PhosphorWeight weight) => id switch\n    {\n");
        var ids = new HashSet<string>(icons.Select(i => i.Id));
        foreach (var icon in icons)
        {
            var names = new[] { icon.Id }.Concat(icon.Aliases.Where(ids.Add)).Select(n => $"\"{n}\"");
            sb.Append($"        {string.Join(" or ", names)} => Ph{icon.Pascal}.Data(weight),\n");
        }
        sb.Append("        _ => default,\n    };\n}\n");
        return sb.ToString();
    }

    private static string Factory(PhosphorIcon[] icons)
    {
        const string parameters = "PhosphorWeight? weight = null, string size = \"24\", string? cssClass = null, string? title = null, global::System.Collections.Generic.IReadOnlyDictionary<string, object>? additionalAttributes = null";
        var sb = new StringBuilder(SharedEmitter.Header);
        sb.Append("using Microsoft.AspNetCore.Components;\n\n");
        sb.Append($"namespace {Ns};\n\n");
        sb.Append("/// <summary>Every Phosphor icon as a <see cref=\"RenderFragment\"/>, for icons as values: <c>@PhIcon.Heart(PhosphorWeight.Fill)</c>.</summary>\n");
        sb.Append("public static class PhIcon\n{\n");
        foreach (var icon in icons)
        {
            sb.Append($"    /// <summary>Renders the <c>{icon.Id}</c> icon.</summary>\n");
            sb.Append($"    public static RenderFragment {icon.Pascal}({parameters}) =>\n");
            sb.Append($"        PhosphorFragment.Create<Ph{icon.Pascal}>(weight, size, cssClass, title, additionalAttributes);\n\n");
        }
        sb.Append("}\n");
        return sb.ToString();
    }
}
