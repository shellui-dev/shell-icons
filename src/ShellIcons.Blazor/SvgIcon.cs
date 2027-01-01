using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ShellIcons;

/// <summary>
/// Base class for every icon of every set: the &lt;svg&gt; root, size, class, accessibility and
/// <see cref="IconDefaults"/>. <see cref="IconCore"/> adds the stroke of the Lucide icons.
/// </summary>
public abstract class SvgIcon : ComponentBase
{
    private static int _idCounter;
    private string? _titleId;

    // Whether the icon set its own size; otherwise it comes from an enclosing IconDefaults.
    private bool _sizeSet;

    /// <summary>Width and height of the rendered SVG. Any valid SVG size string: <c>"24"</c>, <c>"1.5em"</c>, <c>"100%"</c>. Default <c>"24"</c>.</summary>
    [Parameter] public string Size { get; set; } = "24";

    /// <summary>CSS class forwarded to the &lt;svg&gt; element.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Accessible title. When set, the icon is announced by screen readers via &lt;title&gt; + <c>role="img"</c> + <c>aria-labelledby</c>. When null, the icon is decorative and gets <c>aria-hidden="true"</c>.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>
    /// Extra attributes forwarded to the root &lt;svg&gt; (e.g. <c>style</c>, <c>data-*</c>). Pass handlers
    /// without the <c>@</c> — <c>onclick="@(() => Handler())"</c> — or put them on a wrapping <c>&lt;button&gt;</c>.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter] private protected IconDefaultValues? Defaults { get; set; }

    private protected string EffectiveSize => _sizeSet ? Size : Defaults?.Size ?? Size;

    /// <summary>Kebab-case catalog name for this icon (e.g. <c>"chevron-right"</c>).</summary>
    protected abstract string IconName { get; }

    /// <summary>Adds the attributes that depend on the icon set: <c>viewBox</c>, <c>fill</c>, <c>stroke</c>… Use sequence numbers 4 to 9.</summary>
    protected abstract void AddSvgAttributes(RenderTreeBuilder builder);

    /// <summary>Emit the inner shape markup for the icon (one or more &lt;path&gt;/&lt;circle&gt;/etc. elements).</summary>
    protected abstract void EmitChildren(RenderTreeBuilder builder, int seq);

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        // Every render passes the icon's full parameter set, so absence means "not set here".
        _sizeSet = parameters.TryGetValue<string>(nameof(Size), out _);
        return base.SetParametersAsync(parameters);
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var size = EffectiveSize;
        var cssClass = IconDefaultValues.JoinClasses(Defaults?.Class, Class);

        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "xmlns", "http://www.w3.org/2000/svg");
        builder.AddAttribute(2, "width", size);
        builder.AddAttribute(3, "height", size);
        AddSvgAttributes(builder);

        if (cssClass is not null)
            builder.AddAttribute(10, "class", cssClass);

        if (Title is not null)
        {
            _titleId ??= $"shellicon-{Interlocked.Increment(ref _idCounter):x}";
            builder.AddAttribute(11, "role", "img");
            builder.AddAttribute(12, "aria-labelledby", _titleId);
        }
        else
        {
            builder.AddAttribute(13, "aria-hidden", "true");
        }

        if (AdditionalAttributes is not null)
        {
            ThrowOnEventDirectiveMisuse(AdditionalAttributes);
            builder.AddMultipleAttributes(14, AdditionalAttributes);
        }

        if (Title is not null)
        {
            builder.OpenElement(15, "title");
            builder.AddAttribute(16, "id", _titleId);
            builder.AddContent(17, Title);
            builder.CloseElement();
        }

        EmitChildren(builder, 18);

        builder.CloseElement();
    }

    /* On a component, Razor passes @onclick="Save" as a string attribute named "@onclick";
       the browser's setAttribute rejects that name and the render batch fails. */
    private void ThrowOnEventDirectiveMisuse(IReadOnlyDictionary<string, object> attributes)
    {
        foreach (var key in attributes.Keys)
        {
            if (key.StartsWith("@on", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"'{key}' on icon '{IconName}' has no effect: on a component Razor passes it as a plain string, " +
                    $"not an event handler. Put the handler on a wrapping <button {key}=\"…\"> (recommended for accessibility), " +
                    $"or pass it without the @: {key[1..]}=\"@(() => Handler())\".");
            }
        }
    }
}
