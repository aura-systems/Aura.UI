// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using Aura.UI.Layout;
using Aura.UI.Skins;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>
    /// Builds the components of a layout file. The elements it knows:
    /// <list type="bullet">
    /// <item>Screen, the root: title, onBack (Back was asked for: the screen is left only when the
    /// app's code asks for it), onOpen (the system gave the app a file to open, whose path the
    /// app's code asks for), onShow (the screen is shown again, after another one was in its
    /// place). Its elements are one under the other.</item>
    /// <item>Page, elements of the screen that are shown together: id, title (what the top of the
    /// screen says while the page is shown: the screen's own title without it). A screen shows
    /// one of its pages at a time, the first of the file at the start, and the app's code shows
    /// another. It holds what a Screen holds, but a Page or a Dialog.</item>
    /// <item>Label: text, color ("text", the default, or "dim"), wrap ("true": a text longer than a
    /// line goes on several), size ("large": a time that is looked at), fill ("true": on a phone it
    /// takes the height the screen has left, and what follows it sits at the bottom).</item>
    /// <item>Button: text, onClick, quiet ("true": it is not in the accent). It can show how far what
    /// it started is.</item>
    /// <item>Card, of Row elements, which the app's code can replace. Row: id, label, text (the
    /// value), onClick (a tap on the row: it lights up under the finger and shows an arrow). A Row can
    /// hold a Switch in place of its text: it then has a label only.</item>
    /// <item>Switch, in a Row: id, checked ("true" or "false", the default), onChange (a tap turned it).</item>
    /// <item>Swatches, a grid of colors a finger picks one of, which the app's code gives: rows (how
    /// many rows of colors it has room for on a phone, 2 by default), onChange (a tap chose another
    /// color).</item>
    /// <item>ListBox: rows (how many rows of one line it has room for on a phone, 4 by default) or fill
    /// ("true": it takes the height the screen has left), onChange (a tap selected another row),
    /// onTap (a row was tapped), onHold (a finger stayed on a row), onMark (a tap turned a row's mark,
    /// while the list is marking), onEnd (the last rows near what is shown: the time to add the rows
    /// that follow).</item>
    /// <item>CommandBar, of one to five Command elements. Command: id, icon (the name of one of the
    /// pictures of <see cref="SkinPictures"/>), text (the word under it), onClick.</item>
    /// <item>Dialog, shown over the screen when the app's code opens it: id, title, text, accept
    /// (what the button that goes on says: without it the dialog only tells), cancel (what its
    /// other button says, "Cancel" by default), onAccept. It can hold one TextField: id. Or, with
    /// no accept, one Button for each way to go on: text, onClick, quiet.</item>
    /// <item>TextArea, a text of many lines, which a phone edits: onChange (keys changed the text). It
    /// takes the height a phone's screen has left, above the keyboard while it is shown.</item>
    /// <item>Stack, of Labels and Buttons: orientation ("vertical", the default, or "horizontal"),
    /// spacing. A horizontal one of Buttons alone gives each an equal share.</item>
    /// </list>
    /// Every component of the screen can have an id, and hidden ("true": it is not shown until the
    /// app's code shows it). An element or an attribute that is not known, by the kit or by the host,
    /// is an error that names it, as a mistyped one would be.
    /// </summary>
    internal sealed class ScreenReader
    {
        private const int DefaultSpacing = 24;
        private const int DefaultListRows = 4;
        private const int DefaultSwatchRows = 2;

        /// <summary>Space between a phone's dialog and each side of the screen's content.</summary>
        private const int DialogMargin = 24;
        private const string DefaultCancelText = "Cancel";

        private readonly ScreenLayout _layout;
        private readonly Func<LayoutTag, ScreenLayout, ComponentNode?>? _hostElement;

        /// <param name="hostElement">Builds an element of the host's own, null for a host that has none.</param>
        public ScreenReader(ScreenLayout layout, Func<LayoutTag, ScreenLayout, ComponentNode?>? hostElement)
        {
            _layout = layout;
            _hostElement = hostElement;
        }

        /// <summary>Builds the elements of the root element into the layout.</summary>
        /// <exception cref="InvalidDataException">The file is wrong.</exception>
        public void Read(LayoutTag screen)
        {
            screen.Allow("title", "onBack", "onOpen", "onShow");
            _layout.Title = screen.Text("title") ?? throw screen.Error("<Screen> has no title.");
            _layout.BackEvent = screen.Text("onBack");
            _layout.OpenEvent = screen.Text("onOpen");
            _layout.ShowEvent = screen.Text("onShow");

            foreach (LayoutTag element in screen.Children())
            {
                switch (element.Name)
                {
                    case "Dialog":
                        // Over the screen, and in no place among its elements.
                        ReadDialog(element);
                        break;
                    case "Page":
                        _layout.Nodes.Add(ReadPage(element));
                        break;
                    default:
                        _layout.Nodes.Add(ReadElement(element));
                        break;
                }
            }
        }

        /// <summary>An element a Screen or a Page stacks: a Stack, or a component.</summary>
        private LayoutNode ReadElement(LayoutTag element)
        {
            return element.Name == "Stack" ? ReadStack(element) : ReadComponent(element);
        }

        private StackNode ReadPage(LayoutTag element)
        {
            element.Allow("id", "title");
            string id = element.Id ?? throw element.Error("<Page> has no id: nothing could show it.");

            // Its elements are stacked as the screen's are, and take the screen's place.
            StackNode stack = new()
            {
                Spacing = DefaultSpacing,
                HorizontalAlignment = Alignment.Stretch
            };

            ScreenPage page = new(stack, element.Text("title"));
            _layout.Add(page);
            foreach (LayoutTag child in element.Children())
            {
                if (child.Name is "Page" or "Dialog")
                {
                    throw child.Error($"<{child.Name}> cannot be in a <Page>: it is the screen's.");
                }

                LayoutNode node = ReadElement(child);
                stack.Children.Add(node);

                // A page with an element that fills takes the height the screen has left.
                if (node.Height == LayoutNode.Star)
                {
                    stack.Height = LayoutNode.Star;
                }
            }

            _layout.Register(new PageElement(id, _layout, page));
            return stack;
        }

        private LayoutNode ReadStack(LayoutTag element)
        {
            element.Allow("orientation", "spacing");
            string orientation = element.Text("orientation") ?? "vertical";
            if (orientation != "vertical" && orientation != "horizontal")
            {
                throw element.Error($"orientation=\"{orientation}\" is neither vertical nor horizontal.");
            }

            bool horizontal = orientation == "horizontal";
            int spacing = element.Number("spacing", DefaultSpacing);
            List<LayoutTag> children = element.Children();
            bool buttons = horizontal && children.Count > 0;
            foreach (LayoutTag child in children)
            {
                if (child.Name != "Label" && child.Name != "Button")
                {
                    throw child.Error($"<{child.Name}> cannot be in a <Stack>: a Stack holds Labels and Buttons.");
                }

                buttons &= child.Name == "Button";
            }

            if (buttons)
            {
                return ReadButtonRow(children, spacing);
            }

            StackNode stack = new()
            {
                Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
                Spacing = spacing,
                HorizontalAlignment = Alignment.Stretch
            };

            foreach (LayoutTag child in children)
            {
                LayoutNode node = ReadComponent(child);
                if (horizontal && child.Name == "Button")
                {
                    // It shares with the other buttons the width the labels leave.
                    node.Width = LayoutNode.Star;
                }

                stack.Children.Add(node);
            }

            return stack;
        }

        private LayoutNode ReadComponent(LayoutTag element)
        {
            switch (element.Name)
            {
                case "Label":
                    return ReadLabel(element);
                case "Button":
                    return ReadButton(element);
                case "Card":
                    return ReadCard(element);
                case "ListBox":
                    return ReadList(element);
                case "Swatches":
                    return ReadSwatches(element);
                case "CommandBar":
                    return ReadCommandBar(element);
                case "TextArea":
                    return ReadTextArea(element);
                case "Switch":
                    throw element.Error("<Switch> is not in a <Row>: a Switch sits on the right of a Row of a Card.");
                case "Command":
                    throw element.Error("<Command> is not in a <CommandBar>.");
                case "TextField":
                    throw element.Error("<TextField> is not in a <Dialog>.");
                default:
                    return _hostElement?.Invoke(element, _layout) ?? throw element.Error($"unknown element <{element.Name}>.");
            }
        }

        /// <summary>Puts a component in the layout, hidden when the file says so, and its element under its id.</summary>
        private ComponentNode Add(LayoutTag element, TouchComponent component, Func<string, ScreenElement> withId, Alignment alignment = Alignment.Stretch)
        {
            ComponentNode node = _layout.Add(component, alignment);
            Finish(element, component, withId);
            return node;
        }

        private void Finish(LayoutTag element, TouchComponent component, Func<string, ScreenElement> withId)
        {
            if (element.Id is string id)
            {
                _layout.Register(withId(id));
            }

            if (element.Flag("hidden"))
            {
                _layout.SetShown(component, false);
            }
        }

        private LayoutNode ReadLabel(LayoutTag element)
        {
            element.Allow("id", "hidden", "text", "color", "size", "wrap", "fill");
            LabelKind kind = element.Text("color") switch
            {
                null or "text" => LabelKind.Body,
                "dim" => LabelKind.Dim,
                string color => throw element.Error($"color=\"{color}\" is neither text nor dim.")
            };

            if (element.Text("size") is string size)
            {
                kind = size == "large" ? LabelKind.Large : throw element.Error($"size=\"{size}\" is not large.");
            }

            Label label = new(element.Text("text") ?? string.Empty, kind, element.Flag("wrap"), _layout.ContentWidth);
            ComponentNode node = Add(element, label, id => new LabelElement(id, _layout, label), Alignment.Start);
            if (!element.Flag("fill"))
            {
                return node;
            }

            // The label keeps the size of its text, at the top of the height the screen has left.
            StackNode filler = new()
            {
                Height = LayoutNode.Star,
                HorizontalAlignment = Alignment.Stretch
            };
            filler.Children.Add(node);
            return filler;
        }

        private ComponentNode ReadButton(LayoutTag element)
        {
            Button button = NewButton(element);
            return Add(element, button, id => new ButtonElement(id, _layout, button));
        }

        private ComponentNode ReadButtonRow(List<LayoutTag> elements, int spacing)
        {
            List<Button> buttons = [];
            foreach (LayoutTag element in elements)
            {
                buttons.Add(NewButton(element));
            }

            ButtonRow row = new(_layout.ContentWidth, buttons, spacing);
            ComponentNode node = _layout.Add(row, Alignment.Stretch);
            for (int i = 0; i < elements.Count; i++)
            {
                Button button = buttons[i];
                Finish(elements[i], button, id => new ButtonElement(id, _layout, button));
            }

            return node;
        }

        private Button NewButton(LayoutTag element)
        {
            element.Allow("id", "hidden", "text", "onClick", "quiet");
            return new Button(element.Text("text") ?? string.Empty, element.Flag("quiet"))
            {
                Click = _layout.Handler(element.Text("onClick"))
            };
        }

        private ComponentNode ReadCard(LayoutTag element)
        {
            element.Allow("id", "hidden");
            List<CardRow> rows = [];
            foreach (LayoutTag child in element.Children())
            {
                if (child.Name != "Row")
                {
                    throw child.Error($"<{child.Name}> cannot be in a <Card>: a Card holds Rows.");
                }

                rows.Add(ReadRow(child));
            }

            Card card = new(_layout.ContentWidth, rows);
            return Add(element, card, id => new CardElement(id, _layout, card));
        }

        private CardRow ReadRow(LayoutTag element)
        {
            element.Allow("id", "label", "text", "onClick");
            string label = element.Text("label") ?? throw element.Error("<Row> has no label.");
            string? text = element.Text("text");
            string? click = element.Text("onClick");

            LayoutTag? held = OnlyChild(element, "Switch");
            if (held is not null && (element.Id is not null || text is not null || click is not null))
            {
                throw element.Error("a <Row> with a <Switch> has a label only: the switch is in the place of its text, and the id and onChange go on the switch.");
            }

            CardRow row = new(label, text ?? string.Empty, held is null ? null : ReadSwitch(held), _layout.Handler(click));
            if (element.Id is string id)
            {
                _layout.Register(new RowElement(id, row));
            }

            return row;
        }

        private Switch ReadSwitch(LayoutTag element)
        {
            element.Allow("id", "checked", "onChange");
            element.AllowNothingIn();
            Switch toggle = new(element.Flag("checked"))
            {
                Changed = _layout.Handler(element.Text("onChange"))
            };

            if (element.Id is string id)
            {
                _layout.Register(new SwitchElement(id, toggle));
            }

            return toggle;
        }

        private ComponentNode ReadSwatches(LayoutTag element)
        {
            element.Allow("id", "hidden", "rows", "onChange");
            int rows = element.Number("rows", DefaultSwatchRows);
            if (rows < 1)
            {
                throw element.Error($"rows=\"{rows}\": a Swatches has one row of colors at least.");
            }

            Swatches swatches = new(_layout.ContentWidth, rows)
            {
                Changed = _layout.Handler(element.Text("onChange"))
            };
            return Add(element, swatches, id => new SwatchesElement(id, _layout, swatches));
        }

        private ComponentNode ReadList(LayoutTag element)
        {
            element.Allow("id", "hidden", "rows", "fill", "onChange", "onTap", "onHold", "onMark", "onEnd");
            bool fills = element.Flag("fill");
            if (fills && element.Text("rows") is not null)
            {
                throw element.Error("a <ListBox> has rows or fills the screen, not both.");
            }

            int rows = element.Number("rows", DefaultListRows);
            if (rows < 1)
            {
                throw element.Error($"rows=\"{rows}\": a ListBox shows one row at least.");
            }

            ListBox list = new(_layout.ContentWidth, rows)
            {
                Changed = _layout.Handler(element.Text("onChange")),
                Tapped = _layout.Handler(element.Text("onTap")),
                Held = _layout.Handler(element.Text("onHold")),
                Marked = _layout.Handler(element.Text("onMark")),
                Ended = _layout.Handler(element.Text("onEnd"))
            };

            ComponentNode node = Add(element, list, id => new ListBoxElement(id, _layout, list));
            if (fills)
            {
                node.Height = LayoutNode.Star;
            }

            return node;
        }

        private ComponentNode ReadTextArea(LayoutTag element)
        {
            element.Allow("id", "hidden", "onChange");
            element.AllowNothingIn();

            // It takes the height the screen has left, which the screen's layout gives it.
            TextArea area = new(0, 0, _layout.ContentWidth, Keyboard.BoardHeight)
            {
                Changed = _layout.Handler(element.Text("onChange"))
            };
            ComponentNode node = Add(element, area, id => new TextAreaElement(id, _layout, area));
            node.Height = LayoutNode.Star;
            return node;
        }

        private ComponentNode ReadCommandBar(LayoutTag element)
        {
            element.Allow("id", "hidden");
            CommandBar bar = new(_layout.ContentWidth);
            ComponentNode node = Add(element, bar, id => new ComponentElement(id, "CommandBar", _layout, bar));
            foreach (LayoutTag child in element.Children())
            {
                if (child.Name != "Command")
                {
                    throw child.Error($"<{child.Name}> cannot be in a <CommandBar>: a CommandBar holds Commands.");
                }

                if (bar.Count == CommandBar.MaxCommands)
                {
                    throw child.Error($"a <CommandBar> holds {CommandBar.MaxCommands} Commands at most.");
                }

                child.Allow("id", "icon", "text", "onClick");
                string icon = child.Text("icon") ?? throw child.Error("<Command> has no icon.");
                Frame glyph = SkinPictures.OfCommand(icon) ?? throw child.Error($"icon=\"{icon}\": there is no such picture for a command.");
                Command command = bar.Add(glyph, child.Text("text") ?? string.Empty);
                command.Click = _layout.Handler(child.Text("onClick"));
                if (child.Id is string id)
                {
                    _layout.Register(new CommandElement(id, command));
                }
            }

            return bar.Count > 0 ? node : throw element.Error("a <CommandBar> holds one Command at least.");
        }

        private void ReadDialog(LayoutTag element)
        {
            element.Allow("id", "title", "text", "accept", "cancel", "onAccept");
            string id = element.Id ?? throw element.Error("<Dialog> has no id: nothing could open it.");
            string title = element.Text("title") ?? throw element.Error("<Dialog> has no title.");
            string? accept = element.Text("accept");
            string? accepted = element.Text("onAccept");
            if (accept is null && accepted is not null)
            {
                throw element.Error($"the <Dialog> '{id}' has an onAccept and no accept: it has no button to go on with.");
            }

            LayoutTag? field = null;
            List<Button> choices = [];
            foreach (LayoutTag child in element.Children())
            {
                switch (child.Name)
                {
                    case "TextField" when field is null && choices.Count == 0:
                        child.Allow("id");
                        field = child;
                        break;
                    case "Button" when field is null && accept is null:
                        child.Allow("text", "onClick", "quiet");
                        choices.Add(NewButton(child));
                        break;
                    default:
                        throw child.Error($"<{child.Name}> cannot be there in the <Dialog> '{id}': a Dialog holds one TextField, or Buttons when it has no accept.");
                }
            }

            Dialog dialog = new(_layout.ContentWidth - (DialogMargin * 2), title, accept, element.Text("cancel") ?? DefaultCancelText, field is not null, choices)
            {
                Accepted = _layout.Handler(accepted),
                Message = element.Text("text") ?? string.Empty
            };
            dialog.Closing = () => _layout.Close(dialog);
            _layout.Add(dialog);
            _layout.Register(new DialogElement(id, _layout, dialog));
            if (field?.Id is string fieldId && dialog.Field is not null)
            {
                _layout.Register(new TextFieldElement(fieldId, dialog.Field));
            }
        }

        /// <summary>The one element that another can hold, null when it holds nothing.</summary>
        /// <param name="name">The name of what it can hold.</param>
        private static LayoutTag? OnlyChild(LayoutTag element, string name)
        {
            List<LayoutTag> children = element.Children();
            foreach (LayoutTag child in children)
            {
                if (child.Name != name)
                {
                    throw child.Error($"<{child.Name}> cannot be in a <{element.Name}>: a {element.Name} holds a {name}, or nothing.");
                }
            }

            if (children.Count > 1)
            {
                throw element.Error($"a <{element.Name}> holds one <{name}> at most.");
            }

            return children.Count == 0 ? null : children[0];
        }
    }
}
