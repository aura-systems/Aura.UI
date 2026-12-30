// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using Cosmos.Kernel.System.Graphics.Fonts;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A text of many lines a finger reads and changes: the lines are cut to the area's width in
    /// the kit's font, a finger drags them as it drags a list, and a tap puts the caret where it
    /// lands and starts the editing. The keys go in at the caret, those of the keyboard on the screen and
    /// those of a keyboard plugged in alike: Enter starts a line, Backspace takes the character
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
    /// In a column, which has no keyboard, the text is read and not changed, and scrolls with the
    /// rest.
    /// </para>
    /// </summary>
    public sealed class TextArea : ScrollingComponent
    {
        /// <summary>The most characters an area holds.</summary>
        public const int MaxLength = 65536;

        private const int Padding = 20;

        /// <summary>Space between two lines.</summary>
        private const int LineGap = 4;

        private const int CaretWidth = 3;

        /// <summary>How many spaces the Tab key types.</summary>
        private const int TabSpaces = 4;

        /// <summary>In a column, the most lines that are shown, and the widest one is: it sits away from the round edge.</summary>
        private const int MaxColumnLines = 2000;
        private const int MaxColumnWidth = 312;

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

        /// <summary>In a column, the lines as they are shown, and the width they were cut for: 0 once the text changed.</summary>
        private readonly List<FittedText> _columnLines = [];
        private int _columnWidth;

        /// <summary>The text came from a file whose lines end with a carriage return and a line feed.</summary>
        private bool _windowsBreaks;

        /// <summary>Called after keys changed the text, once a pass. Not called when code sets the text.</summary>
        public Action? Changed { get; set; }

        /// <summary>
        /// The keyboard on the screen the host shows while the area edits, null for none: the
        /// area turns its Shift on while the caret is at the start of a line. The host places it,
        /// shows it and hides it.
        /// </summary>
        public TouchKeyboard? Keyboard { get; set; }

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
                _columnWidth = 0;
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
            if (!Style.IsColumn)
            {
                MeasuredHeight = Height;
                return;
            }

            int lineWidth = Math.Min(width, MaxColumnWidth);
            if (lineWidth != _columnWidth)
            {
                _columnWidth = lineWidth;
                _columnLines.Clear();
                foreach (string line in TextLines.Wrap(_text.Length == 0 ? Style.NoTextNote : _text, Style.Small, lineWidth, MaxColumnLines))
                {
                    _columnLines.Add(new FittedText(line, Style.Small));
                }
            }

            MeasuredHeight = _columnLines.Count * Style.Small.Height;
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsColumn)
            {
                PaintInColumn(painter, top);
                return;
            }

            painter.DrawFrame(TouchSkin.GetFrame("list"), 0, 0, Width, Height);

            // The characters are drawn one by one where Advance puts them, which is where the
            // caret and a tap find them.
            Font font = Style.Body;
            int lineHeight = LineHeight;
            int right = Width - Padding;
            int first = Math.Max(0, (Offset - Padding) / lineHeight);
            for (int line = first; line < _starts.Count; line++)
            {
                int y = Padding + (line * lineHeight) - Offset;
                if (y >= Height)
                {
                    break;
                }

                int x = Padding;
                for (int i = _starts[line]; i < _ends[line] && x < right; i++)
                {
                    char c = _text[i];
                    if (c > ' ')
                    {
                        TextDrawing.DrawChar(painter.Canvas, c, font, TouchSkin.TextColor, x, y);
                    }

                    x += Advance(font, c);
                }
            }

            if (_editing)
            {
                int line = LineOf(_caretIndex);
                int x = Math.Min(Padding + XOf(line, _caretIndex), right);
                int y = Padding + (line * lineHeight) - Offset;
                if (y + font.Height > 0 && y < Height)
                {
                    painter.DrawFrame(TouchSkin.GetFrame("cursor.caret"), x - 1, y, CaretWidth, font.Height);
                }
            }

            PaintThumb(painter);
        }

        /// <summary>On a phone the whole area takes a tap, which puts the caret where it lands.</summary>
        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            return Style.IsColumn ? NoItem : 0;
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

        private void PaintInColumn(Painter painter, int top)
        {
            Font font = Style.Small;
            for (int i = Math.Max(0, -top / font.Height); i < _columnLines.Count; i++)
            {
                int y = top + (i * font.Height);
                if (y >= painter.Height)
                {
                    break;
                }

                int room = Math.Min(painter.WidthAt(y, font.Height), MaxColumnWidth);
                painter.DrawText(_columnLines[i].For(room), font, _text.Length == 0 ? TouchSkin.DimTextColor : TouchSkin.TextColor, painter.CenterX - (room / 2), y);
            }
        }

        /// <summary>Takes the keys typed since the last pass, the keyboard's first.</summary>
        private void TakeKeys()
        {
            string before = _text;
            int caret = _caretIndex;
            while (KeyboardInput.TryGetKey(out KeyEvent key))
            {
                // A key that moves along the lines needs them cut as the text is now.
                if (!ReferenceEquals(before, _text) && key.Key is Key.UpArrow or Key.DownArrow or Key.PageUp or Key.PageDown or Key.Home or Key.End)
                {
                    _changed = true;
                    before = _text;
                    Wrap();
                }

                switch (key.Key)
                {
                    case Key.Backspace:
                        if (_caretIndex > 0)
                        {
                            _text = _text.Remove(_caretIndex - 1, 1);
                            _caretIndex--;
                        }

                        _goalX = -1;
                        break;
                    case Key.Delete:
                        if (_caretIndex < _text.Length)
                        {
                            _text = _text.Remove(_caretIndex, 1);
                        }

                        _goalX = -1;
                        break;
                    case Key.Enter:
                    case Key.NumEnter:
                        Insert("\n");
                        break;
                    case Key.Tab:
                        Insert(new string(' ', TabSpaces));
                        break;
                    case Key.LeftArrow:
                        _caretIndex = Math.Max(0, _caretIndex - 1);
                        _goalX = -1;
                        break;
                    case Key.RightArrow:
                        _caretIndex = Math.Min(_text.Length, _caretIndex + 1);
                        _goalX = -1;
                        break;
                    case Key.UpArrow:
                        MoveLines(-1);
                        break;
                    case Key.DownArrow:
                        MoveLines(1);
                        break;
                    case Key.PageUp:
                        MoveLines(-Math.Max(1, (Height - (Padding * 2)) / LineHeight));
                        break;
                    case Key.PageDown:
                        MoveLines(Math.Max(1, (Height - (Padding * 2)) / LineHeight));
                        break;
                    case Key.Home:
                        _caretIndex = _starts[LineOf(_caretIndex)];
                        _goalX = -1;
                        break;
                    case Key.End:
                        _caretIndex = LineEnd(LineOf(_caretIndex));
                        _goalX = -1;
                        break;
                    default:
                        if (IsTyped(key.KeyChar))
                        {
                            Insert(key.KeyChar.ToString());
                        }

                        break;
                }
            }

            if (!ReferenceEquals(before, _text))
            {
                _changed = true;
                Wrap();
            }

            if (_changed || caret != _caretIndex)
            {
                ShiftAtLineStart();
                ShowCaret();
                MarkDirty();
            }
        }

        /// <summary>
        /// A line starts with a capital: Shift is on while the caret is at the start of a line,
        /// whichever keyboard moved it there.
        /// </summary>
        private void ShiftAtLineStart()
        {
            if (Keyboard is not null)
            {
                Keyboard.IsShifted = _caretIndex == 0 || _text[_caretIndex - 1] == '\n';
            }
        }

        /// <summary>Puts a text at the caret, as far as the area has room, and the caret after it.</summary>
        private void Insert(string typed)
        {
            int room = MaxLength - _text.Length;
            if (room <= 0)
            {
                return;
            }

            string text = typed.Length > room ? typed.Substring(0, room) : typed;
            _text = _text.Insert(_caretIndex, text);
            _caretIndex += text.Length;
            _goalX = -1;
        }

        /// <summary>Moves the caret that many lines down, or up when negative, keeping to where it was across.</summary>
        private void MoveLines(int count)
        {
            int line = LineOf(_caretIndex);
            if (_goalX < 0)
            {
                _goalX = XOf(line, _caretIndex);
            }

            int target = Math.Clamp(line + count, 0, _starts.Count - 1);
            _caretIndex = IndexAt(target, _goalX);
        }

        /// <summary>
        /// The last place of a line the caret can be at: before its line break, or before the
        /// space a line cut at a space ends with, which the next line starts after.
        /// </summary>
        private int LineEnd(int line)
        {
            int end = _ends[line];
            bool cut = line < _starts.Count - 1 && end == _starts[line + 1];
            return cut && end > _starts[line] ? end - 1 : end;
        }

        /// <summary>Puts the caret between the two characters nearest to a point of the panel.</summary>
        private void PlaceCaret(int panelX, int panelY)
        {
            int line = Math.Clamp((panelY - AbsoluteY - Padding + Offset) / LineHeight, 0, _starts.Count - 1);
            _caretIndex = IndexAt(line, panelX - AbsoluteX - Padding);
            _goalX = -1;
        }

        /// <summary>How far from the left of the lines a place of a line is, in pixels.</summary>
        private int XOf(int line, int index)
        {
            Font font = Style.Body;
            int x = 0;
            for (int i = _starts[line]; i < index; i++)
            {
                x += Advance(font, _text[i]);
            }

            return x;
        }

        /// <summary>The place of a line nearest to a distance from the left of the lines: before a character up to its middle, after it past.</summary>
        private int IndexAt(int line, int x)
        {
            Font font = Style.Body;
            int end = LineEnd(line);
            int left = 0;
            for (int i = _starts[line]; i < end; i++)
            {
                int advance = Advance(font, _text[i]);
                if (x < left + (advance / 2))
                {
                    return i;
                }

                left += advance;
            }

            return end;
        }

        /// <summary>
        /// How far a character moves the next one. A control character (a tab of a file) is as
        /// wide as a space, which it is drawn as.
        /// </summary>
        private static int Advance(Font font, char c)
        {
            return font.GetAdvance(c < ' ' ? ' ' : c);
        }

        /// <summary>Scrolls no further than it takes to show the caret's line whole.</summary>
        private void ShowCaret()
        {
            int top = Padding + (LineOf(_caretIndex) * LineHeight);
            if (top - Padding < Offset)
            {
                JumpTo(top - Padding);
            }
            else if (top + LineHeight + Padding > Offset + Height)
            {
                JumpTo(top + LineHeight + Padding - Height);
            }
        }

        /// <summary>
        /// The line a place of the text is on: the last line that starts at it or before. A place
        /// where a line was cut at a space is the start of the next line.
        /// </summary>
        private int LineOf(int index)
        {
            int low = 0;
            int high = _starts.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (_starts[middle] <= index)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return low;
        }

        /// <summary>
        /// Cuts the text into the lines the area is wide enough for. A line ends at a line break,
        /// or after the last space that leaves it no wider than the area, and a word longer than
        /// a line is cut. A text that ends with a line break ends with an empty line, where the
        /// caret can go.
        /// </summary>
        private void Wrap()
        {
            _starts.Clear();
            _ends.Clear();

            Font font = Style.Body;
            int room = Math.Max(1, Width - (Padding * 2) - CaretWidth);
            string text = _text;
            int start = 0;
            while (true)
            {
                // The characters the line has room for, one at least. The spaces a line ends
                // with are its own, past its edge when they have to be: a line break right after
                // a full line still ends that line.
                int end = start;
                int used = 0;
                int space = -1;
                while (end < text.Length && text[end] != '\n')
                {
                    char c = text[end];
                    int advance = Advance(font, c);
                    if (c == ' ')
                    {
                        space = end;
                    }
                    else if (used + advance > room && end > start)
                    {
                        break;
                    }

                    used += advance;
                    end++;
                }

                if (end == text.Length)
                {
                    AddLine(start, end);
                    return;
                }

                if (text[end] == '\n')
                {
                    AddLine(start, end);
                    start = end + 1;
                    continue;
                }

                // Cut after the line's last space, or inside a word longer than a line.
                int cut = space >= start ? space + 1 : end;
                AddLine(start, cut);
                start = cut;
            }
        }

        private void AddLine(int start, int end)
        {
            _starts.Add(start);
            _ends.Add(end);
        }

        /// <summary>Whether a key's character is one a text holds, as a field takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
