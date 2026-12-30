// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using Aura.UI.Components;
using Aura.UI.Layout;
using Aura.UI.Parser;

namespace Aura.UI.Touch.Layout
{
    /// <summary>
    /// The screen of an app, built from a layout file: the touch components the file names, and the
    /// elements the app's code finds by id. The app's code draws nothing: it changes what the
    /// elements show, and the layout's events call it by the names the file gives them.
    /// <see cref="ScreenReader"/> says what a file holds.
    /// <para>
    /// The same file is a phone's screen and a watch's. On a phone the host makes the
    /// <see cref="Components"/> children of its screen, places them with the <see cref="Nodes"/>, and
    /// shows the <see cref="Dialogs"/> in a <see cref="DialogLayer"/>. On a round panel a
    /// <see cref="TouchColumn"/> shows it all.
    /// </para>
    /// </summary>
    public sealed class ScreenLayout : IAppView, IDisposable
    {
        private readonly Dictionary<string, LayoutElement> _elements = [];
        private readonly List<ControlNode> _controlNodes = [];

        /// <summary>The components that are hidden whatever the page shown.</summary>
        private readonly List<Component> _hidden = [];

        /// <summary>The text areas of the layout: a phone's screen shows its keyboard while one edits.</summary>
        private readonly List<TextArea> _textAreas = [];

        /// <summary>The pages of the layout, in the file's order. None for a screen whose elements are always shown.</summary>
        private readonly List<LayoutPage> _pages = [];

        /// <summary>The top of a column: the time and the title. Null on a phone, whose host writes them.</summary>
        private readonly Heading? _heading;

        /// <summary>The page shown: the first of the file until the app's code shows another. Null for a layout with no page.</summary>
        private LayoutPage? _shownPage;

        private string _title = string.Empty;
        private bool _lit;

        /// <summary>How far a screen without pages is scrolled.</summary>
        private int _scroll;

        /// <summary>The layout's file, for a message.</summary>
        public string File { get; }

        /// <summary>The width a component has when it spans a phone's screen between its margins.</summary>
        public int ContentWidth { get; }

        /// <summary>The screen's title.</summary>
        public string Title
        {
            get => _title;
            set
            {
                if (value != _title)
                {
                    _title = value;
                    IsChanged = true;
                }
            }
        }

        /// <summary>What the top of the screen says now: the title of the page shown when it has one, the screen's otherwise.</summary>
        public string ShownTitle => _shownPage?.Title ?? Title;

        /// <summary>The time at the top of a column, as text ("09:41"). A phone has it in its status bar.</summary>
        public string Time
        {
            get => _heading?.Time ?? string.Empty;
            set => _heading?.Time = value;
        }

        /// <summary>In a column, whether the screen is lit: its background is the accent, and its text white. For what rings.</summary>
        public bool IsLit
        {
            get => _lit;
            set
            {
                if (value != _lit)
                {
                    _lit = value;
                    IsChanged = true;
                }
            }
        }

        /// <summary>The elements of the screen, top to bottom, for the stack of a phone's screen.</summary>
        public List<LayoutNode> Nodes { get; } = [];

        /// <summary>Every component of the layout, in the file's order.</summary>
        public List<Component> Components { get; } = [];

        /// <summary>The dialogs of the layout, which are shown over the rest one at a time.</summary>
        public List<Dialog> Dialogs { get; } = [];

        /// <summary>The dialog the app's code or the finger left open, null for none.</summary>
        public Dialog? OpenDialog { get; private set; }

        /// <summary>
        /// The event Back raises in place of leaving the screen (onBack="back"), null when the
        /// file names none.
        /// </summary>
        public string? BackEvent { get; internal set; }

        /// <summary>
        /// The event the system raises when it gives the app a file to open (onOpen="open"), null
        /// when the file names none.
        /// </summary>
        public string? OpenEvent { get; internal set; }

        /// <summary>The app's code, or Back, asked to leave the screen. The host clears it once it has.</summary>
        public bool LeaveRequested { get; set; }

        /// <summary>Called with the name the file gives an event (onClick="endTask") when it happens.</summary>
        public Action<string>? Event { get; set; }

        /// <summary>Says whether the app's code answers an event of that name. Null when it answers them all.</summary>
        public Func<string, bool>? Answers { get; set; }

        /// <summary>In a column, something the screen shows changed: it is to be placed and drawn again.</summary>
        internal bool IsChanged { get; private set; } = true;

        /// <summary>In a column, how far what is shown is scrolled: the dialog, the page, or the screen. Each keeps its own.</summary>
        internal int Scroll
        {
            get => OpenDialog?.Scroll ?? _shownPage?.Scroll ?? _scroll;
            set
            {
                if (OpenDialog is not null)
                {
                    OpenDialog.Scroll = value;
                }
                else if (_shownPage is not null)
                {
                    _shownPage.Scroll = value;
                }
                else
                {
                    _scroll = value;
                }
            }
        }

