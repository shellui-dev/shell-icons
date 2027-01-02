namespace ShellIcons.Avalonia.Tests;

public class PublicApiTests
{
    [Fact]
    public void ShellIconsAvalonia_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.Avalonia.IconView).Assembly);

    [Fact]
    public void PhosphorAvalonia_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.Phosphor.Avalonia.PhosphorView).Assembly);
}
