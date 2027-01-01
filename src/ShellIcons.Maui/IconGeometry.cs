using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace ShellIcons.Maui;

/* Walks the generator's pre-normalized path data (no SVG parsing, no PathGeometryConverter).
   Geometry is built at the icon's size and cached, so every control showing the same icon at the
   same size shares one geometry. */
internal static class IconGeometry
{
    private static readonly ConcurrentDictionary<(string Data, double Scale), Geometry> Cache = new();

    public static Geometry? Get(string? data, double scale = 1) =>
        string.IsNullOrEmpty(data) ? null : Cache.GetOrAdd((data, scale), static key => Parse(key.Data, key.Scale));

    internal static PathGeometry Parse(string data, double scale = 1)
    {
        var geometry = new PathGeometry();
        var tokens = data.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        PathFigure? figure = null;
        var subpathStart = Point.Zero;
        var current = Point.Zero;
        var i = 0;

        while (i < tokens.Length)
        {
            var command = tokens[i++];
            switch (command)
            {
                case "M":
                    subpathStart = ReadPoint(tokens, ref i, scale);
                    figure = NewFigure(geometry, subpathStart);
                    current = subpathStart;
                    break;

                case "L":
                    current = ReadPoint(tokens, ref i, scale);
                    Current(geometry, ref figure, subpathStart).Segments.Add(new LineSegment(current));
                    break;

                case "C":
                {
                    var target = Current(geometry, ref figure, subpathStart);
                    target.Segments.Add(new BezierSegment(ReadPoint(tokens, ref i, scale), ReadPoint(tokens, ref i, scale), current = ReadPoint(tokens, ref i, scale)));
                    break;
                }

                case "Q":
                {
                    var target = Current(geometry, ref figure, subpathStart);
                    target.Segments.Add(new QuadraticBezierSegment(ReadPoint(tokens, ref i, scale), current = ReadPoint(tokens, ref i, scale)));
                    break;
                }

                case "A":
                {
                    var target = Current(geometry, ref figure, subpathStart);
                    var size = new Size(ReadDouble(tokens, ref i) * scale, ReadDouble(tokens, ref i) * scale);
                    var rotation = ReadDouble(tokens, ref i);
                    var isLargeArc = tokens[i++] == "1";
                    var sweep = tokens[i++] == "1";
                    var end = ReadPoint(tokens, ref i, scale);
                    AddArc(target.Segments, current, end, size, rotation, isLargeArc, sweep, scale);
                    current = end;
                    break;
                }

                case "Z":
                    if (figure is not null) figure.IsClosed = true;
                    current = subpathStart;
                    // A command after Z without an M starts a new sub-path at the closed one's start.
                    figure = null;
                    break;

                default:
                    throw new FormatException($"Unexpected token '{command}' in icon path data.");
            }
        }

        return geometry;
    }

    /* Adds an SVG arc as Bézier curves, one per quarter turn at most. MAUI's own ArcSegment gives NaN for
       arcs shorter than about 0.8 units, and Android then drops the whole path. */
    private static void AddArc(PathSegmentCollection segments, Point start, Point end, Size radii, double rotation, bool isLargeArc, bool sweep, double scale)
    {
        // Centre and angles from the endpoints: SVG 1.1, appendix F.6.5.
        var (sin, cos) = Math.SinCos(rotation * Math.PI / 180);
        double dx = (start.X - end.X) / 2, dy = (start.Y - end.Y) / 2;
        double x = cos * dx + sin * dy, y = cos * dy - sin * dx;
        double rx = radii.Width, ry = radii.Height;

        // The generator makes the radii long enough; rounding can leave a half circle's a hair short.
        var spread = x * x / (rx * rx) + y * y / (ry * ry);
        var offset = Math.Sqrt(Math.Max(0, 1 / spread - 1)) * (isLargeArc == sweep ? -1 : 1);
        double cx = offset * rx * y / ry, cy = -offset * ry * x / rx;

        var from = Math.Atan2((y - cy) / ry, (x - cx) / rx);
        var turn = Math.Atan2((-y - cy) / ry, (-x - cx) / rx) - from;
        if (sweep && turn < 0) turn += 2 * Math.PI;
        else if (!sweep && turn > 0) turn -= 2 * Math.PI;

        Point OnPage(double px, double py) => new(
            cos * (cx + rx * px) - sin * (cy + ry * py) + (start.X + end.X) / 2,
            sin * (cx + rx * px) + cos * (cy + ry * py) + (start.Y + end.Y) / 2);

        /* Arcs tighter than half the default stroke, such as dots, become short lines, 16 to a circle: stroking
           them as curves leaves a faint ring inside the dot on iOS. */
        var tight = Math.Max(rx, ry) < scale * 0.99;
        var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(turn) / (Math.PI / (tight ? 8 : 2)) - 1e-6));
        var step = turn / count;
        var handle = 4d / 3 * Math.Tan(step / 4);
        for (var n = 0; n < count; n++)
        {
            var (sin1, cos1) = Math.SinCos(from + n * step);
            var (sin2, cos2) = Math.SinCos(from + (n + 1) * step);
            var point = n == count - 1 ? end : OnPage(cos2, sin2);
            segments.Add(tight
                ? new LineSegment(point)
                : new BezierSegment(OnPage(cos1 - handle * sin1, sin1 + handle * cos1), OnPage(cos2 + handle * sin2, sin2 - handle * cos2), point));
        }
    }

    private static PathFigure Current(PathGeometry geometry, ref PathFigure? figure, Point subpathStart) =>
        figure ??= NewFigure(geometry, subpathStart);

    private static PathFigure NewFigure(PathGeometry geometry, Point start)
    {
        var figure = new PathFigure { StartPoint = start, IsClosed = false, IsFilled = true };
        geometry.Figures.Add(figure);
        return figure;
    }

    private static Point ReadPoint(string[] tokens, ref int i, double scale) =>
        new(ReadDouble(tokens, ref i) * scale, ReadDouble(tokens, ref i) * scale);

    private static double ReadDouble(string[] tokens, ref int i) =>
        double.Parse(tokens[i++], NumberStyles.Float, CultureInfo.InvariantCulture);
}
