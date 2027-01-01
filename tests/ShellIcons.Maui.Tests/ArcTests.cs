using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace ShellIcons.Maui.Tests;

// MAUI's ArcSegment gives NaN for tiny arcs, and Android then drops the whole icon, so arcs become Bézier curves.
public class ArcTests
{
    [Fact]
    public void EveryIcon_GivesMauiAPathItCanDraw_AtEverySize()
    {
        var broken = new List<string>();
        foreach (var size in new double[] { 8, 12, 16, 20, 24, 32, 48 })
        {
            var icon = new Icon { Size = size };
            foreach (var info in IconCatalog.All)
            {
                icon.Name = info.Name;
                IEnumerable<Path> paths = icon.Content is Grid grid ? grid.Children.Cast<Path>() : [(Path)icon.Content];
                if (!paths.Where(p => p.Data is not null).All(IsFinite)) broken.Add($"{info.Id} at {size}");
            }
        }
        Assert.True(broken.Count == 0, $"{broken.Count} icons can't be drawn: {string.Join(", ", broken.Take(30))}");
    }

    // The four arcs from (1, 0) to (0, 1) with radius 1: the sweep flag picks the side, the large flag the long way round.
    [Theory]
    [InlineData("0 1", 0, 0, 1)]
    [InlineData("0 0", 1, 1, 1)]
    [InlineData("1 1", 1, 1, 3)]
    [InlineData("1 0", 0, 0, 3)]
    public void Arc_FollowsTheCircleItsFlagsPick(string flags, double cx, double cy, int quarters)
    {
        foreach (var scale in new[] { 0.01, 1, 40 })
        {
            var figure = IconGeometry.Parse($"M 1 0 A 1 1 0 {flags} 0 1", scale).Figures[0];

            Assert.Equal(quarters, figure.Segments.Count);
            Assert.Equal(new Point(0, scale), ((BezierSegment)figure.Segments[^1]).Point3);
            foreach (var p in Samples(figure))
                Assert.InRange(Math.Sqrt(Math.Pow(p.X / scale - cx, 2) + Math.Pow(p.Y / scale - cy, 2)), 0.9995, 1.0005);
        }
    }

    [Fact]
    public void Arc_WithRotationAndTwoRadii_StaysOnTheEllipse()
    {
        // Half of a 3×1 ellipse around the origin, turned 30°.
        var (sin, cos) = Math.SinCos(Math.PI / 6);
        var data = FormattableString.Invariant($"M {3 * cos} {3 * sin} A 3 1 30 0 1 {-3 * cos} {-3 * sin}");

        foreach (var p in Samples(IconGeometry.Parse(data).Figures[0]))
        {
            double x = cos * p.X + sin * p.Y, y = cos * p.Y - sin * p.X;
            Assert.InRange(x * x / 9 + y * y, 0.999, 1.001);
            Assert.True(y > -1e-6, "went round the other side");
        }
    }

    // iOS shows a faint ring inside a dot whose outline is stroked as curves.
    [Fact]
    public void Arc_TighterThanTheStroke_IsDrawnAsShortLines()
    {
        foreach (var scale in new[] { 0.5, 1, 4 })
        {
            var half = IconGeometry.Parse("M 1 0.5 A 0.5 0.5 0 0 1 0 0.5", scale).Figures[0].Segments;

            Assert.Equal(8, half.Count);
            Assert.All(half.Cast<LineSegment>(), l =>
                Assert.Equal(0.5, Math.Sqrt(Math.Pow(l.Point.X / scale - 0.5, 2) + Math.Pow(l.Point.Y / scale - 0.5, 2)), 6));
        }
    }

    private static IEnumerable<Point> Samples(PathFigure figure)
    {
        var from = figure.StartPoint;
        foreach (var b in figure.Segments.Cast<BezierSegment>())
        {
            for (var t = 0d; t <= 1; t += 0.125)
            {
                double u = 1 - t, a = u * u * u, c = 3 * u * u * t, d = 3 * u * t * t, e = t * t * t;
                yield return new Point(
                    a * from.X + c * b.Point1.X + d * b.Point2.X + e * b.Point3.X,
                    a * from.Y + c * b.Point1.Y + d * b.Point2.Y + e * b.Point3.Y);
            }
            from = b.Point3;
        }
    }

    private static bool IsFinite(Path path) => path.GetPath().Points.All(p => float.IsFinite(p.X) && float.IsFinite(p.Y));
}
