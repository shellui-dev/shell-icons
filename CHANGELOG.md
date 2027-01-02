# Changelog

All notable changes to the ShellIcons packages: `ShellIcons.Blazor`, `ShellIcons.Maui` and `ShellIcons.Avalonia`, and the same three for Phosphor (`ShellIcons.Phosphor.*`). MAUI and Avalonia are in preview.

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versioning follows [SemVer](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.5.0-beta.1] — 2027-01-02

A second icon set, **Phosphor**, and a fix for icons that were blank on Android. The Lucide icons are the same as in 0.4.0-beta.1.

### Breaking

- **MAUI, Avalonia: `IconView` can't be subclassed outside the package, and `Icon` is sealed.** Their constructors took our internal path format, which 1.0 would have frozen. Styles for `IconView` work as before. To draw your own icon, use a `Path`.
- **Blazor: the empty class `ShellIcons._Imports` is gone.** It was public by accident.

### Added

- **Phosphor icons**, in three new packages: `ShellIcons.Phosphor.Blazor`, `ShellIcons.Phosphor.Maui` and `ShellIcons.Phosphor.Avalonia`. 1,512 icons (Phosphor 2.1.1), each in six weights: thin, light, regular, bold, fill and duotone. Components are named `Ph…`, such as `<PhHeart Weight="PhosphorWeight.Fill" />`, so they don't clash with the Lucide icons and both sets work on one page. In MAUI and Avalonia they share the `https://shellicons.dev/…` xmlns with the Lucide icons.
- **Blazor: `SvgIcon`**, the base class both icon sets share. `IconCore` now derives from it. `<IconDefaults>` also sets the size and class of Phosphor icons.
- **Icons that Lucide removes keep working until our next major version.** They stay in every package and give an obsolete warning. `IconInfo.IsRetired` marks them, and `icons.json` has `"retired": true`, so icon pickers can leave them out. The exception is a logo Lucide removes for trademark reasons. No icon is retired yet.
- **Blazor: the build checks icon names.** `<ShellIcon Name="calender" />` used to draw nothing without telling you. Now it's a warning, `SHELLICONS010`, with the file, the line and the name you probably meant. It checks names written directly in `.razor` files, not ones from code (`Name="@icon"`).
- **Blazor: editors suggest the typed icon** (`SHELLICONS011`) for a fixed name, because `<ShellIcon>` keeps every icon in a trimmed app. It's a hint, not a build warning.

### Changed

- **`IconCatalog.Search` puts the exact id first**: `heart` now comes before `calendar-heart`.

### Fixed

- **MAUI: icons with tiny arcs were blank on Android.** At size 24 this hit 104 icons, `activity` and `camera-off` among them, and at size 16 it hit 280. MAUI turns very short arcs into invalid points, and Android then skips the whole path. `ShellIcons.Maui` now draws arcs as curves, so every icon shows at every size.

## [0.4.0-beta.1] — 2026-12-25

The catalog moves from Lucide 1.66.0 to **Lucide 1.96.0**: 2,212 icons, 197 of them new. Every icon name that worked in 0.3.0-alpha still works.

### Breaking

These change once, before the beta, so that later Lucide renames don't break anything. Recompile against this version; most code needs no edits.

- **MAUI, Avalonia: `IconName` values no longer depend on the catalog.** Icons were numbered in order, so every added icon shifted the numbers, and a library compiled against one version showed the wrong icons with the next. Each value now comes from the name and never changes. If you stored the numbers, store the id or name instead and read it with `IconCatalog.TryParse`.
- **Icon components and controls derive straight from `IconCore` / `IconView`, and are sealed.** `ChevronRightIcon` is no longer an `Icons.ChevronRight`, and `Trash2` no longer a `Trash`; a rename used to change those base types.
- **`IconCatalog.Count` is a property** instead of a constant, which kept the old number in code compiled earlier.

### Added

- **197 new icons** from Lucide 1.96.0, on every target.
- **Blazor: `icons.json`** ships in the package as a static asset at `_content/ShellIcons.Blazor/icons.json`: every icon's id, component name, tags, categories and former names, the same JSON as `IconCatalog.ToJson()`. Pages, docs sites and tools can fetch the icon list without any server code. A test fails if the file drifts from the catalog.

- **MAUI is checked on iOS.** A sample app runs on an iPhone simulator in CI: icons, dark mode and taps.

### Changed

