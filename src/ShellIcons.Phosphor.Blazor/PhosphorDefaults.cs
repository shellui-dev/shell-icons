using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ShellIcons.Phosphor;

/// <summary>
/// Sets the weight of every Phosphor icon inside it. A weight set on an icon wins. Combine it with
/// <see cref="IconDefaults"/> for the size and class.
/// <code>
/// &lt;PhosphorDefaults Weight="PhosphorWeight.Duotone"&gt;
///     &lt;PhHouse /&gt; &lt;PhGear /&gt; &lt;PhHeart Weight="PhosphorWeight.Fill" /&gt;
/// &lt;/PhosphorDefaults&gt;
/// </code>
/// </summary>
public sealed class PhosphorDefaults : ComponentBase
{
    /// <summary>The weight for the icons inside.</summary>
    [Parameter, EditorRequired] public PhosphorWeight Weight { get; set; }

    /// <summary>The content whose icons take this weight.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<CascadingValue<PhosphorDefaultValues>>(0);
        builder.AddAttribute(1, nameof(CascadingValue<PhosphorDefaultValues>.Value), new PhosphorDefaultValues(Weight));
        builder.AddAttribute(2, nameof(CascadingValue<PhosphorDefaultValues>.ChildContent), ChildContent);
        builder.CloseComponent();
    }
}

internal sealed record PhosphorDefaultValues(PhosphorWeight Weight);
