// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Components;
using Aura.UI.Layout;
using Aura.UI.Skins;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>
    /// A part of a phone's screen that shows a <see cref="ScreenLayout"/>: its title in large letters,
    /// and its components one under the other. It does what a screen takes beyond them:
    /// <list type="bullet">
    /// <item>a dialog the layout opens is shown over the rest, which is dimmed, and nothing else
    /// takes the finger;</item>
    /// <item>the keyboard comes at the bottom while a text area is edited, and the components are
    /// placed above it;</item>
    /// <item>the components are placed again when one of them wants another size, is shown or hidden.</item>
    /// </list>
    /// <para>
    /// Give it a screen with <see cref="Show"/>, then call <see cref="Update"/> once a pass, and
    /// <see cref="TakeBack"/> when Back is pressed. Code that changes the screen outside of Update
    /// (a timer) calls <see cref="Refresh"/> after. A <see cref="WatchView"/> is used the same way,
    /// but for Back, which it reads from the finger.
    /// </para>
    /// <para>
    /// A system's own screen (its home) derives from it and adds its components itself.
    /// </para>
    /// </summary>
    public class PhoneView : Container
    {
        /// <summary>The space between the edge of the view and what it shows.</summary>
        protected const int Margin = 24;

        /// <summary>The space between two components.</summary>
        private const int Spacing = 24;

        /// <summary>How much larger than the font a title is drawn.</summary>
        private const int TitleScale = 2;

        /// <summary>The most lines a notice takes.</summary>
        private const int NoticeLines = 4;

        private readonly StackNode _stack = new()
        {
            Spacing = Spacing,
            Padding = new Thickness(Margin, Margin, Margin, Margin)
        };

        private ScaledLabel? _title;

        /// <summary>What shows the layout's dialogs over the rest, null for a layout that has none.</summary>
        private DialogLayer? _dialogs;

        /// <summary>The keyboard the text areas of the layout type with, null for a layout that has none.</summary>
        private Keyboard? _keyboard;

        /// <summary>The screen shown, null for none.</summary>
        public ScreenLayout? Screen { get; private set; }

        /// <summary>The width a component has when it spans the view between its margins: what <see cref="ScreenLayout.Parse"/> asks for.</summary>
        public int ContentWidth => Width - (Margin * 2);

        /// <summary>Whether a dialog is over the rest.</summary>
        private bool IsAsking => _dialogs?.Open is not null;

        /// <param name="frame">The frame of the skin behind the components, null for nothing.</param>
        public PhoneView(int x, int y, int width, int height, Frame? frame = null) : base(x, y, width, height, frame)
        {
        }

        /// <summary>Shows a screen, in place of what the view shows. The view frees it when it shows another.</summary>
        public void Show(ScreenLayout screen)
        {
            if (Children.Count > 0)
            {
                RemoveAll();
            }

            _title = AddTitle(screen.ShownTitle);
            if (screen.HasTextArea)
            {
                // Updated before the text areas: a key tapped reaches the text in the same pass.
                _keyboard = new Keyboard(0, Height - Keyboard.BoardHeight, Width)
                {
                    Visible = false
                };
                AddChild(_keyboard);
                screen.UseKeyboard(_keyboard);
            }

            for (int i = 0; i < screen.Components.Count; i++)
            {
                AddChild(screen.Components[i]);
            }

            for (int i = 0; i < screen.Nodes.Count; i++)
            {
                AddNode(screen.Nodes[i]);
            }

            if (screen.Dialogs.Count > 0)
            {
                _dialogs = new DialogLayer(Width, Height, screen.Dialogs);
                AddChild(_dialogs);
            }

            Place(screen);
            Screen = screen;
        }

        /// <summary>Takes everything off the view, and frees it.</summary>
        public void RemoveAll()
        {
            Screen = null;
            _title = null;
            _dialogs = null;
            _keyboard = null;
            for (int i = 0; i < Children.Count; i++)
            {
                Children[i].Dispose();
            }

            Children.Clear();
            _stack.Children.Clear();
            MarkDirty();
        }

        /// <summary>
        /// Says something under what the view shows: that an app opens, why it stopped. The screen that
        /// was shown stays as a picture: its dialog and its keyboard go, and it is not followed any
        /// more. <see cref="RemoveAll"/> takes it all off, and <see cref="Show"/> puts a screen in its place.
        /// </summary>
        public void ShowNotice(string text)
        {
            _dialogs?.Hide();
            Screen?.StopEditing();
            _keyboard?.Visible = false;
            Screen = null;
            Add(new Label(text, LabelKind.Dim, true, ContentWidth) { MaxLines = NoticeLines }, Alignment.Start);
            Arrange();
        }

        /// <summary>
        /// The components take the finger, whose events run the app's code, and the view then shows
        /// what that code changed. Call it once a pass while the view is shown.
        /// </summary>
        public override void Update()
        {
            if (IsAsking)
            {
                _dialogs?.Update();
            }
            else
            {
                base.Update();
            }

            Refresh();
        }

        /// <summary>
        /// Shows what changed of the screen: its title, the page shown, a dialog opened or closed, the
        /// keyboard, a component that wants another size. Call it after code that ran outside of <see cref="Update"/>.
        /// </summary>
        public virtual void Refresh()
        {
            if (Screen is not ScreenLayout screen)
            {
                return;
            }

            // The page shown may be another, with a title of its own.
            bool moved = false;
            if (_title is ScaledLabel title && title.Text != screen.ShownTitle)
            {
                title.Text = screen.ShownTitle;
                moved = true;
            }

            moved |= ShowKeyboard(screen);
            if (moved || screen.ChangedSincePlaced())
            {
                Place(screen);
            }

            ShowDialogs(screen);
        }

        /// <summary>
        /// Back was pressed: it leaves the dialog that is open, else it hides the keyboard, else it is
        /// the app's when its layout names an event for it that the app answers.
        /// </summary>
        /// <returns>False when nothing took it: the system leaves the screen.</returns>
        public virtual bool TakeBack()
        {
            if (Screen is not ScreenLayout screen)
            {
                return false;
            }

            bool taken = screen.TakeBack();
            Refresh();
            return taken;
        }

        /// <summary>While a dialog is open, only its layer is drawn again: what changes under it shows when it closes.</summary>
        public override bool HasChanged()
        {
            if (!IsAsking || _dialogs is not DialogLayer dialogs)
            {
                return base.HasChanged();
            }

            bool changed = IsDirty() || ForceDirty;
            changed |= dialogs.HasChanged();
            if (changed)
            {
                MarkChildChanged();
            }

            return changed;
        }

        public override void Draw()
        {
            if (!IsAsking || _dialogs is not DialogLayer dialogs)
            {
                base.Draw();
                return;
            }

            // The layer covers the view, with what it showed when the dialog opened.
            dialogs.Draw(this);
            dialogs.MarkCleaned();
        }

        /// <summary>Adds a title, in large letters, under what is there.</summary>
        /// <returns>The title, for a view that changes what it says.</returns>
        protected ScaledLabel AddTitle(string title)
        {
            ScaledLabel label = new(title, Theme.Colors.Text, TitleScale, 0, 0);
            Add(label, Alignment.Start);
            return label;
        }

        /// <summary>
        /// Adds a component under the ones already there. Stretch gives it the content's width; the
        /// other alignments keep its own and place it left, centered or right. <see cref="Arrange"/>
        /// places it.
        /// </summary>
        /// <param name="alignment">Where the component sits across the view.</param>
        /// <param name="topMargin">Space above the component, on top of the one between two components.</param>
        protected void Add(Component component, Alignment alignment = Alignment.Stretch, int topMargin = 0)
        {
            AddChild(component);
            AddNode(new ComponentNode(component)
            {
                HorizontalAlignment = alignment,
                Margin = new Thickness(0, topMargin, 0, 0)
            });
        }

        /// <summary>Adds a node of components under the ones already there. The components are children of the view (AddChild).</summary>
        protected void AddNode(LayoutNode node)
        {
            _stack.Children.Add(node);
        }

        /// <summary>Places the components added so far.</summary>
        protected void Arrange()
        {
            int below = _keyboard is { Visible: true } ? Keyboard.BoardHeight : 0;
            _stack.Measure();
            _stack.Arrange(0, 0, Width, Height - below);
            MarkDirty();
        }

        private void Place(ScreenLayout screen)
        {
            Arrange();
            screen.MarkPlaced();
        }

        /// <summary>Shows the keyboard while a text area is edited, and hides it otherwise.</summary>
        /// <returns>True when it came or went: the components are to be placed again.</returns>
        private bool ShowKeyboard(ScreenLayout screen)
        {
            bool wanted = screen.IsEditing;
            if (_keyboard is null || _keyboard.Visible == wanted)
            {
                return false;
            }

            _keyboard.Visible = wanted;
            MarkDirty();
            return true;
        }

        /// <summary>Puts the dialog the layout has open over the rest, or takes it off.</summary>
        private void ShowDialogs(ScreenLayout screen)
        {
            Dialog? wanted = screen.OpenDialog;
            if (_dialogs is null || ReferenceEquals(wanted, _dialogs.Open))
            {
                return;
            }

            _dialogs.Hide();
            if (wanted is not null)
            {
                // A dialog brings its own keyboard: a text area that is edited stops first.
                screen.StopEditing();
                if (ShowKeyboard(screen))
                {
                    Place(screen);
                }

                // The view as it is now, without the layer, for the layer to dim.
                base.Draw();
                _dialogs.Show(wanted, GetBuffer());
            }

            MarkDirty();
        }
    }
}