- **40 icons have new names**, mostly `…-alert` → `…-exclamation-point` and `…-arrow-out-…` → `…-arrow-…-exit`. The old names still work. 27 of them give an obsolete warning that names the replacement; Lucide keeps the other 13, such as `triangle-alert` and `circle-alert`, as permanent aliases, so they don't warn. The full list is below.
- About 50 icons were visibly redrawn upstream, for example `bitcoin`, `link`, `send`, `route` and `cloud-upload`. They still show the same thing.
- `scripts/sync-lucide.ps1` unpacks only the folders it needs, which takes about a minute instead of many.
- **The public API is checked against the last release.** Packing each package now compares it with the version in `PackageValidationBaselineVersion` (0.3.0-alpha) on NuGet and fails if a public type or member was removed or changed. CI packs on every pull request, so a break shows up there.

### Fixed

- **Blazor WebAssembly and MAUI apps now ship only the icons they use.** The packages weren't marked as trimmable, so published apps kept the whole catalog. A WebAssembly app with three icons downloads 6 KB of ShellIcons instead of 345 KB (Brotli). `<ShellIcon Name="…">` still keeps every icon, because its names are only known at runtime.
- `IconCatalog.ToJson()` no longer uses reflection, so it works in trimmed apps.
- **MAUI: apps that use icons only in XAML work.** Unless the app's C# also mentioned ShellIcons, Release builds failed with `Cannot resolve type "https://shellicons.dev/maui:…"`, and Debug builds crashed when a page with icons opened. The package now adds the missing reference to your app.
- **MAUI: the package needs MAUI 10.0.20 or later**, not 10.0.110. The dependency used to be the newest version on the build machine.

<details>
<summary>All 40 renamed icons</summary>

