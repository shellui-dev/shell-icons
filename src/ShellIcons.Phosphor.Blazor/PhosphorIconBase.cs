using System.Collections.Concurrent;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ShellIcons.Phosphor;

/// <summary>
/// Base class for every Phosphor icon: filled shapes on Phosphor's 256×256 grid, in the text color.
/// Size and class also come from an enclosing <see cref="IconDefaults"/>, the weight from <see cref="PhosphorDefaults"/>.
/// </summary>
public abstract class PhosphorIconBase : SvgIcon
{
    // Decoded once per icon and weight, then shared by every instance.
    private static readonly ConcurrentDictionary<(string Icon, PhosphorWeight Weight), string> Decoded = new();

    private bool _weightSet;

    /// <summary>The style of the icon. Default <see cref="PhosphorWeight.Regular"/>, or the one from an enclosing <see cref="PhosphorDefaults"/>.</summary>
    [Parameter] public PhosphorWeight Weight { get; set; }

    [CascadingParameter] private PhosphorDefaultValues? PhosphorDefaults { get; set; }

    /// <summary>The icon's SVG markup in a weight, as UTF-8.</summary>
    private protected abstract ReadOnlySpan<byte> GetMarkup(PhosphorWeight weight);

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        _weightSet = parameters.TryGetValue<PhosphorWeight>(nameof(Weight), out _);
        return base.SetParametersAsync(parameters);
    }

    /// <inheritdoc />
    protected override void AddSvgAttributes(RenderTreeBuilder builder)
    {
        builder.AddAttribute(4, "viewBox", "0 0 256 256");
        builder.AddAttribute(5, "fill", "currentColor");
    }

    /// <inheritdoc />
    protected override void EmitChildren(RenderTreeBuilder builder, int seq)
    {
        var weight = _weightSet ? Weight : PhosphorDefaults?.Weight ?? Weight;
        var key = (IconName, weight);
        if (!Decoded.TryGetValue(key, out var markup))
        {
            var utf8 = GetMarkup(weight);
            if (utf8.IsEmpty) return; // an unknown name; not cached, or bad input would fill the cache
            markup = Decoded.GetOrAdd(key, Encoding.UTF8.GetString(utf8));
        }
        builder.AddMarkupContent(seq, markup);
    }
}
