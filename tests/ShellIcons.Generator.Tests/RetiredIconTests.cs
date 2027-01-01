using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using ShellIcons.Generator.Xaml;

namespace ShellIcons.Generator.Tests;

// An icon in catalog/retired (Lucide removed it) keeps working on every target, with a warning.
public class RetiredIconTests
{
    private const string Message = "Lucide removed 'swiss-franc'. It still works, but the next major version of ShellIcons drops it.";

    private static readonly (string Path, string Content)[] Catalog =
    [
        ("/repo/catalog/lucide/icons/house.svg", Svg("M3 3h9")),
        ("/repo/catalog/lucide/icons/house.json", """{ "tags": ["home"], "categories": [], "aliases": [{ "name": "home", "deprecated": true }] }"""),
        ("/repo/catalog/retired/icons/swiss-franc.svg", Svg("M10 21V3h8")),
        ("/repo/catalog/retired/icons/swiss-franc.json", """{ "tags": ["money"], "categories": [], "aliases": [{ "name": "franc" }] }"""),
    ];

    [Fact]
    public void Blazor_RetiredIcon_IsObsolete_AndStillThere()
    {
        var assembly = CompileBlazor(Catalog);

        Assert.Equal(Message, ObsoleteMessage(assembly.GetType("ShellIcons.Icons.SwissFranc")!));
        Assert.Equal(Message, ObsoleteMessage(assembly.GetType("ShellIcons.SwissFrancIcon")!));
        Assert.Equal(Message, ObsoleteMessage(assembly.GetType("ShellIcons.Icon")!.GetMethod("SwissFranc")!));
        Assert.Null(ObsoleteMessage(assembly.GetType("ShellIcons.Icons.House")!));

        var names = (IEnumerable<string>)assembly.GetType("ShellIcons.ShellIcon")!.GetProperty("Names")!.GetValue(null)!;
        Assert.Contains("swiss-franc", names);
    }

    [Fact]
    public void Blazor_FormerNameOfARetiredIcon_WarnsAboutTheRemoval()
    {
        // Lucide doesn't mark `franc` deprecated, but the icon behind it is going away.
        Assert.Equal(Message, ObsoleteMessage(CompileBlazor(Catalog).GetType("ShellIcons.FrancIcon")!));
    }

    [Fact]
    public void Blazor_Catalog_FlagsRetiredIcons()
    {
        var catalog = CompileBlazor(Catalog).GetType("ShellIcons.IconCatalog")!;
        dynamic retired = catalog.GetMethod("Get")!.Invoke(null, ["swiss-franc"])!;
        dynamic house = catalog.GetMethod("Get")!.Invoke(null, ["house"])!;

        Assert.True(retired.IsRetired);
        Assert.Equal("lucide", retired.Source);
        Assert.False(house.IsRetired);

        var json = (string)catalog.GetMethod("ToJson")!.Invoke(null, null)!;
        Assert.Contains("\"aliases\":[\"franc\"],\"retired\":true}", json);
        Assert.Contains("\"aliases\":[\"home\"]}", json);
    }

    [Theory]
    [InlineData("Avalonia")]
    [InlineData("Maui")]
    public void Xaml_RetiredIcon_IsObsolete_AndKeepsItsValue(string target)
    {
        var assembly = CompileXaml(target, Catalog);
        var name = assembly.GetType($"ShellIcons.{target}.IconName")!;

        Assert.Equal(Message, ObsoleteMessage(assembly.GetType($"ShellIcons.{target}.Icons.SwissFranc")!));
        Assert.Equal(Message, ObsoleteMessage(name.GetField("SwissFranc")!));
        Assert.Equal(Message, ObsoleteMessage(name.GetField("Franc")!));
        Assert.Equal(StableValue.Of("SwissFranc"), (int)name.GetField("SwissFranc")!.GetRawConstantValue()!);

        dynamic info = assembly.GetType($"ShellIcons.{target}.IconCatalog")!.GetMethod("Get")!.Invoke(null, [Enum.Parse(name, "SwissFranc")])!;
        Assert.True(info.IsRetired);
        Assert.Equal("lucide", info.Source);
    }