| Before | Now | Old name warns |
|---|---|---|
| `accessibility` (`Accessibility`) | `person-wheelchair-mobility` (`PersonWheelchairMobility`) | yes |
| `badge-alert` (`BadgeAlert`) | `badge-exclamation-point` (`BadgeExclamationPoint`) | no |
| `battery-warning` (`BatteryWarning`) | `battery-exclamation-point` (`BatteryExclamationPoint`) | no |
| `bike` (`Bike`) | `person-cycling` (`PersonCycling`) | yes |
| `book-alert` (`BookAlert`) | `book-exclamation-point` (`BookExclamationPoint`) | no |
| `circle-alert` (`CircleAlert`) | `circle-exclamation-point` (`CircleExclamationPoint`) | no |
| `circle-arrow-out-down-left` (`CircleArrowOutDownLeft`) | `circle-arrow-down-left-exit` (`CircleArrowDownLeftExit`) | yes |
| `circle-arrow-out-down-right` (`CircleArrowOutDownRight`) | `circle-arrow-down-right-exit` (`CircleArrowDownRightExit`) | yes |
| `circle-arrow-out-up-left` (`CircleArrowOutUpLeft`) | `circle-arrow-up-left-exit` (`CircleArrowUpLeftExit`) | yes |
| `circle-arrow-out-up-right` (`CircleArrowOutUpRight`) | `circle-arrow-up-right-exit` (`CircleArrowUpRightExit`) | yes |
| `clock-alert` (`ClockAlert`) | `clock-exclamation-point` (`ClockExclamationPoint`) | no |
| `cloud-alert` (`CloudAlert`) | `cloud-exclamation-point` (`CloudExclamationPoint`) | no |
| `fold-horizontal` (`FoldHorizontal`) | `arrows-to-axis-dashed-vertical` (`ArrowsToAxisDashedVertical`) | yes |
| `fold-vertical` (`FoldVertical`) | `arrows-to-axis-dashed-horizontal` (`ArrowsToAxisDashedHorizontal`) | yes |
| `link-2` (`Link2`) | `link-horizontal` (`LinkHorizontal`) | yes |
| `link-2-off` (`Link2Off`) | `link-horizontal-off` (`LinkHorizontalOff`) | yes |
| `mail-warning` (`MailWarning`) | `mail-exclamation-point` (`MailExclamationPoint`) | no |
| `message-circle-warning` (`MessageCircleWarning`) | `message-circle-exclamation-point` (`MessageCircleExclamationPoint`) | no |
| `message-square-warning` (`MessageSquareWarning`) | `message-square-exclamation-point` (`MessageSquareExclamationPoint`) | no |
| `navigation-2` (`Navigation2`) | `navigation-vertical` (`NavigationVertical`) | yes |
| `navigation-2-off` (`Navigation2Off`) | `navigation-vertical-off` (`NavigationVerticalOff`) | yes |
| `octagon-alert` (`OctagonAlert`) | `octagon-exclamation-point` (`OctagonExclamationPoint`) | no |
| `person-standing` (`PersonStanding`) | `person-arms-spread` (`PersonArmsSpread`) | yes |
| `search-alert` (`SearchAlert`) | `search-exclamation-point` (`SearchExclamationPoint`) | no |
| `shield-alert` (`ShieldAlert`) | `shield-exclamation-point` (`ShieldExclamationPoint`) | no |
| `square-arrow-out-down-left` (`SquareArrowOutDownLeft`) | `square-arrow-down-left-exit` (`SquareArrowDownLeftExit`) | yes |
| `square-arrow-out-down-right` (`SquareArrowOutDownRight`) | `square-arrow-down-right-exit` (`SquareArrowDownRightExit`) | yes |
| `square-arrow-out-up-left` (`SquareArrowOutUpLeft`) | `square-arrow-up-left-exit` (`SquareArrowUpLeftExit`) | yes |
| `square-arrow-out-up-right` (`SquareArrowOutUpRight`) | `square-arrow-up-right-exit` (`SquareArrowUpRightExit`) | yes |
| `square-centerline-dashed-horizontal` (`SquareCenterlineDashedHorizontal`) | `square-axis-dashed-vertical` (`SquareAxisDashedVertical`) | yes |
| `square-centerline-dashed-vertical` (`SquareCenterlineDashedVertical`) | `square-axis-dashed-horizontal` (`SquareAxisDashedHorizontal`) | yes |
| `square-split-horizontal` (`SquareSplitHorizontal`) | `square-axis-vertical` (`SquareAxisVertical`) | yes |
| `square-split-vertical` (`SquareSplitVertical`) | `square-axis-horizontal` (`SquareAxisHorizontal`) | yes |
| `triangle-alert` (`TriangleAlert`) | `triangle-exclamation-point` (`TriangleExclamationPoint`) | no |
| `triangles-centerline-dashed-horizontal` (`TrianglesCenterlineDashedHorizontal`) | `carets-to-axis-dashed-horizontal` (`CaretsToAxisDashedHorizontal`) | yes |
| `triangles-centerline-dashed-vertical` (`TrianglesCenterlineDashedVertical`) | `carets-to-axis-dashed-vertical` (`CaretsToAxisDashedVertical`) | yes |
| `unfold-horizontal` (`UnfoldHorizontal`) | `arrows-from-axis-dashed-vertical` (`ArrowsFromAxisDashedVertical`) | yes |
| `unfold-vertical` (`UnfoldVertical`) | `arrows-from-axis-dashed-horizontal` (`ArrowsFromAxisDashedHorizontal`) | yes |
| `unlink` (`Unlink`) | `link-broken` (`LinkBroken`) | yes |
| `unlink-2` (`Unlink2`) | `link-horizontal-broken` (`LinkHorizontalBroken`) | yes |

</details>

## [0.3.0-alpha] — 2026-11-22

The catalog moves from Lucide 0.475.0 to **Lucide 1.66.0**: 2,015 icons, 547 of them new. Lucide 1.x renamed 69 icons ShellIcons shipped and removed 18; renamed icons keep working under their old names. Blazor also gets `<IconDefaults>` and the same `IconCatalog` as the XAML packages.

### Added

- **547 new icons** from Lucide 1.x, on every target.
- **Former names stay usable.** Every name Lucide lists as an alias of an icon (usually its name before a rename) gets the same forms as the icon: `<Trash2Icon />`, `<Trash2 />`, `@Icon.Trash2()`, `<ShellIcon Name="trash-2" />` in Blazor, and `IconName.Trash2` plus `<icons:Trash2 />` in MAUI and Avalonia. They render the renamed icon, and the ones Lucide marks deprecated are `[Obsolete]` with a message naming the replacement, so the compiler points at what to change. `IconName.Trash2` is hidden from IntelliSense, and the `Icon` control reports `IconName.Trash`.
- **Blazor: `<IconDefaults>`** sets `Size`, `StrokeWidth`, `AbsoluteStroke` and a `Class` for every icon inside it, so a toolbar or menu sizes its icons once. A value set on an icon wins, nested defaults override outer ones, and classes add up. The dispatcher and the `Icon.*` factory follow the defaults too.
- **Blazor: `IconCatalog`**, like the one in the MAUI and Avalonia packages: every icon's id, component name, tags, categories and former names. `TryParse` resolves ids, component names and former names (`trash-2` → `trash`), `Search` ranks ids, then aliases, tags and categories, and `ToJson()` gives the list as JSON to serve as an `icons.json` file.
- `IconCatalog` tags and categories include the ones Lucide 1.x shares between icons (`$extends:` and `$group:` in its metadata), so `Search("done")` finds `circle-check`, `alarm-clock-check` and the rest of the check group.

