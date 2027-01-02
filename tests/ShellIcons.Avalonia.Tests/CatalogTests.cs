namespace ShellIcons.Avalonia.Tests;

public class CatalogTests
{
    // ShellUI Native's interim icon set; every one must keep resolving after it switches to this package.
    private const string NativeIcons =
        "Check X Plus Minus Search Filter Settings SlidersHorizontal Pencil Trash Trash2 Copy Clipboard Save Download Upload " +
        "Share Share2 ExternalLink Link RefreshCw RotateCcw Undo2 Redo2 LogIn LogOut Send Paperclip ChevronDown ChevronUp " +
        "ChevronLeft ChevronRight ChevronsUpDown ChevronsLeft ChevronsRight ArrowLeft ArrowRight ArrowUp ArrowDown ArrowUpRight " +
        "Menu Ellipsis EllipsisVertical GripVertical House LayoutDashboard PanelLeft Info CircleAlert CircleCheck CircleX " +
        "CircleHelp TriangleAlert Ban Loader LoaderCircle Bell Circle CirclePlus Dot User Users UserPlus Lock LockOpen Key " +
        "Shield Eye EyeOff Mail Inbox Archive MessageCircle Phone Calendar Clock Globe MapPin Image File FileText Folder Tag " +
        "Bookmark Heart Star ThumbsUp ShoppingCart CreditCard DollarSign Activity TrendingUp ChartColumn Zap Sparkles Command " +
        "Terminal Code Moon Sun Monitor Smartphone Laptop Wifi Camera Mic Play Pause Volume2 Lightbulb";

    [Fact]
    public void Enum_HasEveryIcon_PlusNone()
    {
        Assert.True(IconCatalog.Count > 2000, $"catalog has {IconCatalog.Count} icons");
        Assert.Equal(IconCatalog.Count, IconCatalog.All.Count);
        Assert.Equal(0, (int)IconName.None);
    }

    // Compilers copy enum values into calling assemblies, so these must never change between versions.
    [Fact]
    public void EnumValues_ComeFromTheName()
    {
        Assert.Equal(892515067, (int)IconName.House);
        Assert.Equal(725260258, (int)IconName.ChevronRight);
#pragma warning disable CS0618 // a former name keeps the value it had as an icon
        Assert.Equal(393544629, (int)IconName.Trash2);
#pragma warning restore CS0618

        var values = Enum.GetNames<IconName>().Select(n => (int)Enum.Parse<IconName>(n)).ToList();
        Assert.Equal(values.Count, values.Distinct().Count());
    }

#pragma warning disable CS0618 // former names are [Obsolete]
    [Fact]
    public void FormerNames_ResolveToTheRenamedIcon()
    {
        Assert.Equal(IconName.Trash, IconData.Resolve(IconName.Trash2));
        Assert.Equal(IconName.Funnel, IconCatalog.Get(IconName.Filter).Name);
        Assert.Equal(IconData.Get(IconName.CircleQuestionMark), IconData.Get(IconName.CircleHelp));
        Assert.DoesNotContain(IconCatalog.All, i => i.Name == IconName.Trash2);
    }

    [Fact]
    public void FormerNames_AreObsolete_AndNameTheReplacement()
    {
        var field = typeof(IconName).GetField(nameof(IconName.Trash2))!;
        var obsolete = Assert.Single(field.GetCustomAttributes(typeof(ObsoleteAttribute), false).Cast<ObsoleteAttribute>());
        Assert.Equal("Lucide renamed 'trash-2' to 'trash'. Use IconName.Trash.", obsolete.Message);
    }
#pragma warning restore CS0618

    [Fact]
    public void Tags_ExpandLucideDirectives()
    {
        // alarm-clock-check: "$extends:alarm-clock" + "$group:check" in the sidecar.
        var info = IconCatalog.Get(IconName.AlarmClockCheck);
        Assert.Contains("done", info.Tags);
        Assert.Contains("wake-up", info.Tags);
        Assert.Contains(IconCatalog.Get(IconName.AlarmClock).Tags[0], info.Tags);
        Assert.NotEmpty(info.Categories);

        Assert.DoesNotContain(IconCatalog.All, i => i.Tags.Concat(i.Categories).Any(t => t.StartsWith("$extends:") || t.StartsWith("$group:")));
    }

