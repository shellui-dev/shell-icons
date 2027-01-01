# ShellIcons.Phosphor.Maui

[Phosphor](https://phosphoricons.com) icons for .NET MAUI: 1,512 icons, each in six weights, as native shapes. No icon font.

```bash
dotnet add package ShellIcons.Phosphor.Maui --prerelease
```

```xml
<ContentPage xmlns:icons="https://shellicons.dev/maui">
    <icons:PhHeart />
    <icons:PhHeart Weight="Fill" Color="Crimson" />
    <icons:PhGear Weight="Duotone" Size="32" Title="Settings" />
    <icons:PhosphorIcon Name="{Binding StatusIcon}" />
</ContentPage>
```

Every icon is a control named `Ph` plus its Phosphor name: `arrow-right` is `<icons:PhArrowRight />`. The xmlns is the same as for the Lucide icons in `ShellIcons.Maui`, so one prefix reaches both sets.

## Weights

`Regular` (default), `Thin`, `Light`, `Bold`, `Fill` and `Duotone`. Duotone draws the outline over a 20% tint of the same color.

Set the weight for the whole app with a style:

```xml
<Style TargetType="icons:PhosphorView" ApplyToDerivedTypes="True">
    <Setter Property="Weight" Value="Bold" />
</Style>
```

## Properties

| Property | Default | |
|---|---|---|
| `Weight` | `Regular` | One of the six weights |
| `Size` | `24` | Width and height |
| `Color` | black, or white in dark theme | |
| `Title` | – | Read by screen readers. Without it the icon is hidden from them |

`PhosphorIcon` shows an icon by its `PhosphorName`, for bindings; it keeps every icon in a trimmed app. The typed controls keep only the icons you use. `PhosphorCatalog` lists every icon with its tags and categories.

Needs .NET 10 and MAUI 10.0.20 or later.

## License

MIT. The icons are by [Phosphor Icons](https://github.com/phosphor-icons/core), also MIT; see `NOTICE.md` in the package.
