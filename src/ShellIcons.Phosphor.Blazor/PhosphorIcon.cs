using Microsoft.AspNetCore.Components;

namespace ShellIcons.Phosphor;

/// <summary>
/// Renders any Phosphor icon by id, e.g. <c>&lt;PhosphorIcon Name="arrow-right" /&gt;</c>. Former ids work too.
/// Keeps every icon in a trimmed app; prefer the typed components (<c>&lt;PhArrowRight /&gt;</c>) when the icon is known.
/// </summary>
public sealed class PhosphorIcon : PhosphorIconBase
{
    /// <summary>Kebab-case id of the icon, e.g. <c>"arrow-right"</c>. An unknown id draws nothing.</summary>
    [Parameter] public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    protected override string IconName => Name ?? string.Empty;

    /// <inheritdoc />
    private protected override ReadOnlySpan<byte> GetMarkup(PhosphorWeight weight) => PhosphorData.Get(Name, weight);
}