### Changed

- **69 icons have new names.** The common ones: `trash-2` → `trash`, `filter` → `funnel`, `circle-help` → `circle-question-mark`, `history` → `rotate-ccw-clock`, `smile` → `face-slightly-smiling`, `music` → `eighth-notes`, `bold` → `letter-b`, `copyright` → `circle-letter-c`, `align-left` → `text-align-start`. The old names still compile, with an obsolete warning. The full list is below.
- **`Trash` draws a different icon.** Lucide's new `trash` is the old `trash-2` (with the two lines inside); the old plain `trash` is gone. `Trash2` and `Trash` now look the same.
- Several icons were redrawn upstream, for example `circle-check`'s tick.
- Typed controls in `ShellIcons.Maui.Icons` and `ShellIcons.Avalonia.Icons` are no longer `sealed`; former names derive from them.
- `IconCatalog.TryParse` matches exact case first, so `LetterS` and `Letters` (two icons whose names differ only by case) each resolve to themselves.
- `scripts/sync-lucide.ps1` also copies Lucide's tag groups into `catalog/lucide/groups/`.
- CI runs the Avalonia tests on Windows and macOS as well as Linux, and keeps each OS's rendered icons as an artifact.

### Removed

- **18 icons Lucide dropped**, mostly brand logos it removed for trademark reasons: `chrome`, `codepen`, `codesandbox`, `dribbble`, `facebook`, `figma`, `framer`, `github`, `gitlab`, `instagram`, `linkedin`, `pocket`, `rail-symbol`, `slack`, `trello`, `twitch`, `twitter`, `youtube`. Code using them no longer compiles. For brand logos, use a brand icon set, or add the SVG to `catalog/custom/icons/` if you have the right to use it.

### Fixed

