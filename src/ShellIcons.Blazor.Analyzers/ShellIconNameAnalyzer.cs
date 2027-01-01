using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace ShellIcons.Blazor.Analyzers;

/// <summary>Checks the literal names of <c>&lt;ShellIcon Name="…" /&gt;</c> in .razor files at build time.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShellIconNameAnalyzer : DiagnosticAnalyzer
{
    private const string HelpLink = "https://github.com/shellui-dev/shell-icons/blob/main/src/ShellIcons.Blazor/README.md";

    internal static readonly DiagnosticDescriptor UnknownName = new(
        id: "SHELLICONS010",
        title: "Unknown icon name",
        messageFormat: "There is no icon named '{0}', so <ShellIcon> draws nothing.{1}",
        category: "ShellIcons",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    // Info: editors show it, builds don't. Only apps that are trimmed gain from it.
    internal static readonly DiagnosticDescriptor UseTypedIcon = new(
        id: "SHELLICONS011",
        title: "Use the typed icon",
        messageFormat: "<ShellIcon> keeps every icon in a trimmed app. For a fixed name, <{0} /> draws the same icon and keeps only that one.",
        category: "ShellIcons",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(UnknownName, UseTypedIcon);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        // The Razor SDK passes every .razor file to the compiler as an additional file.
        context.RegisterAdditionalFileAction(CheckFile);
    }

    private static void CheckFile(AdditionalFileAnalysisContext context)
    {
        if (!context.AdditionalFile.Path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)) return;
        if (context.AdditionalFile.GetText(context.CancellationToken) is not { } text) return;

        foreach (var (start, name) in RazorMarkup.LiteralNames(text.ToString()))
        {
            var span = new TextSpan(start, name.Length);
            var location = Location.Create(context.AdditionalFile.Path, span, text.Lines.GetLinePositionSpan(span));

            if (IconNames.TryGetComponent(name, out var component))
            {
                // `shell` has no ShellIcon component of its own: that's the dispatcher.
                var typed = component == "Shell" ? "ShellIcons.Icons.Shell" : component + "Icon";
                context.ReportDiagnostic(Diagnostic.Create(UseTypedIcon, location, typed));
            }
            else
            {
                var suggestion = IconNames.Suggest(name);
                context.ReportDiagnostic(Diagnostic.Create(UnknownName, location, name, suggestion is null ? "" : $" Did you mean '{suggestion}'?"));
            }
        }
    }
}