        private ScreenLayout(string file, int contentWidth)
        {
            File = file;
            ContentWidth = contentWidth;
            if (TouchSkin.Style.IsColumn)
            {
                _heading = new Heading { Time = string.Empty };
                _heading.HoldIn(NoteChange);
            }
        }

        /// <summary>Builds the components of a layout file.</summary>
        /// <param name="file">The file's name, for a message.</param>
        /// <param name="xml">The file's text.</param>
        /// <param name="contentWidth">The width a component has when it spans a phone's screen between its margins. A column gives each its own.</param>
        /// <param name="hostElement">
        /// Builds an element the kit does not know, for a host that has some of its own: it adds its
        /// component (<see cref="Add"/>) and gives the node back, or null for an element it does not
        /// know either.
        /// </param>
        /// <exception cref="InvalidDataException">
        /// The file is wrong: the message names the file and says why. No component is left behind.
        /// </exception>
        public static ScreenLayout Parse(string file, string xml, int contentWidth, Func<LayoutTag, ScreenLayout, ControlNode?>? hostElement = null)
        {
            ScreenLayout layout = new(file, contentWidth);
            try
            {
                NanoXMLNode? root;
                try
                {
                    root = new NanoXMLDocument(xml).RootNode;
                }
                catch (XMLParsingException ex)
                {
                    throw new InvalidDataException($"{file}: {ex.Message}");
                }

                if (root is null || root.Name != "Screen")
                {
                    throw new InvalidDataException($"{file}: the root element must be <Screen>.");
                }

                new ScreenReader(layout, hostElement).Read(new LayoutTag(root, file));

                // The first page is the one shown.
                layout.ShowShownPage();
                return layout;
            }
            catch
            {
                // A component registers with the window manager when it is created: one left behind
                // would be drawn on its own, over the screen.
                layout.Dispose();
                throw;
            }
        }

        public LayoutElement? Find(string id)
        {
            return _elements.TryGetValue(id, out LayoutElement? element) ? element : null;
        }

        public void Leave()
        {
            LeaveRequested = true;
        }

        /// <summary>
        /// Back was asked for: it leaves the dialog that is open, then ends the editing of a text
        /// area, then is the app's when the file names an event for it that the app answers.
        /// </summary>
        /// <returns>False when nothing took it: the screen is to be left.</returns>
        public bool TakeBack()
        {
            if (OpenDialog is Dialog open)
            {
                open.Cancel();
                return true;
            }

            if (StopEditing())
            {
                return true;
            }

            if (BackEvent is not string back || Answers?.Invoke(back) == false)
            {
                return false;
            }

            Event?.Invoke(back);
            return true;
        }

        /// <summary>Opens a dialog of the layout, in place of the one that is open.</summary>
        public void Open(Dialog dialog)
        {
            // In a column, one with keys opens on them, at its end: the column goes no further than there is to show.
            dialog.Scroll = dialog.Field is { HasKeys: true } ? int.MaxValue : 0;
            OpenDialog = dialog;
            IsChanged = true;
        }

        /// <summary>Closes a dialog of the layout. Nothing when it is not the one open.</summary>
        public void Close(Dialog dialog)
        {
            if (ReferenceEquals(dialog, OpenDialog))
            {
                OpenDialog = null;
                IsChanged = true;
            }
        }

        /// <summary>
        /// Shows or hides a component of the layout: the others take or leave its place. A component
        /// of a page that is not the one shown shows with its page.
        /// </summary>
        public void SetShown(Component component, bool shown)
        {
            if (shown == !_hidden.Contains(component))
            {
                return;
            }

            if (shown)
            {
                _hidden.Remove(component);
                component.Visible = true;
                ShowShownPage();
            }
            else
            {
                _hidden.Add(component);
                component.Visible = false;
            }

            // What holds it, a row of buttons, gives its place to the others.
            component.MarkDirty();
        }

        /// <summary>Shows a page of the layout, in place of the one shown. In a column it starts from its top.</summary>
        internal void ShowPage(LayoutPage page)
        {
            if (!ReferenceEquals(page, _shownPage))
            {
                page.Scroll = 0;
                _shownPage = page;
                ShowShownPage();
                IsChanged = true;
            }
        }

        /// <summary>Gives a page another title.</summary>
        internal void SetTitle(LayoutPage page, string title)
        {
            if (title != page.Title)
            {
                page.Title = title;
                IsChanged = true;
            }
        }

        /// <summary>In a column, shows a page from its top.</summary>
        internal void ScrollToTop(LayoutPage page)
        {
            page.Scroll = 0;
            IsChanged = true;
        }

