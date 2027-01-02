using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ShellIcons.Generator.Xaml;

namespace ShellIcons.Generator.Phosphor;

// Typed controls (<icons:PhHeart />), the PhosphorName enum and the data behind the PhosphorIcon control.
internal static class XamlEmitter
{
    public static IEnumerable<KeyValuePair<string, string>> Emit(string ns, PhosphorIcon[] icons)
    {
        yield return new("PhosphorWeight.g.cs", SharedEmitter.Weight(ns));
        yield return new("PhosphorCatalog.g.cs", SharedEmitter.Catalog(ns, icons, CatalogKeys.Enum));
        yield return new("PhosphorName.g.cs", Names(ns, icons));
        yield return new("PhosphorData.g.cs", Data(ns, icons));
        foreach (var icon in icons) yield return new($"Icons/{icon.Id}.g.cs", Control(ns, icon));
    }

    private static string Control(string ns, PhosphorIcon icon) => SharedEmitter.Header + $$"""
        namespace {{ns}};

        /// <summary>Phosphor icon <c>{{icon.Id}}</c>. Carries its own path data, so unused icons are trimmed.</summary>
        public sealed class Ph{{icon.Pascal}} : PhosphorView
        {
        {{SharedEmitter.Utf8Switch(icon, Layers)}}
            /// <summary>Creates the <c>{{icon.Id}}</c> icon.</summary>
            public Ph{{icon.Pascal}}() : base(PhosphorName.{{icon.Pascal}}) { }

            /// <inheritdoc />
            private protected override global::System.ReadOnlySpan<byte> GetData(PhosphorWeight weight) => Data(weight);
        }

        """;

    // One line per layer; a soft one starts with ~.
    private static string Layers(Layer[] layers) =>
        string.Join("\n", layers.Select(l => (l.Soft ? "~" : "") + PathNormalizer.NormalizePathData(l.Data)));

    private static string Names(string ns, PhosphorIcon[] icons)
    {
        var sb = new StringBuilder(SharedEmitter.Header);
        sb.Append($"namespace {ns};\n\n");
        sb.Append("/// <summary>Every Phosphor icon, for the <c>PhosphorIcon</c> control. PascalCase of the id (<c>arrow-right</c> → <c>ArrowRight</c>).</summary>\n");
        sb.Append("/// <remarks>A name keeps its value in every version. The values have no order.</remarks>\n");
        sb.Append("public enum PhosphorName\n{\n    /// <summary>No icon: renders nothing.</summary>\n    None = 0,\n");
        foreach (var icon in icons)
            sb.Append($"    /// <summary><c>{icon.Id}</c>.</summary>\n    {icon.Pascal} = {StableValue.Of(icon.Pascal)},\n");
        sb.Append("}\n");
        return sb.ToString();
    }

    private static string Data(string ns, PhosphorIcon[] icons)
    {
        var sb = new StringBuilder(SharedEmitter.Header);
        sb.Append($"namespace {ns};\n\n// Icons by name, for the PhosphorIcon control. Referencing it keeps every icon.\n");
        sb.Append("internal static class PhosphorData\n{\n");
        sb.Append("    public static global::System.ReadOnlySpan<byte> Get(PhosphorName name, PhosphorWeight weight) => name switch\n    {\n");
        foreach (var icon in icons)
            sb.Append($"        PhosphorName.{icon.Pascal} => Ph{icon.Pascal}.Data(weight),\n");
        sb.Append("        _ => default,\n    };\n}\n");
        return sb.ToString();
    }
}
