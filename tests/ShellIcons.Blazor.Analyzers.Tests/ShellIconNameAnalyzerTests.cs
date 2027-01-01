using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace ShellIcons.Blazor.Analyzers.Tests;

public class ShellIconNameAnalyzerTests
{
    [Theory]
    [InlineData("calender", "calendar")]            // typo
    [InlineData("hosue", "house")]                  // swapped letters
    [InlineData("ChevronRight", "chevron-right")]   // the component's name
    [InlineData("ChevronRightIcon", "chevron-right")]
    [InlineData("chevron_right", "chevron-right")]
    [InlineData("Calendar", "calendar")]            // names are case-sensitive
    public async Task UnknownName_Warns_AndSuggestsTheIcon(string name, string suggestion)
    {
        var d = Assert.Single(await Analyze($"""<ShellIcon Name="{name}" />"""));

        Assert.Equal(("SHELLICONS010", DiagnosticSeverity.Warning), (d.Id, d.Severity));
        Assert.Equal($"There is no icon named '{name}', so <ShellIcon> draws nothing. Did you mean '{suggestion}'?", d.GetMessage());
    }

    [Fact]
    public async Task UnknownName_WithNothingClose_GetsNoSuggestion() =>
        Assert.EndsWith("draws nothing.", Assert.Single(await Analyze("""<ShellIcon Name="flux-capacitor-3000" />""")).GetMessage());

    [Theory]
    [InlineData("calendar", "CalendarIcon")]
    [InlineData("trash-2", "TrashIcon")]                 // former name
    [InlineData("arrow-down-01", "ArrowDown01Icon")]     // spelling variant
    [InlineData("shell", "ShellIcons.Icons.Shell")]      // ShellIcon is the dispatcher itself
    public async Task KnownName_SuggestsTheTypedIcon_WithoutAWarning(string name, string component)
    {
        var d = Assert.Single(await Analyze($"""<ShellIcon Name="{name}" Size="16" />"""));

        Assert.Equal(("SHELLICONS011", DiagnosticSeverity.Info), (d.Id, d.Severity));
        Assert.Contains($"<{component} />", d.GetMessage());
    }

    [Theory]
    [InlineData("""<ShellIcon Name="@icon" />""")]
    [InlineData("""<ShellIcon Name=@icon />""")]
    [InlineData("""<ShellIcon Name="@(open ? "nope" : "nah")" />""")]
    [InlineData("""<ShellIcon Name="icon-@kind" />""")]
    [InlineData("""<ShellIcon Name="" />""")]
    [InlineData("""<ShellIcon @attributes="Extra" />""")]
    [InlineData("""<ShellIconButton Name="nope" />""")]
    [InlineData("""<MyIcon Name="nope" /><input name="nope">""")]
    [InlineData("""@* <ShellIcon Name="nope" /> *@ <!-- <ShellIcon Name="nope" /> -->""")]
    public async Task AnythingButALiteralName_IsLeftAlone(string razor) => Assert.Empty(await Analyze(razor));

    [Fact]
    public async Task OtherAttributes_DontHideTheName_AndThePositionIsExact()
    {
        const string razor = """
            <p>Icons</p>
            <ShellIcon Class="@(big ? "w-8 > 4" : "w-4")" Title='a "b" c'
                       onclick="@(() => Save("x"))"
                       Name="serch" />
            <ShellIcons.ShellIcon Name="hart"></ShellIcons.ShellIcon>
            """;
        var found = (await Analyze(razor)).OrderBy(d => d.Location.GetLineSpan().StartLinePosition.Line).ToArray();

        Assert.Equal(["serch", "hart"], found.Select(d => razor.ReplaceLineEndings("\n").Substring(d.Location.SourceSpan.Start, d.Location.SourceSpan.Length)));
        Assert.Equal([3, 4], found.Select(d => d.Location.GetLineSpan().StartLinePosition.Line));
        Assert.All(found, d => Assert.Equal("Pages/Home.razor", d.Location.GetLineSpan().Path));
    }

    [Fact]
    public async Task OnlyRazorFiles_AreRead() =>
        Assert.Empty(await Analyze("""<ShellIcon Name="nope" />""", "notes.txt"));

    private static async Task<ImmutableArray<Diagnostic>> Analyze(string content, string path = "Pages/Home.razor")
    {
        var compilation = CSharpCompilation.Create("App", options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            references: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        var options = new AnalyzerOptions([new RazorFile(path, content.ReplaceLineEndings("\n"))]);
        return await compilation.WithAnalyzers([new ShellIconNameAnalyzer()], options).GetAnalyzerDiagnosticsAsync();
    }

    private sealed class RazorFile(string path, string content) : AdditionalText
    {
        public override string Path => path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }
}
