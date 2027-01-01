# ShellIcons.Phosphor.Blazor

[Phosphor](https://phosphoricons.com) icons for Blazor: 1,512 icons, each in six weights. Inline SVG, no JS, no CSS, no icon font.

```bash
dotnet add package ShellIcons.Phosphor.Blazor --prerelease
```

```razor
@using ShellIcons.Phosphor

<PhHeart />
<PhHeart Weight="PhosphorWeight.Fill" Class="text-red-500" />
<PhGear Weight="PhosphorWeight.Duotone" Size="32" Title="Settings" />
```

Every icon is a component named `Ph` plus its Phosphor name: `arrow-right` is `<PhArrowRight />`. The prefix keeps them apart from the Lucide icons in `ShellIcons.Blazor` and from your UI kit, so you can use both sets on one page.

## Weights

`Regular` (default), `Thin`, `Light`, `Bold`, `Fill` and `Duotone`. Duotone draws the outline over a 20% tint of the same color.

Set the weight once for a whole page or app:

```razor
<PhosphorDefaults Weight="PhosphorWeight.Bold">
    <PhHouse /> <PhBell /> <PhHeart Weight="PhosphorWeight.Fill" />
</PhosphorDefaults>
```

A weight on an icon wins. `<IconDefaults Size="16" Class="…">` from `ShellIcons` sets the size and class of Phosphor icons too.

## Parameters

| Parameter | Default | |
|---|---|---|
| `Weight` | `Regular` | One of the six weights |
| `Size` | `"24"` | Any SVG size: `"16"`, `"1.5em"` |
| `Class` | – | CSS class for the `<svg>` |
| `Title` | – | Read by screen readers. Without it the icon is hidden from them |

The color is the text color (`currentColor`). Other attributes, such as `style`, go to the `<svg>`.

## Icons as values

```razor
@PhIcon.Heart(PhosphorWeight.Fill, size: "16")     @* a RenderFragment, for component parameters *@
<PhosphorIcon Name="@item.Icon" />                  @* by id, when it's only known at runtime *@
```

`<PhosphorIcon>` keeps all icons in a trimmed app. The typed components and `PhIcon` keep only the icons you use, each with its six weights.

`PhosphorCatalog` lists every icon with its tags and categories, for icon pickers and search. It doesn't keep the icons themselves.

## License

MIT. The icons are by [Phosphor Icons](https://github.com/phosphor-icons/core), also MIT; see `NOTICE.md` in the package.
