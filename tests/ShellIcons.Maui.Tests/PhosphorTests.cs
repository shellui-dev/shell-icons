using Microsoft.Maui.Controls.Shapes;
using ShellIcons.Phosphor.Maui;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace ShellIcons.Maui.Tests;

public class PhosphorTests
{
    private static Path[] Layers(PhosphorView icon) => ((Grid)icon.Content).Children.Cast<Path>().ToArray();

    [Fact]
    public void Catalog_GivesTheEnumNameTheControlTakes()
    {
        Assert.Equal(PhosphorName.Gear, PhosphorCatalog.Get(PhosphorName.Gear).Name);
        Assert.Equal(PhosphorName.Heart, PhosphorCatalog.Search("heart").First().Name);
        Assert.True(PhosphorCatalog.TryParse("arrow-right", out var name));
        Assert.Equal(PhosphorName.ArrowRight, name);
        Assert.True(PhosphorCatalog.TryParse("activity", out name));
        Assert.Equal(PhosphorName.Pulse, name);
        Assert.False(PhosphorCatalog.TryParse("nope", out name));
        Assert.Equal(PhosphorName.None, name);
        Assert.Throws<ArgumentOutOfRangeException>(() => PhosphorCatalog.Get(PhosphorName.None));
    }

    [Theory]
    [InlineData(PhosphorWeight.Thin)]
    [InlineData(PhosphorWeight.Light)]
    [InlineData(PhosphorWeight.Regular)]
    [InlineData(PhosphorWeight.Bold)]
    [InlineData(PhosphorWeight.Fill)]
    [InlineData(PhosphorWeight.Duotone)]
    public void EveryIcon_DrawsFilledShapesOnItsGrid(PhosphorWeight weight)
    {
        var names = Enum.GetValues<PhosphorName>().Where(n => n != PhosphorName.None).ToArray();
        Assert.Equal(PhosphorCatalog.Count, names.Length);

        var icon = new PhosphorIcon { Size = 256, Weight = weight };
        foreach (var name in names)
        {
            icon.Name = name;
            var layers = Layers(icon);
            Assert.NotEmpty(layers);
            foreach (var layer in layers)
            {
                var geometry = Assert.IsType<PathGeometry>(layer.Data);
                Assert.Equal(FillRule.Nonzero, geometry.FillRule);
                Assert.All(geometry.Figures, f =>
                {
                    // Some of Phosphor's own drawings start up to one unit off the grid.
                    Assert.InRange(f.StartPoint.X, -1, 257);
                    Assert.InRange(f.StartPoint.Y, -1, 257);
                    // An open figure is filled as if it were closed, like in SVG (puzzle-piece in the fill weight).
                    Assert.True(f.IsFilled);
                });
            }
        }
    }

    // Android drops a path with NaN in it; see ArcTests.
    [Theory]
    [InlineData(PhosphorWeight.Thin)]
    [InlineData(PhosphorWeight.Light)]
    [InlineData(PhosphorWeight.Regular)]
    [InlineData(PhosphorWeight.Bold)]
    [InlineData(PhosphorWeight.Fill)]
    [InlineData(PhosphorWeight.Duotone)]
    public void EveryIcon_GivesMauiAPathItCanDraw(PhosphorWeight weight)
    {
        var broken = new List<string>();
        foreach (var size in new double[] { 12, 16, 24, 40 })
        {
            var icon = new PhosphorIcon { Size = size, Weight = weight };
            foreach (var info in PhosphorCatalog.All)
            {
                icon.Name = info.Name;
                var points = Layers(icon).SelectMany(l => l.GetPath().Points);
                if (!points.All(p => float.IsFinite(p.X) && float.IsFinite(p.Y))) broken.Add($"{info.Id} at {size}");
            }
        }
        Assert.True(broken.Count == 0, $"{broken.Count} icons can't be drawn: {string.Join(", ", broken.Take(30))}");
    }

    [Fact]
    public void Duotone_TintsTheBackLayer()
    {
        var icon = new PhHeart { Weight = PhosphorWeight.Duotone, Color = Colors.Crimson };

        Assert.Equal([0.2, 1], Layers(icon).Select(l => l.Opacity));
        Assert.All(Layers(icon), l => Assert.Equal(Colors.Crimson, ((SolidColorBrush)l.Fill).Color));

        icon.Weight = PhosphorWeight.Fill;
        var fill = Assert.Single(Layers(icon));
        Assert.Equal(1, fill.Opacity);
        Assert.Equal(Colors.Crimson, ((SolidColorBrush)fill.Fill).Color);
    }

    [Fact]
    public void Size_ScalesTheShapeAndTheControl()
    {
        var icon = new PhSquare { Size = 48 };
        var bounds = Layers(icon)[0];
        Assert.Equal((48, 48, 48, 48), (icon.WidthRequest, icon.HeightRequest, bounds.WidthRequest, bounds.HeightRequest));
        Assert.All(((PathGeometry)bounds.Data).Figures, f => Assert.InRange(f.StartPoint.X, 0, 48));
    }

    [Fact]
    public void Dispatcher_None_DrawsNothing_AndReloadsOnChange()
    {
        var icon = new PhosphorIcon();
        Assert.Empty(Layers(icon));

        icon.Name = PhosphorName.Heart;
        Assert.Equal(PhosphorName.Heart, icon.IconName);
        Assert.Same(Layers(new PhHeart())[0].Data, Layers(icon)[0].Data);

        icon.Name = PhosphorName.None;
        Assert.Empty(Layers(icon));
    }

    [Fact]
    public void Title_MakesTheIconAccessible()
    {
        Assert.False(AutomationProperties.GetIsInAccessibleTree(new PhHeart()));
        var icon = new PhHeart { Title = "Like" };
        Assert.True(AutomationProperties.GetIsInAccessibleTree(icon));
        Assert.Equal("Like", SemanticProperties.GetDescription(icon));
    }
}