    [Fact]
    public void Enum_CoversShellUINativeIcons()
    {
        var names = NativeIcons.Split(' ');
        Assert.Equal(110, names.Length);
        Assert.All(names, n => Assert.True(Enum.TryParse<IconName>(n, out _), n));
    }

    [Theory]
    [InlineData("chevron-right", IconName.ChevronRight)]
    [InlineData("ChevronRight", IconName.ChevronRight)]
    [InlineData("CHEVRON-RIGHT", IconName.ChevronRight)]
    [InlineData("  zap ", IconName.Zap)]
    [InlineData("home", IconName.House)]          // Lucide alias: home was renamed to house
    [InlineData("trash-2", IconName.Trash)]       // renamed in Lucide 1.x
    [InlineData("Trash2", IconName.Trash)]
    [InlineData("filter", IconName.Funnel)]
    [InlineData("letters", IconName.Letters)]     // letters and letter-s differ only by case
    [InlineData("LetterS", IconName.LetterS)]
    [InlineData("Letters", IconName.Letters)]
    public void TryParse_ResolvesIdsNamesAndAliases(string input, IconName expected)
    {
        Assert.True(IconCatalog.TryParse(input, out var name));
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-icon")]
    public void TryParse_Unknown_ReturnsFalse(string? input)
    {
        Assert.False(IconCatalog.TryParse(input, out var name));
        Assert.Equal(IconName.None, name);
    }

    [Fact]
    public void TryParse_CanonicalIdBeatsAnotherIconsAlias()
    {
        foreach (var info in IconCatalog.All)
        {
            Assert.True(IconCatalog.TryParse(info.Id, out var name));
            Assert.Equal(info.Name, name);
        }
    }

    [Fact]
    public void Get_ReturnsSidecarMetadata()
    {
        var house = IconCatalog.Get(IconName.House);

        Assert.Equal("house", house.Id);
        Assert.Equal("lucide", house.Source);
        Assert.Contains("home", house.Aliases);
        Assert.Contains("building", house.Tags);
        Assert.NotEmpty(house.Categories);
    }

    [Fact]
    public void Get_None_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IconCatalog.Get(IconName.None));
    }

    [Fact]
    public void Search_RanksIdMatchesFirst_ThenOtherMatches()
    {
        var results = IconCatalog.Search("cart").ToList();

        Assert.Contains(results, r => r.Name == IconName.ShoppingCart);
        var firstNonIdMatch = results.FindIndex(r => !r.Id.Contains("cart"));
        var lastIdMatch = results.FindLastIndex(r => r.Id.Contains("cart"));
        Assert.True(firstNonIdMatch == -1 || lastIdMatch < firstNonIdMatch);
    }

    [Fact]
    public void Search_PutsTheExactIdFirst() => Assert.Equal(IconName.Heart, IconCatalog.Search("heart").First().Name);

    [Fact]
    public void KnownIcon_ChevronRight_ExactPath()
    {
        Assert.Equal(("M 9 18 L 15 12 L 9 6", (string?)null), IconData.Get(IconName.ChevronRight));
    }

    [Fact]
    public void EveryIcon_HasATypedControl()
    {
        var typed = typeof(IconView).Assembly.GetTypes()
            .Where(t => t.Namespace == "ShellIcons.Avalonia.Icons" && t.IsPublic)
            .ToList();

        // Former names included, all straight from IconView: a base type that changes with a rename breaks the API.
        Assert.Equal(Enum.GetNames<IconName>().Where(n => n != "None").Order(), typed.Select(t => t.Name).Order());
        Assert.All(typed, t => Assert.Equal(typeof(IconView), t.BaseType));
    }
}
