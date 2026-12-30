// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Rows that go together, one under the other. On a phone they are on one panel, each with its
    /// value on its right and a line between two. On a watch each is a shape of its own, its title,
    /// smaller, over its value.
    /// </summary>
    public sealed partial class Card : TouchComponent
    {
        private readonly List<CardRow> _rows = [];

        /// <summary>The row last tapped, or whose switch was last turned, from 0. -1 for none.</summary>
        public int SelectedIndex { get; private set; } = NoItem;

        public override int PreferredHeight => _rows.Count * PhoneRowHeight;

        private static int Padding => Style.IsWatch ? WatchPadding : PhonePadding;

        public Card(int width, IReadOnlyList<CardRow> rows) : base(0, 0, width, rows.Count * PhoneRowHeight)
        {
            Take(rows);
        }

        /// <summary>Gives the card other rows.</summary>
        public void SetRows(IReadOnlyList<CardRow> rows)
        {
            Take(rows);
            MarkDirty();
        }

        public override void Measure(int width)
        {
            int y = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                CardRow row = _rows[i];
                row.Top = y;
                if (!Style.IsWatch)
                {
                    row.Height = PhoneRowHeight;
                    y += PhoneRowHeight;
                    continue;
                }

                MeasureOnWatch(row, width - (WatchPadding * 2));
                y += row.Height + RowGap;
            }

            MeasuredHeight = Style.IsWatch && _rows.Count > 0 ? y - RowGap : y;
        }

        public override void Paint(Painter painter, int top)
        {
            bool watch = Style.IsWatch;
            if (!watch)
            {
                painter.DrawFrame(Theme.GetFrame("list"), 0, top, Width, Height);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                CardRow row = _rows[i];
                int y = top + row.Top;
                if (y + row.Height <= 0 || y >= painter.Height)
                {
                    continue;
                }

                int width = painter.WidthAt(y, row.Height);
                int x = painter.CenterX - (width / 2);
                if (watch)
                {
                    PaintOnWatch(painter, row, i, x, y, width);
                }
                else
                {
                    PaintOnPhone(painter, row, i, x, y, width);
                }
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                CardRow row = _rows[i];
                int rowTop = top + row.Top;
                if (y < rowTop || y >= rowTop + row.Height)
                {
                    continue;
                }

                int half = painter.WidthAt(rowTop, row.Height) / 2;
                int right = painter.CenterX + half;
                if (x < painter.CenterX - half || x >= right)
                {
                    return NoItem;
                }

                if (row.Switch is not null && IsOnSwitch(row, right - x, y - rowTop))
                {
                    return SwitchItem(i);
                }

                return row.Click is null ? NoItem : RowItem(i);
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            int index = item / 2;
            if (item < 0 || index >= _rows.Count)
            {
                return;
            }

            SelectedIndex = index;
            CardRow row = _rows[index];
            if (item == RowItem(index))
            {
                row.Click?.Invoke();
            }
            else if (row.Switch is Switch toggle)
            {
                toggle.IsChecked = !toggle.IsChecked;
                toggle.Changed?.Invoke();
            }
        }

        /// <summary>The item of a row, and the one of its switch.</summary>
        private static int RowItem(int row)
        {
            return row * 2;
        }

        private static int SwitchItem(int row)
        {
            return (row * 2) + 1;
        }

        private void Take(IReadOnlyList<CardRow> rows)
        {
            _rows.Clear();
            for (int i = 0; i < rows.Count; i++)
            {
                CardRow row = rows[i];
                row.Repaint = MarkDirty;
                row.Switch?.Repaint = MarkDirty;
                _rows.Add(row);
            }

            SelectedIndex = NoItem;
            Measure(Width);
        }

        /// <summary>
        /// Whether a place of a row is its switch's. On a phone the switch is a small thing on the
        /// right of a wide row, and is what is tapped. On a watch the whole row is, but for one
        /// that has a Click too: there it is the switch and what is around it.
        /// </summary>
        /// <param name="fromRight">How far the place is from the row's right edge.</param>
        /// <param name="down">How far it is from the row's top.</param>
        private static bool IsOnSwitch(CardRow row, int fromRight, int down)
        {
            Frame frame = Theme.GetFrame("check.on.normal");
            if (Style.IsWatch)
            {
                return !row.HasBoth || fromRight <= WatchPadding + frame.PictureWidth + AccessoryGap;
            }

            int top = (row.Height - frame.PictureHeight) / 2;
            return fromRight > PhonePadding && fromRight <= PhonePadding + frame.PictureWidth && down >= top && down < top + frame.PictureHeight;
        }

        /// <summary>Paints what is on the right of a row: its switch, or the arrow of one that can be tapped.</summary>
        /// <returns>The width it takes, 0 for a row that has nothing there.</returns>
        private static int PaintAccessory(Painter painter, CardRow row, bool pressed, int right, int y)
        {
            Frame frame;
            if (row.Switch is not null)
            {
                frame = Theme.GetFrame($"check.{(row.Switch.IsChecked ? "on" : "off")}.{(pressed ? "depressed" : "normal")}");
            }
            else if (row.Click is not null)
            {
                frame = Theme.GetFrame("list.arrow");
            }
            else
            {
                return 0;
            }

            painter.DrawPicture(frame, right - Padding - frame.PictureWidth, y, frame.PictureWidth, row.Height);
            return frame.PictureWidth;
        }
    }
}
