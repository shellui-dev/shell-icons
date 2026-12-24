using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using Xunit;

namespace ShellIcons.Maui.XamlOnly.Tests;

public partial class CompiledPage : ContentView
{
    public CompiledPage() => InitializeComponent();
}

public class XamlOnlyTests
{
    // Release builds compile XAML. Without the reference, the build fails with "Cannot resolve type".
    [Fact]
    public void CompiledXaml_FindsIcons() =>
        Assert.Equal("ShellIcons.Maui.Icons.House", new CompiledPage().Content.GetType().FullName);

    // Debug builds read XAML at runtime. Without the reference, the app crashes when the page opens.
    [Fact]
    public void RuntimeXaml_FindsIcons()
    {
        var view = new ContentView().LoadFromXaml("""
            <ContentView xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:icons="https://shellicons.dev/maui">
                <icons:House />
            </ContentView>
            """);
        Assert.Equal("ShellIcons.Maui.Icons.House", view.Content.GetType().FullName);
    }
}