- Two icons whose names differ only by case (`letter-s` and `letters`) made both generators fail; generated files are now named by icon id.
- **MAUI: large icons drew off-centre and clipped on Android.** MAUI moves a `Stretch.None` path whose bounds come near its view's edge, and it measured the 24-unit geometry against the view in device units, so a 64 px `zap` slid about 7 dp and lost its tip. Geometry is now built at the icon's size, with no transform.
- **Arcs too small to reach their endpoint** (Lucide's `palette` has one) are scaled up as SVG requires. MAUI on Android dropped them, so `palette` drew only its dots.

<details>
<summary>All 69 renamed icons</summary>

| Before | Now |
|---|---|
| `album` (`Album`) | `square-bookmark` (`SquareBookmark`) |
| `align-center` (`AlignCenter`) | `text-align-center` (`TextAlignCenter`) |
| `align-justify` (`AlignJustify`) | `text-align-justify` (`TextAlignJustify`) |
| `align-left` (`AlignLeft`) | `text-align-start` (`TextAlignStart`) |
| `align-right` (`AlignRight`) | `text-align-end` (`TextAlignEnd`) |
| `angry` (`Angry`) | `face-angry` (`FaceAngry`) |
| `annoyed` (`Annoyed`) | `face-expressionless` (`FaceExpressionless`) |
| `archive-restore` (`ArchiveRestore`) | `archive-arrow-up` (`ArchiveArrowUp`) |
| `badge-help` (`BadgeHelp`) | `badge-question-mark` (`BadgeQuestionMark`) |
| `bold` (`Bold`) | `letter-b` (`LetterB`) |
| `book-marked` (`BookMarked`) | `book-bookmark` (`BookBookmark`) |
| `building-2` (`Building2`) | `building-complex` (`BuildingComplex`) |
| `circle-help` (`CircleHelp`) | `circle-question-mark` (`CircleQuestionMark`) |
| `circle-parking` (`CircleParking`) | `circle-letter-p` (`CircleLetterP`) |
| `circle-parking-off` (`CircleParkingOff`) | `circle-letter-p-off` (`CircleLetterPOff`) |
| `copyright` (`Copyright`) | `circle-letter-c` (`CircleLetterC`) |
| `file-audio` (`FileAudio`) | `file-headphone` (`FileHeadphone`) |
| `file-audio-2` (`FileAudio2`) | `file-headphone` (`FileHeadphone`) |
| `file-badge-2` (`FileBadge2`) | `file-badge` (`FileBadge`) |
| `file-check-2` (`FileCheck2`) | `file-check-corner` (`FileCheckCorner`) |
| `file-code-2` (`FileCode2`) | `file-code-corner` (`FileCodeCorner`) |
| `file-json` (`FileJson`) | `file-braces` (`FileBraces`) |
| `file-json-2` (`FileJson2`) | `file-braces-corner` (`FileBracesCorner`) |
| `file-key-2` (`FileKey2`) | `file-key` (`FileKey`) |
| `file-lock-2` (`FileLock2`) | `file-lock` (`FileLock`) |
| `file-minus-2` (`FileMinus2`) | `file-minus-corner` (`FileMinusCorner`) |
| `file-plus-2` (`FilePlus2`) | `file-plus-corner` (`FilePlusCorner`) |
| `file-question` (`FileQuestion`) | `file-question-mark` (`FileQuestionMark`) |
| `file-search-2` (`FileSearch2`) | `file-search-corner` (`FileSearchCorner`) |
| `file-type-2` (`FileType2`) | `file-type-corner` (`FileTypeCorner`) |
| `file-video` (`FileVideo`) | `file-play` (`FilePlay`) |
| `file-video-2` (`FileVideo2`) | `file-video-camera` (`FileVideoCamera`) |
| `file-volume-2` (`FileVolume2`) | `file-signal` (`FileSignal`) |
| `file-warning` (`FileWarning`) | `file-exclamation-point` (`FileExclamationPoint`) |
| `file-x-2` (`FileX2`) | `file-x-corner` (`FileXCorner`) |
| `filter` (`Filter`) | `funnel` (`Funnel`) |
| `filter-x` (`FilterX`) | `funnel-x` (`FunnelX`) |
| `fingerprint` (`Fingerprint`) | `fingerprint-pattern` (`FingerprintPattern`) |
| `flip-horizontal` (`FlipHorizontal`) | `square-centerline-dashed-horizontal` (`SquareCenterlineDashedHorizontal`) |
| `flip-horizontal-2` (`FlipHorizontal2`) | `triangles-centerline-dashed-horizontal` (`TrianglesCenterlineDashedHorizontal`) |
| `flip-vertical` (`FlipVertical`) | `square-centerline-dashed-vertical` (`SquareCenterlineDashedVertical`) |
| `flip-vertical-2` (`FlipVertical2`) | `triangles-centerline-dashed-vertical` (`TrianglesCenterlineDashedVertical`) |
| `frown` (`Frown`) | `face-slightly-frowning` (`FaceSlightlyFrowning`) |
| `grab` (`Grab`) | `hand-grab` (`HandGrab`) |
| `heading` (`Heading`) | `letter-h` (`LetterH`) |
| `history` (`History`) | `rotate-ccw-clock` (`RotateCcwClock`) |
| `indent-decrease` (`IndentDecrease`) | `list-indent-decrease` (`ListIndentDecrease`) |
| `indent-increase` (`IndentIncrease`) | `list-indent-increase` (`ListIndentIncrease`) |
| `laugh` (`Laugh`) | `face-grinning` (`FaceGrinning`) |
| `letter-text` (`LetterText`) | `text-initial` (`TextInitial`) |
| `mail-question` (`MailQuestion`) | `mail-question-mark` (`MailQuestionMark`) |
| `meh` (`Meh`) | `face-neutral` (`FaceNeutral`) |
| `message-circle-question` (`MessageCircleQuestion`) | `message-circle-question-mark` (`MessageCircleQuestionMark`) |
| `music` (`Music`) | `eighth-notes` (`EighthNotes`) |
| `music-2` (`Music2`) | `eighth-note` (`EighthNote`) |
| `music-3` (`Music3`) | `half-note` (`HalfNote`) |
| `music-4` (`Music4`) | `sixteenth-notes` (`SixteenthNotes`) |
| `podcast` (`Podcast`) | `mic-signal` (`MicSignal`) |
| `shield-question` (`ShieldQuestion`) | `shield-question-mark` (`ShieldQuestionMark`) |
| `smile` (`Smile`) | `face-slightly-smiling` (`FaceSlightlySmiling`) |
| `smile-plus` (`SmilePlus`) | `face-slightly-smiling-plus` (`FaceSlightlySmilingPlus`) |
| `square-m` (`SquareM`) | `square-letter-m` (`SquareLetterM`) |
| `square-parking` (`SquareParking`) | `square-letter-p` (`SquareLetterP`) |
| `square-parking-off` (`SquareParkingOff`) | `square-letter-p-off` (`SquareLetterPOff`) |
| `text` (`Text`) | `text-align-start` (`TextAlignStart`) |
| `text-select` (`TextSelect`) | `square-dashed-text` (`SquareDashedText`) |
| `trash-2` (`Trash2`) | `trash` (`Trash`) |
| `waves` (`Waves`) | `waves-horizontal` (`WavesHorizontal`) |
| `wrap-text` (`WrapText`) | `text-wrap` (`TextWrap`) |

</details>

## [0.2.0-alpha] — 2026-10-22

First release of `ShellIcons.Maui` and `ShellIcons.Avalonia` on NuGet, next to `ShellIcons.Blazor`. All three share one version and carry the ShellIcons mark as their package icon.

### Added

- **Blazor: `{Name}Icon` components** — `<ChevronRightIcon />`, `<ZapIcon />`, … in the root `ShellIcons` namespace. A single `@using ShellIcons` now works next to UI kits whose component names match Lucide icons (`Badge`, `Table`, `Router`, …), which previously failed with RZ9985. This is the recommended form for markup. Lucide's `shell` icon is the one exception, since `ShellIcon` is the dispatcher; use `Icon.Shell()` (build info `SHELLICONS003`).
- **Blazor: `Icon.*` factory** — `Icon.ChevronRight()` returns a `RenderFragment`, for icons as values: component parameters and lists built in C#. Unused icons are still trimmed.
- **Blazor: clear error for `@onclick` on an icon.** On a component, Razor passes `@onclick="…"` as a plain string, which broke rendering in the browser with a cryptic error. It now throws an `InvalidOperationException` that explains the forms that work.
- **`ShellIcons.Maui` (preview)** — the same catalog as native MAUI `Path` shapes: typed controls (`<icons:ChevronRight />`), an `IconName` dispatcher (`<icons:Icon Name="Search" />`), and `IconCatalog` with tags, categories, alias-aware `TryParse` and `Search`. Builds for Android, iOS, Mac Catalyst and Windows.
- **`ShellIcons.Avalonia` (preview)** — the same catalog for Avalonia 12 (`net8.0`): typed controls (`<icons:ChevronRight />`), a dispatcher (`<icons:Icon Kind="Search" />`) and the same `IconName` / `IconCatalog` API as the MAUI package. Icons inherit `Foreground`, so they take the color of the surrounding text.
- Build diagnostics for custom icons that can't be converted for MAUI or Avalonia: `SHELLICONS002` (unsupported SVG such as `<g>` or `transform`), `SHELLICONS004` (name not usable as an enum member), `SHELLICONS005` (shape outside the viewBox, dropped).
- Docs site at [shellicons.shellui.dev](https://shellicons.shellui.dev) (deployed from `main`), with a searchable icon browser, MAUI and Avalonia sections, and docs for AI agents (`/llms.txt`).

### Changed

- Each package ships its own readme on NuGet, in plain Markdown so nuget.org renders it; the root `README.md` is for GitHub.
- The release workflow runs on Windows with the MAUI workload and publishes all three packages.

- `Icon.*` calls with no arguments reuse a cached fragment instead of allocating on every render. `ShellIcons.Blazor.dll` is about a third smaller than the first factory version, even with the new `{Name}Icon` components.
- Components in `ShellIcons.Icons` are no longer `sealed`.
- The build no longer references `Microsoft.SourceLink.GitHub`, whose `Microsoft.Build.Tasks.Git 8.0.0` dependency has a known vulnerability (NU1902). Source Link now comes from the .NET SDK; packages still link to the exact commit.

### Fixed

- The README's click-handler example for `additionalAttributes` used the key `"@onclick"`; the working key is `"onclick"`.
- MAUI: Lucide 0.475.0's `save-off.svg` contains a stray shape outside the viewBox. Browsers clip it; on MAUI it's dropped so it can't draw beside the icon.

## [0.1.0-alpha] — 2026-08-22

First release of `ShellIcons.Blazor`: all 1,555 icons from Lucide 0.475.0 as typed components, the `<ShellIcon Name="…" />` dispatcher, `IconCore` with `Size`, `StrokeWidth`, `AbsoluteStroke`, `Class` and `Title`, and a drop-in path for custom icons.
