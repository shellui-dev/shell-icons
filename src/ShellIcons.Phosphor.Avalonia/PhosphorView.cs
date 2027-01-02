using System.Collections.Concurrent;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace ShellIcons.Phosphor.Avalonia;

/// <summary>
/// Base control for every Phosphor icon: filled shapes on Phosphor's 256×256 grid, scaled to <see cref="Size"/>.
/// </summary>
public abstract class PhosphorView : Control
{
    private const double GridUnits = 256;
    private const double SoftOpacity = 0.2;

    // One set of geometries per icon and weight, shared by every control that shows it.
    private static readonly ConcurrentDictionary<(PhosphorName, PhosphorWeight), (Geometry Shape, bool Soft)[]> Cache = new();

    /// <summary>Width and height in device-independent units. Default 24.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<PhosphorView, double>(nameof(Size), 24d);

    /// <summary>The style of the icon. Inherited, so setting it on a panel (<c>icons:PhosphorView.Weight="Bold"</c>) sets it for every icon inside.</summary>
    public static readonly AttachedProperty<PhosphorWeight> WeightProperty =
        AvaloniaProperty.RegisterAttached<PhosphorView, Control, PhosphorWeight>("Weight", inherits: true);

    /// <summary>Fill brush. Inherited, so an icon takes its parent's text color by default.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<PhosphorView>();

    /// <summary>Accessible name. When null the icon is decorative and hidden from screen readers.</summary>
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PhosphorView, string?>(nameof(Title));

    static PhosphorView()
    {
        AffectsMeasure<PhosphorView>(SizeProperty);
        AffectsRender<PhosphorView>(SizeProperty, WeightProperty, ForegroundProperty);

        // Icons are decoration for hit testing: a click lands on the button or row hosting them.
        IsHitTestVisibleProperty.OverrideDefaultValue<PhosphorView>(false);
        HorizontalAlignmentProperty.OverrideDefaultValue<PhosphorView>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<PhosphorView>(VerticalAlignment.Center);
        AutomationProperties.AccessibilityViewProperty.OverrideDefaultValue<PhosphorView>(AccessibilityView.Raw);

        TitleProperty.Changed.AddClassHandler<PhosphorView>((icon, _) => icon.ApplyTitle());
    }

    private protected PhosphorView(PhosphorName iconName) => IconName = iconName;

    /// <summary>The icon this control currently shows.</summary>
    public PhosphorName IconName { get; private protected set; }

    /// <inheritdoc cref="SizeProperty"/>
    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="WeightProperty"/>
    public PhosphorWeight Weight
    {
        get => GetValue(WeightProperty);
        set => SetValue(WeightProperty, value);
    }

    /// <inheritdoc cref="ForegroundProperty"/>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <inheritdoc cref="TitleProperty"/>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets the weight set on, or inherited by, a control.</summary>
    public static PhosphorWeight GetWeight(Control control) => control.GetValue(WeightProperty);

    /// <summary>Sets the weight of every Phosphor icon inside a control.</summary>
    public static void SetWeight(Control control, PhosphorWeight weight) => control.SetValue(WeightProperty, weight);

    /// <summary>The icon's paths in a weight, as UTF-8: one per line, <c>~</c> before a duotone tint.</summary>
    private protected abstract ReadOnlySpan<byte> GetData(PhosphorWeight weight);

    internal (Geometry Shape, bool Soft)[] Layers
    {
        get
        {
            var key = (IconName, Weight);
            return Cache.TryGetValue(key, out var layers) ? layers : Cache.GetOrAdd(key, Parse(GetData(Weight)));
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = Math.Max(0, Size);
        return new Size(size, size);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        if (Size <= 0 || Foreground is not { } brush) return;

        using (context.PushTransform(Matrix.CreateScale(Size / GridUnits, Size / GridUnits)))
        {
            foreach (var (shape, soft) in Layers)
            {
                using (context.PushOpacity(soft ? SoftOpacity : 1))
                    context.DrawGeometry(brush, null, shape);
            }
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new PhosphorAutomationPeer(this);

    private static (Geometry, bool)[] Parse(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty) return [];
        var lines = Encoding.UTF8.GetString(data).Split('\n');
        // F1 is SVG's nonzero fill rule; Avalonia's default is even-odd. Today's icons look the same with both.
        return Array.ConvertAll(lines, line => ((Geometry)StreamGeometry.Parse("F1 " + line.TrimStart('~')), line[0] == '~'));
    }

    private void ApplyTitle()
    {
        AutomationProperties.SetName(this, Title);
        AutomationProperties.SetAccessibilityView(this, Title is null ? AccessibilityView.Raw : AccessibilityView.Content);
    }

    private sealed class PhosphorAutomationPeer(PhosphorView owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
    }
}