    [Theory]
    [InlineData("lucide")]
    [InlineData("custom")]
    public void IconOfTheSameName_WinsOverTheRetiredOne(string pack)
    {
        // Whichever file the compiler passes first.
        (string, string) live = ($"/repo/catalog/{pack}/icons/swiss-franc.svg", Svg("M1 1h2"));
        foreach (var files in new[] { Catalog.Append(live), Catalog.Prepend(live) })
        {
            Assert.Null(ObsoleteMessage(CompileBlazor([.. files]).GetType("ShellIcons.Icons.SwissFranc")!));
            Assert.Null(ObsoleteMessage(CompileXaml("Avalonia", [.. files]).GetType("ShellIcons.Avalonia.Icons.SwissFranc")!));
        }
    }

    [Fact]
    public void RepoCatalog_HasNoRetiredIconThatLucideStillHas()
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "catalog", "lucide"))) root = Path.GetDirectoryName(root)!;

        var sidecars = Directory.GetFiles(Path.Combine(root, "catalog", "lucide", "icons"), "*.json")
            .Select(f => new KeyValuePair<string, string>(f, File.ReadAllText(f)));
        var known = IconMetadataReader.ReadCatalog(sidecars).SelectMany(i => i.Value.Aliases.Append(i.Key)).ToHashSet();
        var retired = Directory.GetFiles(Path.Combine(root, "catalog", "retired", "icons"), "*.svg").Select(f => Path.GetFileNameWithoutExtension(f)!);

        Assert.DoesNotContain(retired, known.Contains);
    }

    private static string Svg(string d) =>
        $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="{d}" /></svg>""";

    private static string? ObsoleteMessage(MemberInfo member) => member.GetCustomAttribute<ObsoleteAttribute>()?.Message;

    private static Assembly CompileBlazor((string, string)[] files)
    {
        var sources = Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(n => n.StartsWith("Blazor/", StringComparison.Ordinal))
            .Select(n => new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(n)!).ReadToEnd());
        return Compile(new IconGenerator().AsSourceGenerator(), string.Empty, files, sources);
    }

    // The controls need only their base class, so a stand-in replaces MAUI and Avalonia.
    private static Assembly CompileXaml(string target, (string, string)[] files) =>
        Compile(new XamlIconGenerator().AsSourceGenerator(), target, files,
            [$"namespace ShellIcons.{target}; public class IconView {{ protected IconView(IconName name, string stroke, string? fill) {{ }} }}"]);

    private static Assembly Compile(ISourceGenerator generator, string target, (string Path, string Content)[] files, IEnumerable<string> sources)
    {
        const string usings = "global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading; global using System.Threading.Tasks;";
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(p => Path.GetFileName(p) is var f && (f.StartsWith("System.", StringComparison.Ordinal) || f.StartsWith("Microsoft.AspNetCore.Components", StringComparison.Ordinal) || f == "netstandard.dll"))
            .Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("Icons" + Guid.NewGuid().ToString("N"),
            sources.Prepend(usings).Select(s => CSharpSyntaxTree.ParseText(s, parse)), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        CSharpGeneratorDriver.Create([generator], files.Select(f => new CatalogFile(f.Path, f.Content)), parse, new Options(target))
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        using var stream = new MemoryStream();
        var result = output.Emit(stream);
        // Warnings too: the generated code itself must not trip over the [Obsolete] icons.
        Assert.Empty(result.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning).Select(d => d.ToString()));
        return Assembly.Load(stream.ToArray());
    }

    private sealed class CatalogFile(string path, string content) : AdditionalText
    {
        public override string Path => path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }

    private sealed class Options(string target) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(target);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Values(string target) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, out string value)
            {
                value = target;
                return key == "build_property.ShellIconsTarget";
            }
        }
    }
}
