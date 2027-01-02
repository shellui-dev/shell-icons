using System.Text;
using Microsoft.Maui.Controls.Shapes;
using ShellIcons.Maui;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace ShellIcons.Phosphor.Maui;

/// <summary>
/// Base control for every Phosphor icon: one native filled <see cref="Path"/> per shape, on Phosphor's 256×256 grid.
/// </summary>
public abstract class PhosphorView : ContentView
{
    private const double GridUnits = 256;
    private const double SoftOpacity = 0.2;

    /// <summary>Width and height in device-independent units. Default 24.</summary>
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(PhosphorView), 24d, propertyChanged: (b, _, _) => ((PhosphorView)b).Draw());

    /// <summary>The style of the icon. Default <see cref="PhosphorWeight.Regular"/>. To set it for a whole page or app, use a <c>Style</c> for <c>PhosphorView</c> with <c>ApplyToDerivedTypes</c>.</summary>
    public static readonly BindableProperty WeightProperty = BindableProperty.Create(
        nameof(Weight), typeof(PhosphorWeight), typeof(PhosphorView), PhosphorWeight.Regular, propertyChanged: (b, _, _) => ((PhosphorView)b).Draw());

    /// <summary>Fill color. When null the icon is black in light theme and white in dark.</summary>
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(PhosphorView), null, propertyChanged: (b, _, _) => ((PhosphorView)b).ApplyColor());

    /// <summary>Accessible description. When null the icon is decorative and hidden from screen readers.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(PhosphorView), null, propertyChanged: (b, _, _) => ((PhosphorView)b).ApplyTitle());

    private readonly Grid _layers = new() { InputTransparent = true };

    private protected PhosphorView(PhosphorName iconName)
    {
        IconName = iconName;
        Content = _layers;

        // Icons are decoration for hit testing: a tap lands on the button or row hosting them.
        InputTransparent = true;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;

        Draw();
        ApplyTitle();
    }

    /// <summary>The icon this control currently shows.</summary>
    public PhosphorName IconName { get; private protected set; }

    /// <inheritdoc cref="SizeProperty"/>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="WeightProperty"/>
    public PhosphorWeight Weight
    {
        get => (PhosphorWeight)GetValue(WeightProperty);
        set => SetValue(WeightProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public Color? Color
    {
        get => (Color?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="TitleProperty"/>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The icon's paths in a weight, as UTF-8: one per line, <c>~</c> before a duotone tint.</summary>
    private protected abstract ReadOnlySpan<byte> GetData(PhosphorWeight weight);

    private protected void Draw()
    {
        var size = Size;
        WidthRequest = size;
        HeightRequest = size;

        _layers.Children.Clear();
        var data = GetData(Weight);
        if (data.IsEmpty || size <= 0) return;

        foreach (var line in Encoding.UTF8.GetString(data).Split('\n'))
        {
            var geometry = (PathGeometry)IconGeometry.Get(line.TrimStart('~'), size / GridUnits)!;
            // SVG's fill rule; MAUI's default is even-odd. Today's icons look the same with both.
            geometry.FillRule = FillRule.Nonzero;
            _layers.Children.Add(new Path
            {
                Data = geometry,
                // Aspect=None keeps icons on the shared grid; Uniform would scale each to its own bounds.
                Aspect = Stretch.None,
                StrokeThickness = 0,
                Opacity = line[0] == '~' ? SoftOpacity : 1,
                WidthRequest = size,
                HeightRequest = size,
                InputTransparent = true,
            });
        }
        ApplyColor();
    }

    private void ApplyColor()
    {
        foreach (var path in _layers.Children.Cast<Path>())
        {
            path.RemoveBinding(Shape.FillProperty);
            if (Color is { } color) path.Fill = new SolidColorBrush(color);
            else path.SetAppTheme<Brush>(Shape.FillProperty, Brush.Black, Brush.White);
        }
    }

    private void ApplyTitle()
    {
        SemanticProperties.SetDescription(this, Title);
        AutomationProperties.SetIsInAccessibleTree(this, Title is not null);
    }
}
