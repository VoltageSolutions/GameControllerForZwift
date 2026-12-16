---
id: SPEC-UX-STY
title: Style system
last-updated: 2026-12-14
---

# Style system

!!! tldr "TL;DR"
    Every app has a style system in its own language, in four layers: tokens, size classes, components, and screens. A screen only composes components and tokens. Raw sizes, spacing, radii, fonts, opacities, and colors live only in token files, so neither a screen nor a component sets one. A change to the style system reaches every screen with no page edits, and tests on each platform catch drift: spec to tokens, and screens and components to style system.

In the rules, "must", "should", and "may" have the meaning given in [how to read a spec](../index.md).

## Why

The [visual system](visual-system.md) says how the app looks. This page says how each app keeps to it. Without it, a change to the spec means a change to every page, and the pages drift apart: different margins, different title sizes, clipped shadows. With it, I change a value in one place and every screen follows.

## Layers

Each layer uses only the layers above it in this list.

| Layer | What it holds |
|---|---|
| Tokens | Color, type, spacing, radius, and elevation, as named values. |
| Size classes | Phone, tablet, and desktop. Tokens that vary by size class resolve through the class. |
| Components | Page, Stack, Section, Card, and the rest of the component list below. Each one is built from tokens. |
| Screens | Compositions of components. A screen holds no style decisions. |

| Rule | ID |
|---|---|
| Every app must implement the four layers in its own native form. | UX-S-001 |
| A screen must use only components and tokens. | UX-S-002 |
| A change to a token or a component must reach every screen that uses it, with no edit to any screen. | UX-S-003 |

## Size classes

| Rule | ID |
|---|---|
| The app must choose the size class once, from the window width, in one place. | UX-S-004 |
| On Windows the size class must follow the navigation layout (UX-N-010): the bottom bar is phone, the rail is tablet, and the sidebar is desktop. | UX-S-005 |
| A token that varies by size class must resolve through the class. A screen must never check the width itself. | UX-S-006 |
| Where the visual system gives one value for all three classes, all three sets of tokens must hold that value. | UX-S-007 |

*Example: the screen title is 34 on phone and 48 on tablet and desktop. The Ride screen asks for the title style and gets 34 or 48. It never reads the window width.*

## Components

Each component maps to a rule in the [visual system](visual-system.md) and to a name on each platform.

| Component | What it is | Rules |
|---|---|---|
| Page | The scroll area of a screen. It spans the window width and keeps the page padding inside the scroll area, so a shadow never clips. The screen title takes the page title style, and on a pushed screen the shell puts the back button inside the page margin. | UX-V-051, UX-V-052, UX-N-016 |
| Stack | A vertical or horizontal list with a gap from a spacing token. | UX-V-015, UX-V-031 |
| Section | A group label over its rows. | UX-V-047 |
| Card | A surface for a group of content. | UX-V-018, UX-V-022, UX-V-023 |
| ActionRow | A row that does something. | UX-V-045, UX-V-046 |
| Inset row | A row inside a card. | UX-V-072 |
| Chip | A pill for a keycap or a short label. | UX-V-016 |
| Floating panel | The surface of a small always-on-top window: `surface`, the card radius, and no shadow. | SCR-OVL-017, SCR-OVL-018 |
| StatusChip | A chip with a status dot and words. | UX-V-056, UX-V-057 |
| StatusDot | An 8 px dot in `ok` or `err`. | UX-V-055, UX-V-056 |
| Stat | A number over a label. | UX-V-013 |
| Segmented | A choice among a few labeled options. | UX-V-048 |
| MappingRow | A row that shows an input, what it does, and whether it changed. | UX-V-045, UX-V-046 |
| PickerItem | An item of a picker list. | UX-V-020 |
| Sheet | A panel on the edge of the window over a scrim. | UX-V-022 |
| Dialog | A window with a body and a footer of buttons. | UX-V-032 |
| Buttons | Primary, standard, secondary, and icon buttons. | UX-V-026 to UX-V-033 |
| Fields and choices | Dropdowns, text boxes, checkboxes, switches, and radio buttons. | UX-V-039 to UX-V-043 |
| AdaptiveColumns | One column on a narrow window and two on a wide one. | UX-V-049 |
| SetupColumns | A first-run screen: the header and actions in one column with the card beside them on a wide window, stacked on a narrow one. | UX-V-049 |
| StepIndicator | The two steps of first run, with the current one marked. | SCR-SETUP-031, SCR-SETUP-032 |
| NumberedList | A list of steps, each beside a numbered badge. The control draws the numbers, so they are not part of the strings. | SCR-SETUP-050 |
| Icon | One icon on a 24 px grid with a 2 px stroke. | UX-V-053, UX-V-054 |

