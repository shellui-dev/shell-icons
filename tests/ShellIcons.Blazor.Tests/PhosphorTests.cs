using Bunit;
using Microsoft.AspNetCore.Components;
using ShellIcons.Phosphor;

namespace ShellIcons.Blazor.Tests;

public class PhosphorTests : IDisposable
{
    private readonly TestContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact]
    public void TypedIcon_RendersFilledPathsOnPhosphorsGrid()
    {
        var svg = _ctx.RenderComponent<PhHeart>().Find("svg");

        Assert.Equal("0 0 256 256", svg.GetAttribute("viewBox"));
        Assert.Equal("currentColor", svg.GetAttribute("fill"));
        Assert.Equal("24", svg.GetAttribute("width"));
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.False(svg.HasAttribute("stroke"));
        Assert.Single(svg.Children, c => c.LocalName == "path");
    }

    // The files are what Phosphor published, so every icon must come out as the same paths.
    [Theory]
    [InlineData(PhosphorWeight.Thin)]
    [InlineData(PhosphorWeight.Light)]
    [InlineData(PhosphorWeight.Regular)]
    [InlineData(PhosphorWeight.Bold)]
    [InlineData(PhosphorWeight.Fill)]
    [InlineData(PhosphorWeight.Duotone)]
    public void EveryIcon_RendersItsPathsFromTheCatalog(PhosphorWeight weight)
    {
        var lines = File.ReadAllLines(Path.Combine(CatalogDir(), weight.ToString().ToLowerInvariant() + ".txt"));
        Assert.Equal(PhosphorCatalog.Count, lines.Length);

        var icon = _ctx.RenderComponent<PhosphorIcon>();
        foreach (var fields in lines.Select(l => l.Split('\t')))
        {
            icon.SetParametersAndRender(p => p.Add(x => x.Name, fields[0]).Add(x => x.Weight, weight));
            var expected = string.Concat(fields.Skip(1).Select(d =>
                d[0] == '~' ? $"<path d=\"{d[1..]}\" opacity=\"0.2\"/>" : $"<path d=\"{d}\"/>"));
            Assert.Contains(">" + expected + "</svg>", icon.Markup);
        }
    }

    [Fact]
    public void Weight_ComesFromTheIcon_ThenPhosphorDefaults_ThenRegular()
    {
        var page = _ctx.Render(b =>
        {
            b.OpenComponent<PhosphorDefaults>(0);
            b.AddAttribute(1, "Weight", PhosphorWeight.Bold);
            b.AddAttribute(2, "ChildContent", (RenderFragment)(c =>
            {
                c.OpenComponent<PhHeart>(0);
                c.CloseComponent();
                c.OpenComponent<PhHeart>(1);
                c.AddAttribute(2, "Weight", PhosphorWeight.Regular);
                c.CloseComponent();
                c.AddContent(3, PhIcon.Heart());
                c.AddContent(4, PhIcon.Heart(PhosphorWeight.Fill));
            }));
            b.CloseComponent();
        });

        string Heart(PhosphorWeight w) => _ctx.RenderComponent<PhHeart>(p => p.Add(x => x.Weight, w)).Find("svg").InnerHtml;
        Assert.Equal(
            [Heart(PhosphorWeight.Bold), Heart(PhosphorWeight.Regular), Heart(PhosphorWeight.Bold), Heart(PhosphorWeight.Fill)],
            page.FindAll("svg").Select(s => s.InnerHtml));
        Assert.Equal(Heart(PhosphorWeight.Regular), _ctx.RenderComponent<PhHeart>().Find("svg").InnerHtml);
    }

    [Fact]
    public void IconDefaults_SizeAndClass_ApplyToPhosphorIcons()
    {
        var page = _ctx.Render(b =>
        {
            b.OpenComponent<IconDefaults>(0);
            b.AddAttribute(1, "Size", "16");
            b.AddAttribute(2, "Class", "text-primary");
            b.AddAttribute(3, "ChildContent", (RenderFragment)(c =>
            {
                c.AddContent(0, PhIcon.Gear());
                c.AddContent(1, PhIcon.Gear(size: "32", cssClass: "spin", title: "Settings"));
            }));
            b.CloseComponent();
        });

        var icons = page.FindAll("svg");
        Assert.Equal(("16", "text-primary"), (icons[0].GetAttribute("width")!, icons[0].ClassName!));
        Assert.Equal(("32", "text-primary spin"), (icons[1].GetAttribute("width")!, icons[1].ClassName!));
        Assert.Equal("Settings", icons[1].QuerySelector("title")!.TextContent);
    }

    [Fact]
    public void Dispatcher_AcceptsFormerIds_AndDrawsNothingForUnknownOnes()
    {
        string Inner(string? name) => _ctx.RenderComponent<PhosphorIcon>(p => p.Add(x => x.Name, name!)).Find("svg").InnerHtml;

        Assert.Equal(_ctx.RenderComponent<PhPulse>().Find("svg").InnerHtml, Inner("activity"));
        Assert.Equal(string.Empty, Inner("not-an-icon"));
        Assert.Equal(string.Empty, Inner(null));
    }

    [Fact]
    public void Catalog_NamesMatchTheTypedIcons()
    {
        var assembly = typeof(PhHeart).Assembly;
        Assert.Equal(1512, PhosphorCatalog.Count);
        Assert.Equal(PhosphorCatalog.Count, PhosphorCatalog.All.Count);
        Assert.DoesNotContain(PhosphorCatalog.All, i => assembly.GetType("ShellIcons.Phosphor.Ph" + i.Name) is null);
    }

    [Theory]
    [InlineData("arrow-right")]
    [InlineData("ArrowRight")]
    [InlineData(" ARROW-RIGHT ")]
    public void Catalog_FindsAnIconByIdOrName(string value) => Assert.Equal("arrow-right", PhosphorCatalog.Get(value).Id);

    [Fact]
    public void Catalog_SearchesTags_AndFormerIds()
    {
        Assert.Equal("pulse", PhosphorCatalog.Get("activity").Id);
        Assert.Contains(PhosphorCatalog.Search("cog"), i => i.Id == "gear");
        Assert.Equal("heart", PhosphorCatalog.Search("heart").First().Id);
        Assert.Contains("maps & travel", PhosphorCatalog.All.SelectMany(i => i.Categories));
        Assert.Throws<ArgumentException>(() => PhosphorCatalog.Get("nope"));
        Assert.True(PhosphorCatalog.TryParse("Activity", out var id));
        Assert.Equal("pulse", id);
        Assert.False(PhosphorCatalog.TryParse("nope", out _));
    }

    private static string CatalogDir()
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "catalog", "phosphor"))) root = Path.GetDirectoryName(root)!;
        return Path.Combine(root, "catalog", "phosphor");
    }
}
