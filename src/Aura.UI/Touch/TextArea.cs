// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Skin;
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
    /// </summary>
    public sealed class TextArea : Component
    {
        /// <summary>The most characters an area holds.</summary>
        public const int MaxLength = 65536;

        private const int Padding = 20;

        /// <summary>Space between two lines.</summary>
        private const int LineGap = 4;

        private const int CaretWidth = 3;

        /// <summary>How many spaces the Tab key types.</summary>
        private const int TabSpaces = 4;

        private const int ThumbWidth = 6;
        private const int ThumbInset = 6;
        private const int MinThumbHeight = 40;

        // A finger drags and throws the lines as it does a list's rows (TouchList).
        private const int DragDistance = 14;
        private const long SpeedWindowMilliseconds = 50;
        private const int MaxSpeed = 5000;
        private const int StopSpeed = 40;
        private const int Friction = 2;
        private const long MaxStepMilliseconds = 100;

        private readonly Frame _caret;
        private readonly Frame _thumb;
        private readonly Frame _corners;

        /// <summary>Where each line starts in the text, and where it ends: a line break ends a line and is in none.</summary>
        private readonly List<int> _starts = [];
        private readonly List<int> _ends = [];

        private string _text = string.Empty;
        private int _caretIndex;
        private bool _editing;

        /// <summary>How far the lines are scrolled: the pixel of them at the top of the area.</summary>
        private int _offset;

        /// <summary>A key changed the text in this pass: <see cref="Changed"/> follows.</summary>
        private bool _changed;

        /// <summary>How far from the left of the lines Up and Down keep the caret, -1 until one of them is typed.</summary>
        private int _goalX = -1;

        /// <summary>True from a press on the lines until the finger lifts.</summary>
        private bool _tracking;

        /// <summary>The finger moved far enough to drag the lines: it puts no caret when it lifts.</summary>
        private bool _dragging;

        private int _pressY;
        private int _pressOffset;
        private int _lastY;
        private long _lastTime;

        /// <summary>The speed the lines move at on their own, in pixels a second: positive towards the end.</summary>
        private int _speed;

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
                _caretIndex = 0;
                _goalX = -1;
                _offset = 0;
                _speed = 0;
                Wrap();
                MarkDirty();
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
                _speed = 0;

                ShiftAtLineStart();
                ShowCaret();
                MarkDirty();
            }
        }

        /// <param name="width">The area's width, which its lines take.</param>
        /// <param name="height">The area's height, until it is given another.</param>
        public TextArea(int x, int y, int width, int height) : base(x, y, width, height)
        {
            SetNormalFrame(TouchSkin.GetFrame("list"));
            _caret = TouchSkin.GetFrame("cursor.caret");
            _thumb = TouchSkin.GetFrame("rail.vertical.thumb");
            _corners = TouchSkin.GetFrame("list.mask");
            Wrap();
        }

        private static int LineHeight => Gui.Font.Height + LineGap;

        /// <summary>How far the lines can be scrolled: what of them the area has no room for.</summary>
        private int MaxOffset => Math.Max(0, (Padding * 2) + (_starts.Count * LineHeight) - Height);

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

            ScrollTo(_offset);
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

            PointerManager pointer = Gui.Pointer;
            long now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
            if (pointer.IsLeftPressOn(this))
            {
                Press(pointer, now);
            }
            else if (_tracking && pointer.IsLeftButtonDown)
            {
                Track(pointer, now);
            }
            else if (_tracking)
            {
                Release(pointer, now);
            }
            else
            {
                Glide(now);
            }

            if (_changed)
            {
                _changed = false;
                Changed?.Invoke();
            }
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            int textHeight = Height;
            DrawFrame(Frame, 0, 0, Width, textHeight);

            // The characters are drawn one by one where Advance puts them, which is where the
            // caret and a tap find them.
            Font font = Gui.Font;
            int lineHeight = LineHeight;
            int argb = TouchSkin.TextColor.ToArgb();
            int right = Width - Padding;
            int first = Math.Max(0, (_offset - Padding) / lineHeight);
            for (int line = first; line < _starts.Count; line++)
            {
                int y = Padding + (line * lineHeight) - _offset;
                if (y >= textHeight)
                {
                    break;
                }

                int x = Padding;
                for (int i = _starts[line]; i < _ends[line] && x < right; i++)
                {
                    char c = _text[i];
                    if (c > ' ')
                    {
                        DrawChar(c, font, argb, x, y);
                    }

                    x += Advance(font, c);
                }
            }

            if (_editing)
            {
                int line = LineOf(_caretIndex);
                int x = Math.Min(Padding + XOf(line, _caretIndex), right);
                int y = Padding + (line * lineHeight) - _offset;
                if (y + font.Height > 0 && y < textHeight)
                {
                    DrawFrame(_caret, x - 1, y, CaretWidth, font.Height);
                }
            }

            int scrollable = MaxOffset;
            if (scrollable > 0)
            {
                // A line cut by the area's edge is drawn square to it: the skin puts the screen's
                // color back around the card's round corners.
                DrawFrame(_corners, 0, 0, Width, textHeight);
                int rail = textHeight - (ThumbInset * 2);
                int height = Math.Max(MinThumbHeight, (int)((long)rail * textHeight / (textHeight + scrollable)));
                int top = ThumbInset + (int)((long)(rail - height) * _offset / scrollable);
                DrawFrame(_thumb, Width - ThumbInset - ThumbWidth, top, ThumbWidth, height);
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

        private void Press(PointerManager pointer, long now)
        {
            // A finger on lines that still move stops them, and puts no caret when it lifts.
            _tracking = true;
            _dragging = _speed != 0;
            _speed = 0;
            _pressY = pointer.Y;
            _pressOffset = _offset;
            _lastY = pointer.Y;
            _lastTime = now;
        }

        private void Track(PointerManager pointer, long now)
        {
            int moved = pointer.Y - _pressY;
            if (!_dragging && Math.Abs(moved) > DragDistance && MaxOffset > 0)
            {
                _dragging = true;
                _lastY = pointer.Y;
                _lastTime = now;
            }

            if (!_dragging)
            {
                return;
            }

            ScrollTo(_pressOffset - moved);

            // The speed the finger had over the last moments is the one it throws the lines with.
            long elapsed = now - _lastTime;
            if (elapsed >= SpeedWindowMilliseconds)
            {
                _speed = (int)Math.Clamp((_lastY - pointer.Y) * 1000L / elapsed, -MaxSpeed, MaxSpeed);
                _lastY = pointer.Y;
                _lastTime = now;
            }
        }

        private void Release(PointerManager pointer, long now)
        {
            _tracking = false;
            _lastTime = now;
            if (_dragging)
            {
                _dragging = false;
                return;
            }

            // A tap is the release seen on the lines. An area hidden while the finger was down
            // comes back with the button already up: that one is not a tap.
            if (pointer.IsLeftButtonReleased && IsInside(pointer.X, pointer.Y))
            {
                PlaceCaret(pointer.X, pointer.Y);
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

        /// <summary>Moves the lines at the speed the finger left them, which wears off.</summary>
        private void Glide(long now)
        {
            if (_speed == 0)
            {
                return;
            }

            // A pass too short to move the lines a pixel leaves its time to the next one.
            long elapsed = Math.Min(now - _lastTime, MaxStepMilliseconds);
            int step = (int)(_speed * elapsed / 1000);
            if (step == 0)
            {
                return;
            }

            _lastTime = now;
            ScrollTo(_offset + step);
            _speed -= (int)(_speed * Friction * elapsed / 1000);
            if (Math.Abs(_speed) < StopSpeed || _offset == 0 || _offset == MaxOffset)
            {
                _speed = 0;
            }
        }

        /// <summary>Puts the caret between the two characters nearest to a point of the panel.</summary>
        private void PlaceCaret(int panelX, int panelY)
        {
            int line = Math.Clamp((panelY - AbsoluteY - Padding + _offset) / LineHeight, 0, _starts.Count - 1);
            _caretIndex = IndexAt(line, panelX - AbsoluteX - Padding);
            _goalX = -1;
        }

        /// <summary>How far from the left of the lines a place of a line is, in pixels.</summary>
        private int XOf(int line, int index)
        {
            Font font = Gui.Font;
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
            Font font = Gui.Font;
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
            if (top - Padding < _offset)
            {
                ScrollTo(top - Padding);
            }
            else if (top + LineHeight + Padding > _offset + Height)
            {
                ScrollTo(top + LineHeight + Padding - Height);
            }
        }

        private void ScrollTo(int offset)
        {
            int clamped = Math.Clamp(offset, 0, MaxOffset);
            if (clamped != _offset)
            {
                _offset = clamped;
                MarkDirty();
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

            Font font = Gui.Font;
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
