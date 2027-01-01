# ShellIcons.Phosphor.Avalonia

[Phosphor](https://phosphoricons.com) icons for Avalonia: 1,512 icons, each in six weights, drawn as vectors. No icon font.

```bash
dotnet add package ShellIcons.Phosphor.Avalonia --prerelease
```

```xml
<Window xmlns:icons="https://shellicons.dev/avalonia">
    <icons:PhHeart />
    <icons:PhHeart Weight="Fill" Foreground="Crimson" />
    <icons:PhGear Weight="Duotone" Size="32" Title="Settings" />
    <icons:PhosphorIcon Kind="{Binding StatusIcon}" />
</Window>
```

Every icon is a control named `Ph` plus its Phosphor name: `arrow-right` is `<icons:PhArrowRight />`. The xmlns is the same as for the Lucide icons in `ShellIcons.Avalonia`, so one prefix reaches both sets.

## Weights

`Regular` (default), `Thin`, `Light`, `Bold`, `Fill` and `Duotone`. Duotone draws the outline over a 20% tint of the same color.

The weight is inherited, so you can set it once for a whole window or panel:

```xml
<StackPanel icons:PhosphorView.Weight="Bold">
    <icons:PhHouse /> <icons:PhBell /> <icons:PhHeart Weight="Fill" />
</StackPanel>
```

## Properties

| Property | Default | |
|---|---|---|
| `Weight` | `Regular` | Inherited from the parent |
| `Size` | `24` | Width and height |
| `Foreground` | the text color | Inherited from the parent |
| `Title` | – | Read by screen readers. Without it the icon is hidden from them |

`PhosphorIcon` shows an icon by its `PhosphorName`, for bindings; it keeps every icon in a trimmed app. The typed controls keep only the icons you use. `PhosphorCatalog` lists every icon with its tags and categories.

## License

MIT. The icons are by [Phosphor Icons](https://github.com/phosphor-icons/core), also MIT; see `NOTICE.md` in the package.
