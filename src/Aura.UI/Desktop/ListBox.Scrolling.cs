/*
* PROJECT:          Aura Operating System Development
* CONTENT:          List box: its scroll bar
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using Aura.UI.Skins;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The rows that show, and the scroll bar that moves them.
    /// </summary>
    public partial class ListBox
    {
        // The scroll bar, the size of the multiline TextBox's.
        private const int ScrollBarSize = 15;

        private const int MinThumbSize = 16;

        // The row at the top of the view.
        private int _top = 0;

        private Frame _rail;
        private Frame _thumb;
        private Frame _thumbHighlighted;
        private Frame _thumbPressed;

        // The thumb's state when last drawn: the mouse coming over it or leaving it redraws.
        private Frame _drawnThumb;

        private bool _dragging = false;

        // Where the thumb was taken, from its top.
        private int _scrollGrab;

        /// <summary>
        /// The row at the top of the view, from 0. Setting it scrolls as far as the rows go: a list
        /// whose rows are set again (ClearItems, AddItem) keeps its view.
        /// </summary>
        public int TopIndex
        {
            get
            {
                return _top;
            }
            set
            {
                _top = Math.Max(0, Math.Min(value, MaxTop));
                MarkDirty();
            }
        }

        private int VisibleRows => Math.Max(1, (Height - 2) / RowHeight);
        private int MaxTop => Math.Max(0, Items.Count - VisibleRows);
        private bool HasScrollBar => Items.Count > VisibleRows;
        private int BarX => Width - 1 - ScrollBarSize;
        private int BarY => 1;
        private int BarHeight => Math.Max(0, Height - 2);

        // The thumb is as long, relative to its bar, as the part of the list in view.
        private int ThumbHeight => Math.Min(BarHeight, Math.Max(MinThumbSize, BarHeight * VisibleRows / Math.Max(1, Items.Count)));

        private int ThumbY => BarY + (MaxTop > 0 ? (BarHeight - ThumbHeight) * _top / MaxTop : 0);

        /// <summary>
        /// Scrolls so the thumb starts at that y (box coordinates).
        /// </summary>
        private void ScrollToThumb(int thumbY)
        {
            int range = BarHeight - ThumbHeight;
            int top = range > 0 ? ((thumbY - BarY) * MaxTop + range / 2) / range : 0;
            top = Math.Max(0, Math.Min(top, MaxTop));

            if (top != _top)
            {
                _top = top;
                MarkDirty();
            }
        }

        /// <summary>
        /// Scrolls the least that shows that row, none for -1.
        /// </summary>
        private void ScrollIntoView(int index)
        {
            if (index < 0)
            {
                return;
            }

            if (index < _top)
            {
                _top = index;
            }
            else if (index >= _top + VisibleRows)
            {
                _top = index - VisibleRows + 1;
            }
        }

        private Frame GetThumbFrame()
        {
            if (_dragging)
            {
                return _thumbPressed;
            }

            int x = Gui.Pointer.X - AbsoluteX;
            int y = Gui.Pointer.Y - AbsoluteY;
            bool over = x >= BarX && x < BarX + ScrollBarSize && y >= ThumbY && y < ThumbY + ThumbHeight;

            return over ? _thumbHighlighted : _thumb;
        }
    }
}
