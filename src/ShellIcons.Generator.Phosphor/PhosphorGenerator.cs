using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ShellIcons.Generator.Phosphor;

/* Generates the Phosphor packages from catalog/phosphor. The consuming project picks the target with
   <ShellIconsTarget>Blazor|Maui|Avalonia</ShellIconsTarget> (made visible via CompilerVisibleProperty). */
[Generator]
public sealed class PhosphorGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor FailedDescriptor = new(
        id: "SHELLICONS007",
        title: "Phosphor icons not generated",
        messageFormat: "The Phosphor icons were not generated: {0}",
        category: "ShellIcons",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context.AdditionalTextsProvider
            .Where(t => t.Path.Replace('\\', '/').Contains("/catalog/phosphor/"))
            .Select((t, ct) => new KeyValuePair<string, string>(t.Path, t.GetText(ct)?.ToString() ?? string.Empty))
            .Collect();

        var target = context.AnalyzerConfigOptionsProvider.Select((options, _) =>
            options.GlobalOptions.TryGetValue("build_property.ShellIconsTarget", out var value) ? value.Trim() : string.Empty);

        context.RegisterSourceOutput(files.Combine(target), (ctx, input) => Emit(ctx, input.Left, input.Right));
    }

    private static void Emit(SourceProductionContext ctx, ImmutableArray<KeyValuePair<string, string>> files, string target)
    {
        try
        {
            var icons = PhosphorCatalog.Read(files);
            var sources = target switch
            {
                "Blazor" => BlazorEmitter.Emit(icons),
                "Maui" => XamlEmitter.Emit("ShellIcons.Phosphor.Maui", icons),
                "Avalonia" => XamlEmitter.Emit("ShellIcons.Phosphor.Avalonia", icons),
                _ => throw new InvalidOperationException($"<ShellIconsTarget> must be Blazor, Maui or Avalonia, not '{target}'."),
            };
            foreach (var source in sources) ctx.AddSource(source.Key, SourceText.From(source.Value, Encoding.UTF8));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ctx.ReportDiagnostic(Diagnostic.Create(FailedDescriptor, Location.None, ex.Message));
        }
    }
}
