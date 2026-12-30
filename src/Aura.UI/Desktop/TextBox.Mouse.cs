/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box: the mouse
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The mouse in the text: a click puts the cursor, a drag selects, a double click takes a word.
    /// </summary>
    public partial class TextBox
    {
        // The left button pressed on the text is still down: the cursor follows the mouse.
        private bool _selecting = false;

        private const int WordKind = 0;
        private const int SpaceKind = 1;
        private const int OtherKind = 2;

        public override void HandleLeftClick()
        {
            int x = Gui.Pointer.X - AbsoluteX;
            int y = Gui.Pointer.Y - AbsoluteY;

            _selecting = false;

            if (!IsInside(Gui.Pointer.X, Gui.Pointer.Y))
            {
                _isSelected = false;
                return;
            }

            TextBox focusedComponent = Gui.Pointer.FocusedComponent as TextBox;

            if (focusedComponent != null)
            {
                focusedComponent._isSelected = false;
                focusedComponent._cursorVisible = false;
                focusedComponent.MarkDirty();
            }

            _isSelected = true;
            Gui.Pointer.FocusedComponent = this;
            _preferredColumn = -1;

            bool horizontal, vertical;
            GetScrollBars(out horizontal, out vertical);

            // On a rail: drag its thumb, brought under the mouse when the press is beside it.
            if (vertical && x >= VerticalBarX && y < VerticalBarY + VerticalBarHeight)
            {
                bool onThumb = y >= VerticalThumbY && y < VerticalThumbY + VerticalThumbHeight;
                _scrollGrab = onThumb ? y - VerticalThumbY : VerticalThumbHeight / 2;
                _dragging = ScrollDrag.Vertical;
                ScrollToThumbY(y - _scrollGrab);
                MarkDirty();
            }
            else if (horizontal && y >= HorizontalBarY && x < HorizontalBarX + HorizontalBarWidth)
            {
                bool onThumb = x >= HorizontalThumbX && x < HorizontalThumbX + HorizontalThumbWidth;
                _scrollGrab = onThumb ? x - HorizontalThumbX : HorizontalThumbWidth / 2;
                _dragging = ScrollDrag.Horizontal;
                ScrollToThumbX(x - _scrollGrab);
                MarkDirty();
            }
            else if ((vertical && x >= VerticalBarX) || (horizontal && y >= HorizontalBarY))
            {
                // The corner between the bars.
            }
            else
            {
                // The cursor goes to the character boundary nearest the click, and the selection
                // starts there: from where it started with Shift held.
                ClampCursor();
                PositionAt(x, y, out _linePosition, out _cursorPosition);

                if (!KeyboardManager.ShiftPressed)
                {
                    CollapseSelection();
                }

                _selecting = true;
                _cursorVisible = true;
                ScrollToCursor();
                MarkDirty();
            }
        }

        /// <summary>
        /// The second click of a double click selects the word under the mouse (a password, all of it).
        /// </summary>
        public override void HandleLeftDoubleClick()
        {
            HandleLeftClick();

            // On a scroll bar, or out of the box.
            if (!_selecting)
            {
                return;
            }

            _selecting = false;

            if (Password)
            {
                SelectAll();
                return;
            }

            string line = Multiline ? Lines[_linePosition] : _text;
            int x = Gui.Pointer.X - AbsoluteX;
            int first = Multiline ? _scrollX : _scrollOffset;
            int index = first + FloorDivide(x - TextPadding, Gui.Font.Width);

            if (index < 0 || index >= line.Length)
            {
                return;
            }

            // The characters around it of the same kind: a word, spaces, or one other character.
            int kind = KindOf(line[index]);
            int start = index;
            int end = index + 1;

            if (kind != OtherKind)
            {
                while (start > 0 && KindOf(line[start - 1]) == kind)
                {
                    start--;
                }

                while (end < line.Length && KindOf(line[end]) == kind)
                {
                    end++;
                }
            }

            _anchorLine = _linePosition;
            _anchorPosition = start;
            _cursorPosition = end;
            ScrollToCursor();
            MarkDirty();
        }

        /// <summary>
        /// A right click gives the box the keys, its selection kept, and opens Cut, Copy, Paste and
        /// Select all.
        /// </summary>
        public override void HandleRightClick()
        {
            TextBox focused = Gui.Pointer.FocusedComponent as TextBox;

            if (focused != null && focused != this)
            {
                focused.SetSelected(false);
            }

            SetSelected(true);
            Gui.Pointer.FocusedComponent = this;

            if (_menu == null)
            {
                _menu = new EditMenu(
                    new string[] { "Cut", "Copy", "Paste", "Select all" },
                    new Action[] { Cut, Copy, Paste, SelectAll },
                    new Func<bool>[] { CanCopy, CanCopy, CanPaste, () => _text.Length > 0 });
                ContextMenu = _menu;
            }

            _menu.Refresh();
            base.HandleRightClick();
        }

        /// <summary>
        /// While the button pressed on the text is down, the cursor follows the mouse: the text from
        /// where the press was is selected, and the view scrolls when the mouse is out of it.
        /// </summary>
        private void UpdateSelection()
        {
            if (!_selecting)
            {
                return;
            }

            if (!Gui.Pointer.IsLeftButtonDown)
            {
                _selecting = false;
                return;
            }

            int line, column;
            PositionAt(Gui.Pointer.X - AbsoluteX, Gui.Pointer.Y - AbsoluteY, out line, out column);

            if (line != _linePosition || column != _cursorPosition)
            {
                _linePosition = line;
                _cursorPosition = column;
                _cursorVisible = true;
                ScrollToCursor();
                MarkDirty();
            }
        }

        /// <summary>
        /// The character boundary nearest that point (box coordinates), as a line and a column. Out of
        /// the text in view, it is past its edge, so that dragging there scrolls.
        /// </summary>
        private void PositionAt(int x, int y, out int line, out int column)
        {
            int first = Multiline ? _scrollX : _scrollOffset;
            column = first + FloorDivide(x - TextPadding + Gui.Font.Width / 2, Gui.Font.Width);
            line = 0;

            if (Multiline)
            {
                string[] lines = Lines;
                line = Math.Max(0, Math.Min(_scrollY + FloorDivide(y - TextPadding, Gui.Font.Height), lines.Length - 1));
                column = Math.Max(0, Math.Min(column, lines[line].Length));
            }
            else
            {
                column = Math.Max(0, Math.Min(column, _text.Length));
            }
        }

        // Rounded down, also for a point left of or above the text.
        private static int FloorDivide(int value, int divisor)
        {
            return value >= 0 ? value / divisor : -((divisor - 1 - value) / divisor);
        }

        private static int KindOf(char c)
        {
            if (char.IsLetterOrDigit(c) || c == '_')
            {
                return WordKind;
            }

            return char.IsWhiteSpace(c) ? SpaceKind : OtherKind;
        }
    }
}