| Rule | ID |
|---|---|
| Every component must be built from tokens and must take its size-class values through the size class. | UX-S-008 |
| Every platform must keep a table of its component names, as the Windows table below does. | UX-S-009 |
| A component with behavior must be a control. A component that is only looks may be a style. | UX-S-010 |
| Each component must appear in every state in the style gallery of a Debug build. | UX-S-011 |

## No raw values in screens

| Rule | ID |
|---|---|
| A screen file must not set a raw size, spacing, radius, font family, font size, font weight, opacity, or color. | UX-S-012 |
| A screen may use a value that is not a style decision, such as `0`, `Auto`, a star size in a grid, a binding, or a token reference. | UX-S-013 |
| An exception must live in an allowlist, and every entry must carry a reason. | UX-S-014 |

## No raw values in components

| Rule | ID |
|---|---|
| Raw style values must live only in token files. Every platform must list its token files, as the Windows list below does. | UX-S-017 |
| A component must hold no raw value, in markup or in code. The same test and the same allowlist cover components and screens, and UX-S-013 and UX-S-014 apply to components too. | UX-S-018 |
| A style file must not be named for a screen, and must not serve only one screen. A part that one screen needs must be a named component that is built from tokens. | UX-S-019 |
| Art, such as the controller drawings and the wordmark, follows its own spec. Its colors, the size it is shown at, and the surface around it must be tokens. | UX-S-020 |

The geometry and stroke weights of the art are part of the drawing, as the [controller graphics style](controller-graphics-style.md) says. They are not style values.

## Drift tests

| Rule | ID |
|---|---|
| Every platform must have a test that compares the values in the spec tables with the platform's tokens, and a failure must name the spec rule, the token, and both values. | UX-S-015 |
| Every platform must have a test that parses the screen and component files and fails on a raw value, and a failure must name the file, the line, the attribute, and the value. | UX-S-016 |

## Layout checks

| Rule | ID |
|---|---|
| Every platform must have a check that renders each screen and looks for content that is clipped by the space its parent gave it. It must cover the controller drawing, text, images, and scaled content. A failure must name the screen, the variant (theme and window size), the element, and the number of pixels clipped. | UX-S-021 |
| Every platform must also have a test that runs with the normal unit tests and fails when the controller drawing on the Buttons screen is clipped at the desktop size. | UX-S-022 |

*Example: the Buttons card is 288 px wide inside and the drawing is 296 px. The check fails with "ButtonsControllerImage: 8 px wide".*

## Windows

The tokens and components live in the WPF app under `windows/src/Presentation/GameControllerForZwift/`.

