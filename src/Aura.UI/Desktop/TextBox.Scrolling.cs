/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box: its scroll bars
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using Aura.UI.Skins;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The part of the text that shows, and the two scroll bars that move it.
    /// </summary>
    public partial class TextBox
    {
        // Thickness of the skin's rails.
        private const int ScrollBarSize = 15;

        private const int MinThumbSize = 16;

        // One line: first character shown. Several lines: first column and first line shown.
        private int _scrollOffset = 0;

        private int _scrollX = 0;
        private int _scrollY = 0;

        private enum ScrollDrag
        {
            None,
            Horizontal,
            Vertical
        }

        private Frame _horizontalRail;
        private Frame _horizontalThumb;
        private Frame _horizontalThumbHighlighted;
        private Frame _horizontalThumbPressed;
        private Frame _verticalRail;
        private Frame _verticalThumb;
        private Frame _verticalThumbHighlighted;
        private Frame _verticalThumbPressed;

        // The thumb frames last drawn, to redraw when the mouse highlights or leaves a thumb.
        private Frame _drawnHorizontalThumb;

        private Frame _drawnVerticalThumb;
        private ScrollDrag _dragging = ScrollDrag.None;

        // Mouse minus the thumb's start, along the bar being dragged.
        private int _scrollGrab;

        // The cursor after a line's last character takes a column too.
        private int ContentColumns => LongestLine + 1;

        private int ColumnsIn(int width) => Math.Max(1, (width - 2 * TextPadding) / Gui.Font.Width);
        private int LinesIn(int height) => Math.Max(1, (height - TextPadding) / Gui.Font.Height);

        /// <summary>
        /// The scroll bars the text needs. Each takes room from the other direction: a vertical bar
        /// can make the lines too wide for the box, and a horizontal one the text too tall.
        /// </summary>
        private void GetScrollBars(out bool horizontal, out bool vertical)
        {
            horizontal = false;
            vertical = false;

            if (!Multiline)
            {
                return;
            }

            horizontal = ContentColumns > ColumnsIn(Width);
            vertical = Lines.Length > LinesIn(horizontal ? Height - 1 - ScrollBarSize : Height);

            if (vertical && !horizontal)
            {
                horizontal = ContentColumns > ColumnsIn(Width - 1 - ScrollBarSize);
            }
        }

        private bool HasHorizontalScrollBar
        {
            get
            {
                bool horizontal, vertical;
                GetScrollBars(out horizontal, out vertical);
                return horizontal;
            }
        }

        private bool HasVerticalScrollBar
        {
            get
            {
                bool horizontal, vertical;
                GetScrollBars(out horizontal, out vertical);
                return vertical;
            }
        }

        // The box less its scroll bars, which sit inside the input frame's 1-pixel border.
        private int TextAreaWidth => HasVerticalScrollBar ? Width - 1 - ScrollBarSize : Width;

        private int TextAreaHeight => HasHorizontalScrollBar ? Height - 1 - ScrollBarSize : Height;
        private int VisibleColumns => ColumnsIn(TextAreaWidth);
        private int VisibleLines => LinesIn(TextAreaHeight);
        private int MaxScrollX => Math.Max(0, ContentColumns - VisibleColumns);
        private int MaxScrollY => Math.Max(0, Lines.Length - VisibleLines);

        // The horizontal bar under the text and the vertical bar on its right; with both, the corner
        // between them stays empty.
        private int HorizontalBarX => 1;

        private int HorizontalBarY => Height - 1 - ScrollBarSize;
        private int HorizontalBarWidth => Math.Max(0, (HasVerticalScrollBar ? Width - 1 - ScrollBarSize : Width - 1) - HorizontalBarX);
        private int VerticalBarX => Width - 1 - ScrollBarSize;
        private int VerticalBarY => 1;
        private int VerticalBarHeight => Math.Max(0, (HasHorizontalScrollBar ? Height - 1 - ScrollBarSize : Height - 1) - VerticalBarY);

        // A thumb is as long, relative to its bar, as the part of the text in view.
        private int HorizontalThumbWidth => Math.Min(HorizontalBarWidth, Math.Max(MinThumbSize, HorizontalBarWidth * VisibleColumns / ContentColumns));

        private int HorizontalThumbX => HorizontalBarX + (MaxScrollX > 0 ? (HorizontalBarWidth - HorizontalThumbWidth) * _scrollX / MaxScrollX : 0);
        private int VerticalThumbHeight => Math.Min(VerticalBarHeight, Math.Max(MinThumbSize, VerticalBarHeight * VisibleLines / Lines.Length));
        private int VerticalThumbY => VerticalBarY + (MaxScrollY > 0 ? (VerticalBarHeight - VerticalThumbHeight) * _scrollY / MaxScrollY : 0);

        /// <summary>
        /// Drags the thumb while the button its rail was pressed with is down, and highlights the
        /// thumb under the mouse.
        /// </summary>
        private void UpdateScrollBar()
        {
            bool horizontal, vertical;
            GetScrollBars(out horizontal, out vertical);

            if (!Gui.Pointer.IsLeftButtonDown
                || (_dragging == ScrollDrag.Horizontal && !horizontal)
                || (_dragging == ScrollDrag.Vertical && !vertical))
            {
                _dragging = ScrollDrag.None;
            }

            if (_dragging == ScrollDrag.Horizontal)
            {
                ScrollToThumbX(Gui.Pointer.X - AbsoluteX - _scrollGrab);
            }
            else if (_dragging == ScrollDrag.Vertical)
            {
                ScrollToThumbY(Gui.Pointer.Y - AbsoluteY - _scrollGrab);
            }

            if ((horizontal && GetHorizontalThumbFrame() != _drawnHorizontalThumb)
                || (vertical && GetVerticalThumbFrame() != _drawnVerticalThumb))
            {
                MarkDirty();
            }
        }

        /// <summary>
        /// Scrolls so the horizontal thumb starts at that x (box coordinates).
        /// </summary>
        private void ScrollToThumbX(int thumbX)
        {
            int range = HorizontalBarWidth - HorizontalThumbWidth;
            int scrollX = range > 0 ? ((thumbX - HorizontalBarX) * MaxScrollX + range / 2) / range : 0;
            scrollX = Math.Max(0, Math.Min(scrollX, MaxScrollX));

            if (scrollX != _scrollX)
            {
                _scrollX = scrollX;
                MarkDirty();
            }
        }

        /// <summary>
        /// Scrolls so the vertical thumb starts at that y (box coordinates).
        /// </summary>
        private void ScrollToThumbY(int thumbY)
        {
            int range = VerticalBarHeight - VerticalThumbHeight;
            int scrollY = range > 0 ? ((thumbY - VerticalBarY) * MaxScrollY + range / 2) / range : 0;
            scrollY = Math.Max(0, Math.Min(scrollY, MaxScrollY));

            if (scrollY != _scrollY)
            {
                _scrollY = scrollY;
                MarkDirty();
            }
        }

        private Frame GetHorizontalThumbFrame()
        {
            if (_dragging == ScrollDrag.Horizontal)
            {
                return _horizontalThumbPressed;
            }

            int x = Gui.Pointer.X - AbsoluteX;
            int y = Gui.Pointer.Y - AbsoluteY;
            bool over = x >= HorizontalThumbX && x < HorizontalThumbX + HorizontalThumbWidth && y >= HorizontalBarY && y < HorizontalBarY + ScrollBarSize;

            return over ? _horizontalThumbHighlighted : _horizontalThumb;
        }

        private Frame GetVerticalThumbFrame()
        {
            if (_dragging == ScrollDrag.Vertical)
            {
                return _verticalThumbPressed;
            }

            int x = Gui.Pointer.X - AbsoluteX;
            int y = Gui.Pointer.Y - AbsoluteY;
            bool over = x >= VerticalBarX && x < VerticalBarX + ScrollBarSize && y >= VerticalThumbY && y < VerticalThumbY + VerticalThumbHeight;

            return over ? _verticalThumbHighlighted : _verticalThumb;
        }

        /// <summary>
        /// Scrolls so the cursor is in view.
        /// </summary>
        private void ScrollToCursor()
        {
            if (!Multiline)
            {
                AdjustScrollOffset();
                return;
            }

            int columns = VisibleColumns;

            if (_cursorPosition < _scrollX)
            {
                _scrollX = _cursorPosition;
            }
            else if (_cursorPosition >= _scrollX + columns)
            {
                _scrollX = _cursorPosition - columns + 1;
            }

            int lines = VisibleLines;

            if (_linePosition < _scrollY)
            {
                _scrollY = _linePosition;
            }
            else if (_linePosition >= _scrollY + lines)
            {
                _scrollY = _linePosition - lines + 1;
            }
        }

        private void AdjustScrollOffset()
        {
            int maxVisibleChars = Width / Gui.Font.Width - 1;
            if (_cursorPosition < _scrollOffset)
            {
                _scrollOffset = _cursorPosition;
            }
            else if (_cursorPosition > _scrollOffset + maxVisibleChars)
            {
                _scrollOffset = _cursorPosition - maxVisibleChars;
            }
        }

        private void AdjustScrollOffsetToEnd()
        {
            _scrollOffset = Math.Max(0, Text.Length - (Width / Gui.Font.Width) + 1);
        }
    }
}
