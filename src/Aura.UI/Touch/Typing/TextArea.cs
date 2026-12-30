// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A text of many lines a finger reads and changes: the lines are cut to the area's width in
    /// the kit's font, a finger drags them as it drags a list, and a tap puts the caret where it
    /// lands and starts the editing. The keys go in at the caret, from the keyboard on the screen and from
    /// one that is plugged in alike: Enter starts a line, Backspace takes the character
    /// before the caret away, and the arrows move the caret.
    /// <para>
    /// The keyboard on the screen is the host's, which shows it where its screen has room for
    /// it while <see cref="IsEditing"/> is true: at the bottom, and the area shorter above it.
    /// The area only turns its Shift on at the start of a line (<see cref="Keyboard"/>).
    /// </para>
    /// <para>
    /// Every key that changes the text is followed by <see cref="Changed"/>, once a pass. Code
    /// that sets <see cref="Text"/> raises nothing.
    /// </para>
    /// <para>
    /// On a watch, which has no keyboard, the text is read and not changed, and scrolls with the
    /// rest.
    /// </para>
    /// </summary>
    public sealed partial class TextArea : ScrollingComponent
    {
        /// <summary>The most characters an area holds.</summary>
        public const int MaxLength = 65536;

        private const int Padding = 20;

        /// <summary>Space between two lines.</summary>
        private const int LineGap = 4;

        private const int CaretWidth = 3;

        private const string WindowsBreak = "\r\n";
        private const string LineBreak = "\n";

        /// <summary>Where each line starts in the text, and where it ends: a line break ends a line and is in none.</summary>
        private readonly List<int> _starts = [];
        private readonly List<int> _ends = [];

        private string _text = string.Empty;
        private int _caretIndex;
        private bool _editing;

        /// <summary>A key changed the text in this pass: <see cref="Changed"/> follows.</summary>
        private bool _changed;

        /// <summary>How far from the left of the lines Up and Down keep the caret, -1 until one of them is typed.</summary>
        private int _goalX = -1;

        /// <summary>The text came from a file whose lines end with a carriage return and a line feed.</summary>
        private bool _windowsBreaks;

        /// <summary>Called after keys changed the text, once a pass. Not called when code sets the text.</summary>
        public Action? Changed { get; set; }

        /// <summary>
        /// The keyboard on the screen the host shows while the area edits, null for none: the
        /// area turns its Shift on while the caret is at the start of a line. The host places it,
        /// shows it and hides it.
        /// </summary>
        public Keyboard? Keyboard { get; set; }

        /// <summary>
        /// What the area holds, a line break between two lines. Setting it puts the caret at its
        /// start and scrolls to the top. A text longer than an area holds is cut.
        /// </summary>
        public string Text
        {
            get => _text;
            set
            {
                _text = value.Length > MaxLength ? value.Substring(0, MaxLength) : value;
                _windowsBreaks = false;
                _caretIndex = 0;
                _goalX = -1;
                _watchWidth = 0;
                Wrap();
                JumpTo(0);
                MarkDirty();
            }
        }

        /// <summary>
        /// The text as a file holds it. The area has a line feed at the end of a line, and a file
        /// written on Windows has a carriage return before it: a text given here is given back with
        /// the ends its lines had.
        /// </summary>
        public string FileText
        {
            get => _windowsBreaks ? _text.Replace(LineBreak, WindowsBreak) : _text;
            set
            {
                bool windowsBreaks = value.Contains(WindowsBreak);
                Text = windowsBreaks ? value.Replace(WindowsBreak, LineBreak) : value;
                _windowsBreaks = windowsBreaks;
            }
        }

        /// <summary>Where the caret is: how many characters of the text are before it.</summary>
        public int CaretIndex => _caretIndex;

        /// <summary>
        /// Whether the area takes the keys: its caret shows, and the host shows a keyboard. A tap
        /// on the lines starts it.
        /// </summary>
        public bool IsEditing
        {
            get => _editing;
            set
            {
                if (value == _editing)
                {
                    return;
                }

                _editing = value;
                JumpTo(Offset);
                ShiftAtLineStart();
                ShowCaret();
                MarkDirty();
            }
        }

        /// <param name="width">The area's width, which its lines take.</param>
        /// <param name="height">The area's height, until it is given another.</param>
        public TextArea(int x, int y, int width, int height) : base(x, y, width, height)
        {
            Wrap();
        }

        private static int LineHeight => Style.Body.Height + LineGap;

        protected override int ContentHeight => (Padding * 2) + (_starts.Count * LineHeight);

        /// <summary>
        /// The area was given another size, as the host's keyboard comes and goes: the lines stay
        /// within it, and the caret in sight.
        /// </summary>
        public override void SetSize(int width, int height)
        {
            bool wider = width != Width;
            base.SetSize(width, height);
            if (wider)
            {
                Wrap();
            }

            JumpTo(Offset);
            ShowCaret();
        }

        /// <summary>
        /// The keys first, then the finger: a press and a release on the lines put the caret, and a
        /// finger that moves along them drags them. A host that updates its keyboard before the
        /// area has the keys tapped on it reach the text in the same pass.
        /// </summary>
        public override void Update()
        {
            if (_editing)
            {
                TakeKeys();
            }

            base.Update();
            if (_changed)
            {
                _changed = false;
                Changed?.Invoke();
            }
        }

        public override void Measure(int width)
        {
            if (!Style.IsWatch)
            {
                MeasuredHeight = Height;
                return;
            }

            MeasuredHeight = MeasureOnWatch(width);
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsWatch)
            {
                PaintOnWatch(painter, top);
                return;
            }

            PaintOnPhone(painter);
        }

        /// <summary>On a phone the whole area takes a tap, which puts the caret where it lands.</summary>
        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            return Style.IsWatch ? NoItem : 0;
        }

        public override void Tap(int item)
        {
            PlaceCaret(Gui.Pointer.X, Gui.Pointer.Y);
            if (_editing)
            {
                ShiftAtLineStart();
                ShowCaret();
            }
            else
            {
                IsEditing = true;
            }

            MarkDirty();
        }
    }
}