        /// <summary>What a column shows now, top to bottom: the open dialog, or the title and the components that are shown.</summary>
        internal void Collect(List<TouchComponent> into)
        {
            IsChanged = false;
            into.Clear();
            if (OpenDialog is not null)
            {
                into.AddRange(OpenDialog.Parts);
                return;
            }

            if (_heading is not null)
            {
                _heading.Title = ShownTitle;
                into.Add(_heading);
            }

            for (int i = 0; i < Components.Count; i++)
            {
                if (Components[i] is TouchComponent component && component.Visible)
                {
                    into.Add(component);
                }
            }
        }

        /// <summary>Whether the layout has a text area: a phone's screen then has a keyboard for it.</summary>
        public bool HasTextArea => _textAreas.Count > 0;

        /// <summary>Whether a text area that is shown takes the keys: a phone's screen shows its keyboard while one does.</summary>
        public bool IsEditing
        {
            get
            {
                for (int i = 0; i < _textAreas.Count; i++)
                {
                    if (_textAreas[i].IsEditing && _textAreas[i].Visible)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Gives the text areas the screen's keyboard, whose Shift they turn on at the start of a line.</summary>
        public void UseKeyboard(TouchKeyboard keyboard)
        {
            for (int i = 0; i < _textAreas.Count; i++)
            {
                _textAreas[i].Keyboard = keyboard;
            }
        }

        /// <summary>Has every text area that takes the keys stop: the screen then hides its keyboard.</summary>
        /// <returns>True when one did.</returns>
        public bool StopEditing()
        {
            bool stopped = false;
            for (int i = 0; i < _textAreas.Count; i++)
            {
                TextArea area = _textAreas[i];
                if (area.IsEditing && area.Visible)
                {
                    area.IsEditing = false;
                    stopped = true;
                }
            }

            return stopped;
        }

        /// <summary>Remembers the sizes the components were placed with, on a phone.</summary>
        public void MarkPlaced()
        {
            for (int i = 0; i < _controlNodes.Count; i++)
            {
                _controlNodes[i].MarkPlaced();
            }
        }

        /// <summary>
        /// Whether a component wants another size since the components were placed (a label's new
        /// text), or was shown or hidden: the others have to move.
        /// </summary>
        public bool ChangedSincePlaced()
        {
            for (int i = 0; i < _controlNodes.Count; i++)
            {
                if (_controlNodes[i].ChangedSincePlaced())
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Frees the components of a layout that is not on a screen.</summary>
        public void Dispose()
        {
            for (int i = 0; i < Components.Count; i++)
            {
                Components[i].Dispose();
            }

            for (int i = 0; i < Dialogs.Count; i++)
            {
                Dialogs[i].Dispose();
            }

            Components.Clear();
            Dialogs.Clear();
            Nodes.Clear();
        }

        /// <summary>Takes a component of the layout, after the ones it has, and gives the node that places it on a phone.</summary>
        /// <param name="alignment">Where it sits across a phone's screen.</param>
        public ControlNode Add(Component component, Alignment alignment)
        {
            Components.Add(component);
            if (_heading is not null && component is TouchComponent held)
            {
                held.HoldIn(NoteChange);
            }

            if (component is TextArea area)
            {
                _textAreas.Add(area);
            }

            ControlNode node = new(component)
            {
                HorizontalAlignment = alignment
            };
            _controlNodes.Add(node);
            return node;
        }

        /// <summary>Takes a dialog of the layout.</summary>
        internal void Add(Dialog dialog)
        {
            Dialogs.Add(dialog);
            if (_heading is not null)
            {
                dialog.HoldIn(NoteChange);
            }
        }

        /// <summary>Takes a page of the layout: the first is the one shown.</summary>
        internal void Add(LayoutPage page)
        {
            _pages.Add(page);
            _shownPage ??= page;
        }

        /// <summary>Makes an element reachable by its id.</summary>
        /// <exception cref="InvalidDataException">Another element has that id.</exception>
        public void Register(LayoutElement element)
        {
            if (!_elements.TryAdd(element.Id, element))
            {
                throw new InvalidDataException($"{File}: two elements have the id '{element.Id}'.");
            }
        }

        /// <summary>What a component calls for an event the file names, null when the file names none.</summary>
        internal Action? Handler(string? name)
        {
            return name is null ? null : () => Event?.Invoke(name);
        }

        private void NoteChange()
        {
            IsChanged = true;
        }

        /// <summary>Shows the components of the page that is shown, but the hidden ones, and hides those of the others.</summary>
        private void ShowShownPage()
        {
            // A page's node shows or hides every component of the page.
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Node.Visible = ReferenceEquals(_pages[i], _shownPage);
            }

            for (int i = 0; i < _hidden.Count; i++)
            {
                _hidden[i].Visible = false;
            }
        }
    }
}
