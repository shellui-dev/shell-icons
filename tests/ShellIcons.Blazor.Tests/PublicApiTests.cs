namespace ShellIcons.Blazor.Tests;

public class PublicApiTests
{
    [Fact]
    public void ShellIconsBlazor_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.IconCore).Assembly);

    [Fact]
    public void PhosphorBlazor_HasOnlyTheIntendedApi() => ShellIcons.Tests.PublicApiText.Verify(typeof(ShellIcons.Phosphor.PhosphorIcon).Assembly);
}
