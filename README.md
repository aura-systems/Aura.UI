# Aura.UI

The UI kit of the Cosmos gen3 systems around [AuraOS](https://github.com/aura-systems/Aura-Operating-System), as a library any Cosmos kernel can use. It draws on `Cosmos.Kernel.System`'s `Canvas` and needs nothing else.

[PegasiOS](https://github.com/valentinbreiz/PegasiOS), on a phone, and [GlieseOS](https://github.com/valentinbreiz/GlieseOS), on a watch, are made with it. AuraOS, whose code it started from, can reference it the same way and has not been moved onto it yet.

- [Which part to use](#which-part-to-use)
- [Referencing it](#referencing-it)
- [A phone or a watch](#a-phone-or-a-watch)
- [A desktop](#a-desktop)
- [Fonts](#fonts)
- [What changed from Aura's code](#what-changed-from-auras-code)
- [Known limits](#known-limits), [Checked](#checked), [Credits and licenses](#credits-and-licenses)

## Which part to use

Every kernel starts with `Gui.Initialize`, in `Aura.UI`. After that:

| To make | Use | Skin |
|---|---|---|
| the screens of a phone or a watch, for a finger | `Aura.UI.Touch` and `Aura.UI.Screens` | the host's own |
| a desktop with windows, for a mouse | `Aura.UI.Desktop` | Suave, in the kit |

![The same kit under three systems. A phone's shell shows its screens with a PhoneView and a watch's with a WatchView, over the same layout files, touch components and theme. A desktop creates the components of Aura.UI.Desktop itself, with the Suave skin. All three stand on Gui.Initialize and the shared folders, and those on Cosmos.](docs/images/architecture.svg)

The desktop's column names no system: AuraOS has not been moved onto the kit yet.

A folder of `src/Aura.UI/` is a namespace. The folders inside one only sort its files: there is one `Aura.UI.Touch` to import, whatever the component.

| Folder | What is in it |
|---|---|
| `Gui.cs` | what the host starts once: the screen, the font, the window manager, the pointer |
| `Touch/` | the components made for a finger: `Buttons/`, `Lists/`, `Text/`, `Typing/`, `Dialogs/`, and in `Theming/` what they look like |
| `Screens/` | a whole screen read from a layout file, and the two views that show one: `PhoneView` and `WatchView` |
| `Desktop/` | the components made for a mouse, from Aura |
| `Components/` | what the two sets share: `Component`, `Container`, `Picture`, `ScaledLabel`, `WindowManager` |
| `Layout/` | the nodes that place components: stacks and grids |
| `Skins/` | a skin and its frames, the icons |
| `Input/` | the pointer, the keys, the clipboard |
| `Drawing/` | text, outline fonts, soft shapes, round panels |
| `Xml/` | the XML parser |

`Touch` and `Desktop` do not know each other, which is why both can have a `Button`, a `Label` and a `ListBox`: a file imports one of the two. A touch component that looks different on a phone and on a watch has a file for each, as `Card.cs`, `Card.Phone.cs` and `Card.Watch.cs`.

## Referencing it

The kit is not published as a package. A kernel builds it from a clone of this repository next to its own, through a project reference. PegasiOS does, from `src/PegasiOS/PegasiOS.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="../../../Aura.UI/src/Aura.UI/Aura.UI.csproj" />
</ItemGroup>
```

The kit builds against `Cosmos.Kernel.System` 3.0.101, set in `Directory.Build.props`. A kernel on another Cosmos release passes its own to the build, so that both ask for the same one: `-p:CosmosVersion=3.0.97`. The kit compiles against 3.0.97 and 3.0.96 as well: PegasiOS ran it on 3.0.97 until it moved to 3.0.101, and the 3.0.96 build was not booted.

Why no package: the `Aura.UI` on nuget.org is another library (controls for Avalonia), with a 0.1.0 of its own. A package under that ID, restored by a kernel that also reads nuget.org, could be taken for that one. The project is marked not packable until the package has an ID of its own.

## A phone or a watch

Three steps: give the kit its look, read a screen, show it in a view.

```csharp
using Aura.UI;
using Aura.UI.Input;
using Aura.UI.Screens;
using Aura.UI.Skins;
using Aura.UI.Touch;

// Once, when the kernel starts.
Canvas canvas = Canvas.GetFullScreen();
Gui.Initialize(canvas, font);

Skin skin = new(skinXml, name => ReadBitmap(name));     // the host's own files
ThemeColors colors = new() { Text = Color.White, DimText = Color.Silver, OffText = Color.Gray };
Theme.Use(skin, colors, Style.ForPhone(Gui.Font));      // or Style.ForWatch

// A screen, from its layout file.
PhoneView view = new(0, 0, Gui.ScreenWidth, Gui.ScreenHeight, Theme.GetFrame("window.screen"));
ScreenLayout screen = ScreenLayout.Parse("Hello.xml", xml, view.ContentWidth);
screen.Event = name => Run(name);                       // onClick="name" in the file
view.Show(screen);

// Once per frame.
Gui.Pointer.Update();                                   // or Update(x, y, left, right) for a touchscreen
KeyboardInput.Update();
view.Update();
if (view.HasChanged())
{
    Gui.Windows.DrawWindows();
    canvas.Display();
}
```

```xml
<Screen title="Hello">
  <Label id="status" text="Not started" />
  <Button text="Start" onClick="start" />
</Screen>
```

The code of the screen finds an element by its id and sets its properties:

```csharp
ScreenElement? status = screen.Find("status");
status?.Text = "Ready";
status?.Visible = false;
```

### The two views

Both are used the same way: `Show(screen)`, `Update()` once a pass, `HasChanged()` to know if a frame is needed, and `Refresh()` after code that changed the screen outside of `Update` (a timer).

| | `PhoneView` | `WatchView` |
|---|---|---|
| The screen | its title, then its components, each at its place | one column that scrolls as a whole, with the title at its top and the time over it (`screen.Time`) |
| `Show` of another screen | frees the one it showed: a host that keeps several screens open makes a view for each | leaves the one it showed as it is, and it can be shown again: one view does for the whole watch |
| Back | the host calls `TakeBack()`: false means nothing took it, and the screen is to be left | the finger pulls the screen aside. `screen.LeaveRequested` says it is to be left |
| A dialog | over the screen, which is dimmed | the whole panel |
| Typing | the keyboard comes at the bottom, and the components move above it | an address, a time or a date is typed on a small keypad. A text is read only |

A `WatchView` is made with the size of the panel and the color around the circle: `new WatchView(0, 0, 408, Color.Black)`. Give the size of the panel to `Parse` too.

A system's own screen, as a home with its clock and its apps, derives from `PhoneView` and adds its components with `Add`, `AddNode` and `Arrange`.

### Layout files

A layout file is the same for a phone and for a watch. The summary of `ScreenReader` lists every element with its attributes. An element or an attribute that is not known is refused with a message that names it, so a typing mistake does not go unseen.

A host adds elements of its own with the last argument of `Parse`, a function that is given the ones the kit does not know. PegasiOS adds the screen and the pad of its games that way.

`ScreenElement` has the same properties for every kind of element (`Text`, `Visible`, `IsEnabled`, `IsChecked`, `Progress`, `SelectedIndex`, `IsMarking`...), and throws a `ScreenException` when that kind does not have one: a label has no `Progress`.

### The components

An element of a layout file and its class have the same name.

| Component | What it is |
|---|---|
| `Button` | taps when the finger lifts on it. It can be quiet, as the second button of a dialog, and `Progress` fills it from the left while what it started is under way |
| `ButtonRow` | buttons side by side, each with an equal share of the width |
| `IconButton` | a button that is a picture of the skin, as those of a navigation bar |
| `CommandBar`, `Command` | commands, each a picture over a word |
| `Label` | a text, on one line or wrapped, cut with an ellipsis where the room ends |
| `Card`, `CardRow` | rows that go together, each a title and a value, a tap, or a `Switch` in place of the value |
| `ListBox`, `ListRow` | a list a finger scrolls and throws. A row has a title, and may have a picture, a note and a detail. A tap selects, a finger that stays is a hold, and rows can be marked |
| `Swatches` | a grid of colors a finger picks one of |
| `Dialog` | a question asked over a screen, which can hold a `TextField` |
| `TextField` | one line of text. `Keys` says it holds an address, a time, a date or a length of time, for a watch to show the keys for it |
| `TextArea` | a text of many lines: a tap puts the caret where it lands |
| `Keyboard` | the keyboard on the screen, which types through `KeyboardInput` as one that is plugged in does |

They can be used without a layout file: a component on its own is created, updated and drawn as any other.

A component of your own derives from `TouchComponent`: it says how high it is for a width (`Measure`), paints itself (`Paint`), says which of its items is at a place (`ItemAt`) and what a tap on one does (`Tap`). It then works on its own, and in a `WatchView`.

### The look

The kit has no touch skin of its own. The host reads one in the kit's skin format and gives it once with `Theme.Use`, before it creates a touch component.

- `Skin` is the frames: the summary of `Theme` lists those each component asks for. PegasiOS's skin has them all; `scripts/make-skin.py`, in its repository, draws it.
- `ThemeColors` is the colors that are in no frame: those of the text, and those of the shapes a watch draws.
- `Style` is what differs between a phone and a watch: `Style.ForPhone` or `Style.ForWatch`.
- The accent is optional. `Theme.Use` takes, last, a picture that says how much of each pixel of the skin is the accent. `Theme.UseAccent` then paints the skin in another of `Accent.Palette`.

| | `Style.ForPhone` | `Style.ForWatch` |
|---|---|---|
| The shapes | the skin's frames | drawn in code around the skin's pictures, in the `ThemeColors` and the accent |
| A card or a list | a panel of rows, the value on the right | each row a shape of its own, as wide as the circle leaves room for, the value under the title |
| A `CommandBar` | a bar | round buttons |
| The fonts | one size | three |

## A desktop

```csharp
using Aura.UI;
using Aura.UI.Desktop;
using Aura.UI.Input;

Canvas canvas = Canvas.GetFullScreen();
Gui.Initialize(canvas, PCScreenFont.DefaultFont);       // reads the Suave skin and the icons

Button button = new("Hello", 40, 120, 320, 80);
button.Click = () => { /* ... */ };

// Once per frame.
Gui.Pointer.Update();
KeyboardInput.Update();                                 // for TextBox and ListBox
button.Update();                                        // the host updates the components it shows
Gui.Windows.DrawWindows();                              // draws what changed, puts the root components on the screen
Gui.Pointer.DrawCursor();
canvas.Display();
```

| Component | What it is |
|---|---|
| `Window` | a frame, a bar with its name, and the buttons that close and minimize it |
| `Button` | a text, a picture or both, with a `Click` |
| `Label` | a text, on as many lines as it has line breaks |
| `Checkbox` | a box to check and its text |
| `Slider` | a horizontal slider, from 0 to 255 |
| `DropDown` | a button that shows the selected item and opens the others under it |
| `ListBox` | rows of text, each with an optional icon of 16x16: a click or the arrows select one, Enter or a double click opens it |
| `TextBox` | text typed on one line or several, with a selection, the clipboard, and a mode for a password |
| `Panel` | a rectangle of one color or of a gradient, with or without borders |
| `Surface` | a surface the host's code draws on, which tells it where the pointer pressed, moved and let go |
| `ContextMenu`, `ContextMenuEntry` | a menu and its entries. Give it to the `ContextMenu` of any component, and a right click opens it |
| `EditMenu` | the Cut, Copy and Paste menu of a text box |

`Aura.UI.Layout` places components: `StackNode`, `GridNode` with its `RowNode`, `PanelNode`, and `ComponentNode`, the leaf that holds one component. The loader of Aura's own layout files stayed in Aura.

Two rules, for a phone as for a desktop:

- Create components after `Gui.Initialize`: a component registers with the window manager in its constructor.
- The window manager draws a changed child into its parent, but a parent whose `Draw` clears it must draw its children again itself (`child.Draw(parent)`). `Container` does it, and so does a `PhoneView`, which is one.

## Fonts

`Gui.Font` is a bitmap font, as Cosmos's `PCScreenFont`, or an `OutlineFont`: a TrueType font of Cosmos (`TrueTypeFont`) drawn with soft edges at a size, in lines of a height and with a baseline the host gives. A host that moves from a bitmap font keeps its layout by giving the bitmap font's line and baseline, and the size whose capitals are as high:

```csharp
TrueTypeFont openSans = new TrueTypeFont(ttfBytes);
Gui.Initialize(screen, new OutlineFont(openSans, 38, 32, 26));   // 38 px glyphs, lines of 32, baseline at 26
```

- `Font.Height` is the height of a line in either font. An `OutlineFont`'s `Width` is the advance of its widest character.
- The touch components and the desktop's `Label`, `Button` and `Checkbox` measure their text: `MeasureString` for a text drawn whole, `GetAdvance` for one laid out a character at a time (a text area, a field). The desktop's `TextBox` and `ListBox` lay text out in cells of `Width`, which suits a bitmap font only.
- `TextDrawing` draws a text in any font on a canvas, the top of its line at the y given, larger by a whole factor too: an outline font at that size, a bitmap font stretched. `Component.DrawString` and `DrawChar` go through it; a host that draws text on a canvas of its own calls it.
- Cosmos kerns a pair of characters from a font's legacy `kern` table only. `GetAdvance` and a character drawn alone leave kerning out, `MeasureString` counts it as `DrawString` draws it, so a text is measured as it is drawn either way.

## What changed from Aura's code

Aura's components read the kernel's statics. Here they read `Gui`, which the host fills in once:

| Aura | Aura.UI |
|---|---|
| `Kernel.font` | `Gui.Font` |
| `Kernel.ThemeManager` | `Gui.Skin`, a `Skin` |
| `Kernel.ResourceManager` | `Gui.Icons`, an `IconSet` |
| `Explorer.WindowManager` | `Gui.Windows` |
| `Kernel.MouseManager`, the kernel's `MouseManager.X` and `Y` | `Gui.Pointer` |
| `Input.KeyboardManager.TryGetKey`, `IsShortcut`, `IsShiftHeld` | `KeyboardInput` |
| `Kernel.ScreenWidth`, `Kernel.ScreenHeight`, `Explorer.Screen` | `Gui.ScreenWidth`, `Gui.ScreenHeight`, `Gui.Screen` |
| `Kernel.WhiteColor`, `BlackColor`, `Gray`, `DarkGray`, `SelectionColor` | `DesktopColors` |
| `Taskbar.taskbarHeight`, in `DropDown` | `Gui.BottomInset` |
| `WindowManager.FocusedApp`, an `Application` | `WindowManager.FocusedOwner`, an `IKeyOwner` |
| `Kernel.GuiDebug` | `WindowManager.Debug` |
| windows and taskbar faded by type | `Component.Opacity` |
| `RightClick`, `RightClickEntry`, `Component.RightClick` | `ContextMenu`, `ContextMenuEntry`, `Component.ContextMenu` |
| `ControlNode` | `ComponentNode` |
| `Rectangle`, `State` | `Bounds`, `ComponentState` |

The rest of the differences:

- The pointer is no longer the mouse. `PointerManager.Update(x, y, left, right)` takes a position and buttons from anywhere; `Update()` reads the kernel's mouse. The cursor is drawn by `DrawCursor()`, which the host calls or not.
- `PointerManager.IsLeftButtonReleased` is new: true for the one update in which the button went up, as `IsLeftButtonPressed` is for the one in which it went down. A tap needs it.
- `KeyboardInput.Filter` gives the host each key first, for its global shortcuts. Aura's own (Ctrl+Alt+Del, Alt+F4, the Windows key) stayed in Aura. `Enqueue` types a key from code.
- `new Skin(xml, readBitmap)` takes a skin from wherever the host keeps it; `Skin.LoadDefault()` reads the embedded Suave. Reading the theme's path from Aura's settings stayed in Aura.
- `IconSet` holds the kit's own icons. The lookup of a package's icons stayed in Aura. A missing icon throws `KeyNotFoundException` instead of stopping the kernel.
- `WindowManager` has `DrawHostLayers()`, empty, where Aura draws its applications, and `HasDirtyComponents()` for a host that draws a frame only when something changed.
- `ComponentNode.MarkPlaced`, `ComponentNode.ChangedSincePlaced` and the setters of `Window.MaxWidth` and `MaxHeight` are public: the layout loader that calls them is now in another assembly.
- `NanoXMLDocument` and `XMLParsingException` are public for the same reason: a host parses its own XML files (a layout, a package's manifest) with the kit's parser.
- `Aura.UI.Touch` and `Aura.UI.Screens` are new: Aura has none of them. Their files are annotated for nullable reference types.
- Aura's own components are in `Aura.UI.Desktop`, and what they share with the touch ones in `Aura.UI.Components`. The window manager knows a context menu by an interface, `IPopup`, so neither of the two sets needs the other.
- `Component.Visible` is the component's own: hiding a parent no longer writes over what its children had, so a child that was hidden stays hidden when the parent is shown again. `Component.IsShown` says whether a component is on the screen, with all that holds it. In Aura, `Visible` is set on every child.
- A component's buffer is made the first time it is drawn in.
- `RoundPanel` clears what is outside a round panel's dial, `SoftShapes` draws discs, rings and rounded rectangles with soft edges, and `PointerMark` is the ring that shows where a mouse is on a screen made for a finger.
- `OutlineFont` and `TextDrawing` are new: Aura draws in a bitmap font only. `Component.DrawString` and `DrawChar` draw through `TextDrawing`, and `Label`, `Button` and `Checkbox` measure their text with `Font.MeasureString` where Aura counts its characters times `Font.Width`. With a bitmap font the two come to the same.
- One fix: a component's absolute position is computed in its constructor. In Aura a root component created away from (0, 0) and never moved keeps an absolute position of (0, 0), so `IsInside` tests the wrong rectangle. PegasiOS's navigation bar, at the bottom of the screen, did not get its taps until this was fixed. Aura's constructor is the same code.

## Known limits

- Some sizes of the desktop's components assume Aura's 8x16 font: a `Checkbox` is 13 pixels high and a context menu or drop-down row 20, so a taller font is cut there. `Button`, `Label`, `ListBox` and `TextBox` drew whole with the kernel's 16x32 font.
- A click is sent when the button goes down, as on a desktop. A component for a finger wants the release: `Aura.UI.Touch` builds it on `PointerManager.IsLeftPressOn` and `IsLeftButtonReleased`.
- The touch components have two sets of sizes, and no scale between them: a phone's panel 720 pixels wide with lines 32 pixels high (a 16x32 font's, or an `OutlineFont` laid out in them), where a row is 80 pixels high and a key 84, and a watch's round panel of 408 to 456 pixels.
- `TextBox` and `ListBox` lay their text out in cells: with an `OutlineFont`, cells as wide as its widest character, and the glyphs closer than the cells.
- The kit has no touch skin: without one from the host (`Theme.Use`), a touch component throws when it is created.
- The state is static (`Gui`, `Component.Components`): one interface per kernel.
- Outside `Touch/` and `Screens/`, the code is not annotated for nullable reference types.
- No test project yet.

## Checked

In the PinePhone virtual machine, on PegasiOS: the Suave skin and the icons load from the embedded resources; `Button`, `Checkbox`, `Slider`, `ListBox`, `DropDown` and `TextBox` draw; a click reaches the button and the check box, a drag moves the slider, the drop-down opens, and keys typed on the virtual keyboard land in the focused text box. `Window`, `Surface`, a `ContextMenu` on a right click and `GridNode` were played on Linux only, by a program that clicks and types at random. Closing or minimizing a window and the clipboard shortcuts were compiled and not exercised.

The touch components run in PegasiOS's shell and in its apps, and are checked there, in the same virtual machine: its scenarios tap the buttons, drag and throw a list of 1100 rows, mark rows, tap the commands of a bar, answer the dialogs, type a name on the keyboard and install an app, whose button fills as the install goes, turn switches on and off, pick a color of a grid of swatches, tap the rows of a card that have a `Click`, and open a text area, type in it with the keys of both keyboards and hide its keyboard.

PegasiOS draws them in an `OutlineFont` (Open Sans at 38 pixels, in the lines of Cosmos's 16x32 font), with which its screens keep their layout. GlieseOS draws them in the same font on a round panel of 408 pixels, in a virtual machine: its lists, cards, switches, swatches, commands, dialogs and number keys, for the layout files the phone has.

On PegasiOS a text area's lines were cut, and a tap inside a word and the Down key put the caret, where a computation from the font's advances said, character for character.

## Credits and licenses

- The code is Aura's, BSD 3-Clause: [LICENSE.md](LICENSE.md).
- `src/Aura.UI/Xml/NanoXMLParser.cs` is NanoXML, under the Code Project Open License: [src/Aura.UI/Xml/LICENSE.md](src/Aura.UI/Xml/LICENSE.md).
- The Suave skin was put together by Markus Ewald from a Windows XP theme by Mohsin Naqi, who asks to be credited for the art. The header of `src/Aura.UI/Resources/Themes/Suave.skin.xml` has the details.
