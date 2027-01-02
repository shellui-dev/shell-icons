using Avalonia;

namespace ShellIcons.Phosphor.Avalonia;

/// <summary>
/// Renders any Phosphor icon by <see cref="PhosphorName"/>, so an icon can be a property value or binding.
/// Keeps every icon; typed controls (<c>&lt;icons:PhHeart /&gt;</c>) trim better.
/// </summary>
public sealed class PhosphorIcon : PhosphorView
{
    /// <summary>The icon to show. <see cref="PhosphorName.None"/> renders nothing.</summary>
    /// <remarks>Called <c>Kind</c> because Avalonia's <c>Name</c> is already the element name.</remarks>
    public static readonly StyledProperty<PhosphorName> KindProperty =
        AvaloniaProperty.Register<PhosphorIcon, PhosphorName>(nameof(Kind));

    static PhosphorIcon()
    {
        AffectsRender<PhosphorIcon>(KindProperty);
        KindProperty.Changed.AddClassHandler<PhosphorIcon>((icon, e) => icon.IconName = e.GetNewValue<PhosphorName>());
    }

    /// <summary>Creates an empty icon.</summary>
    public PhosphorIcon() : base(PhosphorName.None) { }

    /// <inheritdoc cref="KindProperty"/>
    public PhosphorName Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <inheritdoc/>
    private protected override ReadOnlySpan<byte> GetData(PhosphorWeight weight) => PhosphorData.Get(IconName, weight);
}