| Layer | Item | File | Key or type |
|---|---|---|---|
| Tokens | Color | `Resources/Theme/Tokens.Dark.xaml`, `Tokens.Light.xaml` | `Color.<token>`, `Brush.<token>` |
| Tokens | Spacing scale | `Resources/Space.xaml` | `Space.4` to `Space.48`, `Gap.*` |
| Tokens | Component sizes, insets, and radii | `Resources/Space.xaml` | `Size.*`, `Inset.*`, `Radius.*`, `Border.*`, `Stroke.*`, `Scale.*`, `Offset.*` |
| Tokens | Typefaces, fixed type sizes, and weights | `Resources/Space.xaml` | `Font.*`, `Type.*` |
| Tokens | State opacities and times | `Resources/Space.xaml` | `Opacity.*`, `Duration.*` |
| Tokens | Radius | `Resources/Space.xaml`, `Converters/PillRadiusConverter.cs` | `Radius.Row`, `Radius.Card`, `Radius.Panel`, and `PillRadius` (half the height of a pill) |
| Tokens | Elevation | `Resources/Theme/Tokens.Light.xaml` | `Effect.shadow` |
| Tokens | Type roles | `Resources/Typography.xaml` | `Text.*` |
| Size classes | Phone, tablet, desktop values | `Resources/Layout.Phone.xaml`, `Layout.Tablet.xaml`, `Layout.Desktop.xaml` | `Layout.*` |
| Size classes | The switch | `Resources/Theme/LayoutService.cs` | `LayoutService` |
| Components | Page | `Controls/ScreenPage.cs` | `ScreenPage` |
| Components | Stack | `Controls/Stack.cs` | `Stack` |
| Components | Section | `Controls/Section.cs` | `Section` |
| Components | Card | `Controls/Card.cs`, `Resources/Surfaces.xaml` | `Card`, `Surface.Card` |
| Components | ActionRow | `Controls/ActionRow.cs`, `Resources/Controls.xaml` | `ActionRow`, `ActionRow.Danger` |
| Components | Inset row | `Resources/Surfaces.xaml` | `Surface.Row.Inset` |
| Components | Chip | `Resources/Surfaces.xaml`, `Resources/Components.xaml` | `Surface.Chip`, `Chip.Key`, `Chip.Live` |
| Components | Floating panel | `Resources/Surfaces.xaml` | `Surface.Floating` |
| Components | StatusChip | `Controls/StatusChip.cs`, `Resources/Components.xaml` | `StatusChip` |
| Components | StatusDot | `Controls/StatusDot.cs`, `Resources/Components.xaml` | `StatusDot` |
| Components | Stat | `Controls/Stat.cs`, `Resources/Components.xaml` | `Stat` |
| Components | Segmented | `Resources/Controls.xaml` | `Segmented`, `Segmented.Track`, `Segmented.Tab` |
| Components | MappingRow | `Resources/Components.xaml` | `MappingRow` |
| Components | PickerItem | `Resources/Controls.xaml` | `PickerItem` |
| Components | Sheet | `Resources/Components.xaml` | `Sheet.Panel` |
| Components | Dialog | `Resources/Components.xaml` | `Dialog.*` |
| Components | Buttons | `Resources/Controls.xaml` | `Button.Primary`, `Button.Standard`, `Button.Secondary`, `Button.Icon`, `Button.AccentWhenEnabled` |
| Components | Fields and choices | `Resources/Controls.xaml` | Implicit styles, `Switch` |
| Components | AdaptiveColumns | `Controls/AdaptiveColumns.cs` | `AdaptiveColumns` |
| Components | SetupColumns | `Controls/SetupColumns.cs` | `SetupColumns` |
| Components | StepIndicator | `Controls/StepIndicator.cs`, `Resources/Components.xaml` | `StepIndicator` |
| Components | NumberedList | `Controls/NumberedList.cs`, `Converters/OneBasedNumberConverter.cs`, `Resources/Components.xaml` | `NumberedList` |
| Components | Icon | `Resources/Icons.xaml`, `Resources/Controls.xaml` | `Icon.*`, `IconStroke` |
| Screens | Shell and pages | `MainWindow.xaml`, `Views/`, `Dialogs/` | none |

On Windows a screen or a component refers to a token by key and never writes a number. Components use `DynamicResource`, so a token that a window or a test overrides reaches them.

The token files on Windows are:

- `Resources/Theme/Tokens.Dark.xaml` and `Tokens.Light.xaml`: colors and effects.
- `Resources/Space.xaml`: the spacing scale, radii, fixed sizes, insets, typefaces, type sizes and weights, state opacities, and times.
- `Resources/Layout.Phone.xaml`, `Layout.Tablet.xaml`, and `Layout.Desktop.xaml`: the values that vary by size class.

The art files on Windows are `ControllerDiagramView`, `ControllerSvgLoader`, and `VoltageWordmark` in `Controls/`.

### Tests on Windows

| Test | What it checks | Rules |
|---|---|---|
| `TokenSpecTests` | The color tables in the visual system equal the color tokens. | UX-S-015 |
| `LayoutSpecTests` | The layout, type, button, and component size tables in the visual system equal the tokens. Every token in `Space.xaml` is in a table. | UX-S-007, UX-S-015 |
| `StyleSystemTests` | No screen, component file, or component code holds a raw value, and no style file is named for a screen. The allowlist is `Theme/StyleSystemAllowlist.txt` in the test project, and every entry has a reason. | UX-S-012 to UX-S-014, UX-S-016 to UX-S-019 |
| `TokenPropagationTests` | A token changed in a window reaches a component and a screen with no other change. | UX-S-003 |
| `ClippingCheck`, used by `ScreenCatalogTests` | The screenshot test walks the visual tree of every screen, theme, and window size, and fails with the screen, variant, element, and pixels for each element larger than the space its parent gave it. It checks the controller drawing, `TextBlock`, `Image`, and `Viewbox`. It runs only with `GCFZ_SCREENSHOTS` set. | UX-S-021 |
| `ButtonsLayoutTests` | The Buttons page at the desktop size has no clipped controller drawing, and its controller column is the drawing, the card padding, and the card gap. The check finds a 296 px drawing in a 288 px card, and text wider than its space. | UX-S-021, UX-S-022, SCR-BTN-056 |
| `LayoutServiceTests` | Each navigation layout loads the matching layout dictionary. | UX-S-004 to UX-S-006 |
