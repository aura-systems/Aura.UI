// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Buttons side by side, each with an equal share of the row. One that is hidden leaves its
    /// place to the others. In a column they are one under the other when a word is too long for
    /// its share.
    /// </summary>
    public sealed class ButtonRow : TouchComponent
    {
        /// <summary>In a column, the widest the row gets, and the space between two buttons.</summary>
        private const int MaxColumnWidth = 332;
        private const int ColumnGap = 10;

        private readonly List<TouchButton> _buttons;

        /// <summary>The buttons that are shown, which <see cref="Measure"/> lists, and whether they are one under the other.</summary>
        private readonly List<TouchButton> _shown = [];
        private readonly int _gap;
        private bool _stacked;

        /// <summary>The width a share has at least: what the longest word takes.</summary>
        private int _minShare;

        internal override int GapAbove => 16;

        public override int PreferredHeight => MeasuredHeight;

        /// <param name="buttons">The buttons, left to right, which the row holds from now on.</param>
        /// <param name="gap">The space between two of them on a phone.</param>
        public ButtonRow(int width, List<TouchButton> buttons, int gap) : base(0, 0, width, TouchButton.ButtonHeight)
        {
            _buttons = buttons;
            _gap = Style.IsColumn ? ColumnGap : gap;
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].HoldIn(ButtonChanged);
            }

            Measure(width);
        }

        public override void Measure(int width)
        {
            _shown.Clear();
            _minShare = 0;
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Visible)
                {
                    _shown.Add(_buttons[i]);
                    _minShare = Math.Max(_minShare, _buttons[i].SharedWidth);
                }
            }

            int count = _shown.Count;
            _stacked = Style.IsColumn && (count < 2 || _minShare > ShareOf(Math.Min(width, MaxColumnWidth)));
            int rows = _stacked ? count : 1;
            MeasuredHeight = count == 0 ? 0 : (rows * TouchButton.ButtonHeight) + ((rows - 1) * _gap);
        }

        public override void Paint(Painter painter, int top)
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                TouchButton button = _shown[i];
                button.PressedItem = PressedItem == i ? 0 : NoItem;
                if (_stacked)
                {
                    button.Paint(painter, TopOf(i, top));
                }
                else
                {
                    Place(painter, top, i, out int left, out int width);
                    button.PaintShared(painter, left, top, width);
                }
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                TouchButton button = _shown[i];
                if (_stacked)
                {
                    if (button.ItemAt(painter, TopOf(i, top), x, y) != NoItem)
                    {
                        return i;
                    }

                    continue;
                }

                Place(painter, top, i, out int left, out int width);
                if (button.TakesTap && x >= left && x < left + width && y >= top && y < top + TouchButton.ButtonHeight)
                {
                    return i;
                }
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            if (item >= 0 && item < _shown.Count)
            {
                _shown[item].Tap(0);
            }
        }

        /// <summary>A button says something else, or was shown or hidden: the others share the row again.</summary>
        private void ButtonChanged()
        {
            Measure(Width);
            MarkDirty();
        }

        /// <summary>Where a button is across the canvas, and how wide it is.</summary>
        private void Place(Painter painter, int top, int index, out int left, out int width)
        {
            int count = _shown.Count;
            int room = painter.WidthAt(top, TouchButton.ButtonHeight);
            if (Style.IsColumn)
            {
                width = Math.Max(_minShare, ShareOf(Math.Min(room, MaxColumnWidth)));
                left = painter.CenterX - (((width * count) + (_gap * (count - 1))) / 2) + (index * (width + _gap));
                return;
            }

            // The last button also takes the pixels the division leaves.
            int share = ShareOf(room);
            left = painter.CenterX - (room / 2) + (index * (share + _gap));
            width = index == count - 1 ? room - ((share + _gap) * (count - 1)) : share;
        }

        private int ShareOf(int width)
        {
            int count = Math.Max(1, _shown.Count);
            return (width - (_gap * (count - 1))) / count;
        }

        private int TopOf(int row, int top)
        {
            return top + (row * (TouchButton.ButtonHeight + _gap));
        }
    }
}
