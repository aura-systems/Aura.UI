# Aura.UI

The UI kit of [AuraOS](https://github.com/aura-systems/Aura-Operating-System) and [PegasiOS](https://github.com/valentinbreiz/PegasiOS) as a library, for any kernel built on Cosmos gen3. It draws on `Cosmos.Kernel.System`'s `Canvas` and needs nothing else.

PegasiOS builds its phone shell on it. Aura and GlieseOS can reference it the same way; neither has been moved onto it yet.

## Referencing it

The kit is not published as a package. A kernel builds it from a clone of this repository next to its own, through a project reference. PegasiOS does, from `src/PegasiOS/PegasiOS.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="../../../Aura.UI/src/Aura.UI/Aura.UI.csproj" />
</ItemGroup>
```

The kit builds against `Cosmos.Kernel.System` 3.0.101, set in `Directory.Build.props`. A kernel on another Cosmos release passes its own to the build, so that both ask for the same one: `-p:CosmosVersion=3.0.97`. The kit compiles against 3.0.97 and 3.0.96 as well: PegasiOS ran it on 3.0.97 until it moved to 3.0.101, and the 3.0.96 build was not booted.

Why no package: the `Aura.UI` on nuget.org is another library (controls for Avalonia), with a 0.1.0 of its own. A package under that ID, restored by a kernel that also reads nuget.org, could be taken for that one. The project is marked not packable until the package has an ID of its own.

## Using it

```csharp
Canvas screen = Canvas.GetFullScreen();
Gui.Initialize(screen, PCScreenFont.DefaultFont);   // loads the Suave skin and the icons

Button button = new Button("Hello", 40, 120, 320, 80);
button.Click = () => { /* ... */ };
```

Then, once per frame:

```csharp
Gui.Pointer.Update();        // the kernel's mouse; Update(x, y, left, right) for a touchscreen
KeyboardInput.Update();      // the kernel's keys, for TextBox and ListBox
button.Update();             // the host updates the components it shows
Gui.Windows.DrawWindows();   // draws what changed, composes the root components on the screen
Gui.Pointer.DrawCursor();    // for a mouse
screen.Display();
```

Two rules the code relies on:

- Create components after `Gui.Initialize`: a component registers with the window manager in its constructor.
- The window manager draws a changed child into its parent, but a parent whose `Draw` clears it must draw its children again itself (`child.Draw(parent)`). Aura's `Application` does it for a window's components; `Aura.UI.Touch.Container` does it for a screen made of touch components.

## Fonts

`Gui.Font` is a bitmap font, as Cosmos's `PCScreenFont`, or an `OutlineFont`: a TrueType font of Cosmos (`TrueTypeFont`) drawn with soft edges at a size, in lines of a height and with a baseline the host gives. A host that moves from a bitmap font keeps its layout by giving the bitmap font's line and baseline, and the size whose capitals are as high:

```csharp
TrueTypeFont openSans = new TrueTypeFont(ttfBytes);
Gui.Initialize(screen, new OutlineFont(openSans, 38, 32, 26));   // 38 px glyphs, lines of 32, baseline at 26
```

- `Font.Height` is the height of a line in either font. An `OutlineFont`'s `Width` is the advance of its widest character.
- The touch components and `Label`, `Button` and `Checkbox` measure their text: `MeasureString` for a text drawn whole, `GetAdvance` for one laid out a character at a time (a text area, a field). `TextBox` and `ListBox` lay text out in cells of `Width`, which suits a bitmap font only.
- `TextDrawing` draws a text in any font on a canvas, the top of its line at the y given, larger by a whole factor too: an outline font at that size, a bitmap font stretched. `Component.DrawString` and `DrawChar` go through it; a host that draws text on a canvas of its own calls it.
- Cosmos kerns a pair of characters from a font's legacy `kern` table only. `GetAdvance` and a character drawn alone leave kerning out, `MeasureString` counts it as `DrawString` draws it, so a text is measured as it is drawn either way.

## Components

`Aura.UI.Components` has the components of Aura's desktop, which the kit started from. Those with a frame take it from `Gui.Theme`, which `Gui.Initialize` loads with the Suave skin.

| Component | What it is |
|---|---|
| `Component` | the base of every other: a place in its parent, a buffer it draws in, children, and a frame of the skin for each of its states (normal, highlighted, pressed) |
| `Button` | a text, a picture or both, with a `Click` |
| `Label` | a text, on as many lines as it has line breaks |
| `Checkbox` | a box to check and its text |
| `Slider` | a horizontal slider, from 0 to 255 |
| `DropDown` | a button that shows the selected item and opens the others under it |
| `ListBox` | a list of text rows, each with an optional icon of 16x16: a click or the arrows select one, Enter or a double click opens it, and a scroll bar comes once the rows outgrow the box |
| `TextBox` | text typed on one line or several, with a selection, the clipboard, and a mode for a password |
| `Picture` | a bitmap, blended by its alpha |
| `Panel` | a rectangle of one color or of a gradient between two, with or without borders |
| `Surface` | a surface the host's code draws on, which tells it where the pointer pressed, moved and let go |
| `Window` | a window: a frame, a bar with its name, and the buttons that close and minimize it |
| `RightClick`, `RightClickEntry`, `EditMenu` | a menu on a right click and its entries, and the Cut, Copy and Paste menu of a text box |

`Aura.UI.Layout` has the nodes that place components the way a layout file says: `StackNode`, `GridNode` with its `RowNode`, `PanelNode`, and `ControlNode`, the leaf that holds one component. The loader of Aura's own layout files stayed in Aura; that of a touch screen's is [here](#layout-files).

Which of these ran in a virtual machine is under [Checked](#checked).

## Touch components

`Aura.UI.Touch` has the components made for a finger. [PegasiOS](https://github.com/valentinbreiz/PegasiOS), on a phone, and [GlieseOS](https://github.com/valentinbreiz/GlieseOS), on a watch, are made of the same ones. Those of `Aura.UI.Components` come from a desktop: they click when the button goes down, and some of their sizes fit a small font.

| Component | What it is |
|---|---|
| `TouchButton` | a button that taps when the finger lifts on it. `IsQuiet` is the look of a dialog's second button, and `Progress` fills it from the left while what it started is under way |
| `ButtonRow` | buttons side by side, each with an equal share of the width |
| `GlyphButton` | a button that is a picture of the skin, as those of a navigation bar |
| `TouchLabel` | a text, on one line or wrapped, cut with an ellipsis where the room ends |
| `ScaledLabel` | one line of text drawn larger than the font: an `OutlineFont` at that size, a bitmap font stretched |
| `Card`, `CardRow` | a panel of rows, each a title and a value, a tap, or a `Switch` in place of the value |
| `Swatches` | a grid of colors a finger picks one of, the one chosen with a ring around it |
| `TouchList`, `ListRow` | a list a finger scrolls and throws: a row has a title and may have a picture, a note and a detail; a tap selects, a finger that stays is a hold, and rows can be marked |
| `CommandBar`, `Command` | a bar of commands, each a picture over a word |
| `Dialog`, `DialogLayer` | a question asked over a screen, and the layer that dims the screen under it |
| `TextField`, `TouchKeyboard` | one line of text, and the keyboard on the screen, which types in it through `KeyboardInput`. A dialog's field edits while the dialog is open; one on a screen edits once tapped, with its text selected as an address bar has it, and says what it is for while it is empty |
| `FieldKeys` | what a `TextField` holds when it is an address, a time, a date or a length of time (`TextField.Keys`). In a column, which has no keyboard, the field then has digits under it, and the colon and the slashes put themselves in |
| `TextArea` | a text of many lines a finger scrolls and throws: a tap puts the caret where it lands and starts the editing, and the host shows a `TouchKeyboard` where its screen has room, whose Shift the area turns on at the start of a line. The arrows of a keyboard plugged in move the caret too. In a column the text is read and not written |
| `TouchColumn` | a screen that scrolls as a whole, on a round panel |
| `Container` | a component that owns the ones on it: it updates them, and draws them again when one changed |

A component of your own derives from `TouchComponent`: it says how high it is for a width (`Measure`), paints itself (`Paint`), says which of its items is at a place (`ItemAt`) and what a tap on one does (`Tap`). It then works on a phone's screen and in a column.

### The skin and the style

They are not drawn with Suave: the kit has no touch skin of its own. The host loads one, in the kit's skin format, and hands it over once, before it creates a touch component:

```csharp
ThemeManager skin = new ThemeManager();
skin.Load(xml, name => bitmapBytes);            // the host's own files
TouchPalette palette = new() { Text = Color.White, DimText = Color.Silver, OffText = Color.Gray };
TouchSkin.Use(skin, palette, TouchStyle.ForPhone(Gui.Font), () => new Png(sharesBytes));
```

`TouchSkin`'s summary lists the frames each component asks for. PegasiOS's skin has them all; `scripts/make-skin.py`, in its repository, draws it. The last argument is optional: a picture that says how much of each pixel of the skin is the accent. With it, `TouchSkin.UseAccent` paints the skin in another of `Accent.Palette`.

`TouchStyle` is what differs between two systems. The components are the same:

| | `TouchStyle.ForPhone` | `TouchStyle.ForWatch` |
|---|---|---|
| The screen | each component has its place on it | one column that scrolls as a whole, where a row is as wide as the circle leaves room for |
| The shapes | the skin's frames | drawn in code, in the colors of `TouchPalette` and of the accent, around the skin's pictures |
| A card or a list | a panel of rows, the value on the right | each row a shape of its own, the value under the title |
| A `CommandBar` | at the bottom of the screen | round buttons in the column |
| A `Dialog` | a box in the middle of the screen | the whole panel |
| The fonts | one size | three |

### Layout files

`Aura.UI.Touch.Layout` builds a screen from a layout file, the ones the apps of PegasiOS have:

```csharp
ScreenLayout screen = ScreenLayout.Parse("About.xml", xml, contentWidth);
screen.Event = name => Run(name);               // onClick="name" of the file
screen.Find("status")?.SetText("Ready");        // an element, by its id
```

A phone places `screen.Nodes` with the other nodes of its screen. A watch gives the whole screen to a `TouchColumn` (`Show`, then `Step` once a pass). `ScreenReader`'s summary has every element and its attributes. One the kit does not know is asked from the host, the last argument of `Parse`, then refused with a message that names it: PegasiOS adds the screen and the pad of its games that way.

## What changed from Aura's code

Aura's components read the kernel's statics. Here they read `Gui`, which the host fills in once:

| Aura | Aura.UI |
|---|---|
| `Kernel.font` | `Gui.Font` |
| `Kernel.ThemeManager` | `Gui.Theme` |
| `Kernel.ResourceManager` | `Gui.Resources` |
| `Explorer.WindowManager` | `Gui.Windows` |
| `Kernel.MouseManager`, the kernel's `MouseManager.X` and `Y` | `Gui.Pointer` |
| `Input.KeyboardManager.TryGetKey`, `IsShortcut`, `IsShiftHeld` | `KeyboardInput` |
| `Kernel.ScreenWidth`, `Kernel.ScreenHeight`, `Explorer.Screen` | `Gui.ScreenWidth`, `Gui.ScreenHeight`, `Gui.Screen` |
| `Kernel.WhiteColor`, `BlackColor`, `Gray`, `DarkGray`, `SelectionColor` | `GuiColors` |
| `Taskbar.taskbarHeight`, in `DropDown` | `Gui.BottomInset` |
| `WindowManager.FocusedApp`, an `Application` | `WindowManager.FocusedOwner`, an `IKeyOwner` |
| `Kernel.GuiDebug` | `WindowManager.Debug` |
| windows and taskbar faded by type | `Component.Opacity` |

The rest of the differences:

- The pointer is no longer the mouse. `PointerManager.Update(x, y, left, right)` takes a position and buttons from anywhere; `Update()` reads the kernel's mouse. The cursor is drawn by `DrawCursor()`, which the host calls or not.
- `PointerManager.IsLeftButtonReleased` is new: true for the one update in which the button went up, as `IsLeftButtonPressed` is for the one in which it went down. A tap needs it.
- `KeyboardInput.Filter` gives the host each key first, for its global shortcuts. Aura's own (Ctrl+Alt+Del, Alt+F4, the Windows key) stayed in Aura. `Enqueue` types a key from code.
- `ThemeManager.Load(xml, bitmapLoader)` takes a skin from wherever the host keeps it; `LoadDefault()` loads the embedded Suave. Reading the theme's path from Aura's settings stayed in Aura.
- `ResourceManager` holds the kit's own icons. The lookup of a package's icons stayed in Aura. A missing icon throws `KeyNotFoundException` instead of stopping the kernel.
- `WindowManager` has `DrawHostLayers()`, empty, where Aura draws its applications, and `HasDirtyComponents()` for a host that draws a frame only when something changed.
- `ControlNode.MarkPlaced`, `ControlNode.ChangedSincePlaced` and the setters of `Window.MaxWidth` and `MaxHeight` are public: the layout loader that calls them is now in another assembly.
- `NanoXMLDocument` and `XMLParsingException` are public for the same reason: a host parses its own XML files (a layout, a package's manifest) with the kit's parser.
- `Aura.UI.Touch` is new: Aura has none of it. Its files are annotated for nullable reference types.
- `Component.Visible` is the component's own: hiding a parent no longer writes over what its children had, so a child that was hidden stays hidden when the parent is shown again. `Component.IsShown` says whether a component is on the screen, with all that holds it. In Aura, `Visible` is set on every child.
- A component's buffer is made the first time it is drawn in.
- `RoundPanel` clears what is outside a round panel's dial, `SoftShapes` draws discs, rings and rounded rectangles with soft edges, and `PointerMark` is the ring that shows where a mouse is on a screen made for a finger.
- `OutlineFont` and `TextDrawing` are new: Aura draws in a bitmap font only. `Component.DrawString` and `DrawChar` draw through `TextDrawing`, and `Label`, `Button` and `Checkbox` measure their text with `Font.MeasureString` where Aura counts its characters times `Font.Width`. With a bitmap font the two come to the same.
- One fix: a component's absolute position is computed in its constructor. In Aura a root component created away from (0, 0) and never moved keeps an absolute position of (0, 0), so `IsInside` tests the wrong rectangle. PegasiOS's navigation bar, at the bottom of the screen, did not get its taps until this was fixed. Aura's constructor is the same code.

## Known limits

- Some sizes assume Aura's 8x16 font: a `Checkbox` is 13 pixels high and a context menu or drop-down row 20, so a taller font is cut there. `Button`, `Label`, `ListBox` and `TextBox` drew whole with the kernel's 16x32 font.
- A click is sent when the button goes down, as on a desktop. A component for a finger wants the release: `Aura.UI.Touch.TouchButton` builds it on `PointerManager.IsLeftPressOn` and `IsLeftButtonReleased`.
- The touch components have two sets of sizes, and no scale between them: a phone's panel 720 pixels wide with lines 32 pixels high (a 16x32 font's, or an `OutlineFont` laid out in them), where a row is 80 pixels high and a key 84, and a watch's round panel of 408 to 456 pixels.
- `TextBox` and `ListBox` lay their text out in cells: with an `OutlineFont`, cells as wide as its widest character, and the glyphs closer than the cells.
- The kit has no touch skin: without one from the host (`TouchSkin.Use`), a touch component throws when it is created.
- The state is static (`Gui`, `Component.Components`): one interface per kernel.
- Outside `Touch/`, the code is not annotated for nullable reference types.
- No test project yet.

## Checked

In the PinePhone virtual machine, on PegasiOS: the Suave skin and the icons load from the embedded resources; `Button`, `Checkbox`, `Slider`, `ListBox`, `DropDown` and `TextBox` draw; a click reaches the button and the check box, a drag moves the slider, the drop-down opens, and keys typed on the virtual keyboard land in the focused text box. `Window`, `Surface`, `RightClick` on a right click, `GridNode` and the clipboard shortcuts were compiled and not exercised.

The touch components run in PegasiOS's shell and in its apps, and are checked there, in the same virtual machine: its scenarios tap the buttons, drag and throw a list of 1100 rows, mark rows, tap the commands of a bar, answer the dialogs, type a name on the keyboard and install an app, whose button fills as the install goes, turn switches on and off, pick a color of a grid of swatches, tap the rows of a card that have a `Click`, and open a text area, type in it with the keys of both keyboards and hide its keyboard.

PegasiOS draws them in an `OutlineFont` (Open Sans at 38 pixels, in the lines of Cosmos's 16x32 font), with which its screens keep their layout. GlieseOS draws them in the same font in a column, on a round panel of 408 pixels, in a virtual machine: its lists, cards, switches, swatches, commands, dialogs and number keys, for the layout files the phone has.

On PegasiOS a text area's lines were cut, and a tap inside a word and the Down key put the caret, where a computation from the font's advances said, character for character.

## Credits and licenses

- The code is Aura's, BSD 3-Clause: [LICENSE.md](LICENSE.md).
- `src/Aura.UI/Parser/NanoXMLParser.cs` is NanoXML, under the Code Project Open License: [src/Aura.UI/Parser/LICENSE.md](src/Aura.UI/Parser/LICENSE.md).
- The Suave skin was put together by Markus Ewald from a Windows XP theme by Mohsin Naqi, who asks to be credited for the art. The header of `src/Aura.UI/Resources/Themes/Suave.skin.xml` has the details.
