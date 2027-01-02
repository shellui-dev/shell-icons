using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using ShellIcons.Phosphor.Avalonia;
using SkiaSharp;

namespace ShellIcons.Avalonia.Tests;

public class PhosphorTests
{
    private const int Cell = 32;
    private const int Columns = 42;

    /* Draws a whole weight with the controls and again with Skia's own SVG path reader from the vendored
       data, and compares every icon: catches a misread path, a missing layer or a wrong tint. */
    [AvaloniaTheory]
    [InlineData(PhosphorWeight.Thin)]
    [InlineData(PhosphorWeight.Light)]
    [InlineData(PhosphorWeight.Regular)]
    [InlineData(PhosphorWeight.Bold)]
    [InlineData(PhosphorWeight.Fill)]
    [InlineData(PhosphorWeight.Duotone)]
    public void EveryIcon_LooksLikeTheSvg(PhosphorWeight weight)
    {
        var lines = File.ReadAllLines(Path.Combine(CatalogDir(), weight.ToString().ToLowerInvariant() + ".txt"))
            .Select(l => l.Split('\t')).ToArray();
        Assert.Equal(PhosphorCatalog.Count, lines.Length);

        int width = Columns * Cell, height = (lines.Length + Columns - 1) / Columns * Cell;
        var canvas = new Canvas();
        PhosphorView.SetWeight(canvas, weight);
        for (var i = 0; i < lines.Length; i++)
        {
            var icon = new PhosphorIcon { Kind = Enum.Parse<PhosphorName>(lines[i][0].Replace("-", ""), ignoreCase: true), Size = Cell, Foreground = Brushes.Black };
            Canvas.SetLeft(icon, i % Columns * Cell);
            Canvas.SetTop(icon, i / Columns * Cell);
            canvas.Children.Add(icon);
        }

        using var frame = Capture(canvas, width, height);
        Save(frame, $"phosphor-{weight.ToString().ToLowerInvariant()}.png");
        using var stream = new MemoryStream();
        frame.Save(stream, PngBitmapEncoderOptions.Default);
        using var actual = SKBitmap.Decode(stream.ToArray());
        using var expected = DrawSvg(lines, width, height);

        var different = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            double sum = 0, ink = 0;
            for (var y = 0; y < Cell; y++)
                for (var x = 0; x < Cell; x++)
                {
                    int px = i % Columns * Cell + x, py = i / Columns * Cell + y;
                    int a = actual.GetPixel(px, py).Red, e = expected.GetPixel(px, py).Red;
                    sum += Math.Abs(a - e);
                    ink += 255 - e;
                }
            // The two smooth edges a little differently: up to 2.4% on hairlines at this size, under 2% at 96px.
            if (ink == 0 || sum / ink > 0.03) different.Add($"{lines[i][0]} ({sum / ink:P1} of its ink)");
        }
        Assert.True(different.Count == 0, $"{different.Count} icons differ: " + string.Join(", ", different.Take(20)));
    }

    [AvaloniaFact]
    public void Xaml_OnePrefixReachesBothSets_AndWeightIsInherited()
    {
        var panel = (StackPanel)AvaloniaRuntimeXamlLoader.Load("""
            <StackPanel xmlns="https://github.com/avaloniaui" xmlns:icons="https://shellicons.dev/avalonia" icons:PhosphorView.Weight="Bold">
              <icons:Heart />
              <icons:PhHeart />
              <icons:PhHeart Weight="Duotone" Size="48" Title="Like" />
              <icons:PhosphorIcon Kind="ArrowRight" />
            </StackPanel>
            """, typeof(PhosphorView).Assembly);

        var icons = panel.Children.OfType<PhosphorView>().ToArray();
        Assert.Equal([PhosphorWeight.Bold, PhosphorWeight.Duotone, PhosphorWeight.Bold], icons.Select(i => i.Weight));
        Assert.Equal([PhosphorName.Heart, PhosphorName.Heart, PhosphorName.ArrowRight], icons.Select(i => i.IconName));
        Assert.Equal([false, true, false], icons.Select(i => i.Layers.Any(l => l.Soft)));
    }

    [AvaloniaFact]
    public void Kind_None_DrawsNothing()
    {
        using var frame = Capture(new PhosphorIcon { Foreground = Brushes.Black }, 24, 24);
        using var stream = new MemoryStream();
        frame.Save(stream, PngBitmapEncoderOptions.Default);
        using var bitmap = SKBitmap.Decode(stream.ToArray());
        Assert.All(bitmap.Pixels, p => Assert.Equal(255, p.Red));
    }

    [AvaloniaFact]
    public void ContactSheet_ForEyeballing()
    {
        PhosphorName[] names =
        [
            PhosphorName.House, PhosphorName.Heart, PhosphorName.Bell, PhosphorName.ShoppingCart, PhosphorName.Gear,
            PhosphorName.Camera, PhosphorName.ChartPie, PhosphorName.Lightning, PhosphorName.Rocket, PhosphorName.Cat,
        ];
        var sheet = new StackPanel { Spacing = 14, Margin = new global::Avalonia.Thickness(24, 20) };
        foreach (var weight in new[] { PhosphorWeight.Thin, PhosphorWeight.Light, PhosphorWeight.Regular, PhosphorWeight.Bold, PhosphorWeight.Fill, PhosphorWeight.Duotone })
        {
            var row = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal, Spacing = 20 };
            PhosphorView.SetWeight(row, weight);
            row.Children.Add(new TextBlock { Text = weight.ToString(), Width = 80, Foreground = Brushes.Gray, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center });
            foreach (var name in names)
                row.Children.Add(new PhosphorIcon { Kind = name, Size = 44, Foreground = new ImmutableSolidColorBrush(weight == PhosphorWeight.Duotone ? Colors.RoyalBlue : Colors.Black) });
            sheet.Children.Add(row);
        }
        using var frame = Capture(sheet, 780, 390);
        Save(frame, "phosphor-weights.png");
    }

    private static SKBitmap DrawSvg(string[][] lines, int width, int height)
    {
        var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        for (var i = 0; i < lines.Length; i++)
        {
            canvas.Save();
            canvas.Translate(i % Columns * Cell, i / Columns * Cell);
            canvas.Scale(Cell / 256f);
            foreach (var layer in lines[i].Skip(1))
            {
                using var path = SKPath.ParseSvgPathData(layer.TrimStart('~'));
                path.FillType = SKPathFillType.Winding;
                using var paint = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(layer[0] == '~' ? (byte)51 : (byte)255) };
                canvas.DrawPath(path, paint);
            }
            canvas.Restore();
        }
        return bitmap;
    }

    private static WriteableBitmap Capture(Control content, int width, int height)
    {
        var window = new Window { Width = width, Height = height, Background = Brushes.White, Content = content };
        window.Show();
        var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame rendered.");
        window.Close();
        return frame;
    }

    private static void Save(WriteableBitmap frame, string fileName)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "renders");
        Directory.CreateDirectory(dir);
        frame.Save(Path.Combine(dir, fileName), PngBitmapEncoderOptions.Default);
    }

    private static string CatalogDir()
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "catalog", "phosphor"))) root = Path.GetDirectoryName(root)!;
        return Path.Combine(root, "catalog", "phosphor");
    }
}
