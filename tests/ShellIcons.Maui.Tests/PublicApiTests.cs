namespace ShellIcons.Maui.Tests;

public class PublicApiTests
{
    [Fact]
    public void ShellIconsMaui_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.Maui.IconView).Assembly);

    [Fact]
    public void PhosphorMaui_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.Phosphor.Maui.PhosphorView).Assembly);
}
