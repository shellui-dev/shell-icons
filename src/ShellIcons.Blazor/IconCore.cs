using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ShellIcons;

/// <summary>
/// Base class for every Lucide icon: a stroke on the 24×24 grid. Icon subclasses only supply the
/// inner shape markup via <see cref="SvgIcon.EmitChildren"/>.
/// </summary>
public abstract class IconCore : SvgIcon
{
    // Which of the defaultable parameters the icon set itself; the rest come from an enclosing IconDefaults.
    private bool _strokeWidthSet;
    private bool _absoluteStrokeSet;

    /// <summary>Stroke width of the icon. Default 2 (matches Lucide).</summary>
    [Parameter] public double StrokeWidth { get; set; } = 2;

    /// <summary>When true, keeps the stroke width consistent regardless of <see cref="SvgIcon.Size"/> (Lucide's <c>absoluteStrokeWidth</c>).</summary>
    [Parameter] public bool AbsoluteStroke { get; set; }

    private double EffectiveStrokeWidth => _strokeWidthSet ? StrokeWidth : Defaults?.StrokeWidth ?? StrokeWidth;

    private bool EffectiveAbsoluteStroke => _absoluteStrokeSet ? AbsoluteStroke : Defaults?.AbsoluteStroke ?? AbsoluteStroke;

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        _strokeWidthSet = parameters.TryGetValue<double>(nameof(StrokeWidth), out _);
        _absoluteStrokeSet = parameters.TryGetValue<bool>(nameof(AbsoluteStroke), out _);
        return base.SetParametersAsync(parameters);
    }

    /// <inheritdoc />
    protected override void AddSvgAttributes(RenderTreeBuilder builder)
    {
        builder.AddAttribute(4, "viewBox", "0 0 24 24");
        builder.AddAttribute(5, "fill", "none");
        builder.AddAttribute(6, "stroke", "currentColor");
        builder.AddAttribute(7, "stroke-width", ComputeStrokeWidth(EffectiveSize));
        builder.AddAttribute(8, "stroke-linecap", "round");
        builder.AddAttribute(9, "stroke-linejoin", "round");
    }

    private string ComputeStrokeWidth(string size)
    {
        var strokeWidth = EffectiveStrokeWidth;
        if (!EffectiveAbsoluteStroke)
            return strokeWidth.ToString(CultureInfo.InvariantCulture);

        if (double.TryParse(size, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s > 0)
        {
            var scaled = strokeWidth * 24d / s;
            return scaled.ToString("0.###", CultureInfo.InvariantCulture);
        }

        return strokeWidth.ToString(CultureInfo.InvariantCulture);
    }
}
