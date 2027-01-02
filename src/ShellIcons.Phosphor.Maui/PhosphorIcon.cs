namespace ShellIcons.Phosphor.Maui;

/// <summary>
/// Renders any Phosphor icon by <see cref="PhosphorName"/>, so an icon can be a property value or binding.
/// Keeps every icon; typed controls (<c>&lt;icons:PhHeart /&gt;</c>) trim better.
/// </summary>
public sealed class PhosphorIcon : PhosphorView
{
    /// <summary>The icon to show. <see cref="PhosphorName.None"/> renders nothing.</summary>
    public static readonly BindableProperty NameProperty = BindableProperty.Create(
        nameof(Name), typeof(PhosphorName), typeof(PhosphorIcon), PhosphorName.None,
        propertyChanged: (b, _, n) =>
        {
            ((PhosphorIcon)b).IconName = (PhosphorName)n;
            ((PhosphorIcon)b).Draw();
        });

    /// <summary>Creates an empty icon.</summary>
    public PhosphorIcon() : base(PhosphorName.None) { }

    /// <inheritdoc cref="NameProperty"/>
    public PhosphorName Name
    {
        get => (PhosphorName)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <inheritdoc/>
    private protected override ReadOnlySpan<byte> GetData(PhosphorWeight weight) => PhosphorData.Get(IconName, weight);
}
