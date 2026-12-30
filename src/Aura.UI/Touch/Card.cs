// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Rows that go together, one under the other. On a phone they are on one panel, each with its
    /// value on its right and a line between two. In a column each is a shape of its own, its title,
    /// smaller, over its value.
    /// </summary>
    public sealed class Card : TouchComponent
    {
        private const int ScreenRowHeight = 80;
        private const int ScreenPadding = 20;

        private const int RowGap = 6;
        private const int Radius = 26;
        private const int ColumnPadding = 22;
        private const int VerticalPadding = 12;

        /// <summary>In a column, the space between a row's text and what is on its right.</summary>
        private const int AccessoryGap = 12;

        /// <summary>In a column, the most lines a value, or the title of a switch, takes.</summary>
        private const int MaxLines = 2;

        /// <summary>In a column a row with a switch is at least this high: a finger's width.</summary>
        private const int MinSwitchRowHeight = 76;

        private readonly List<CardRow> _rows = [];

        /// <summary>The row last tapped, or whose switch was last turned, from 0. -1 for none.</summary>
        public int SelectedIndex { get; private set; } = NoItem;

        public override int PreferredHeight => _rows.Count * ScreenRowHeight;

        private static int Padding => Style.IsColumn ? ColumnPadding : ScreenPadding;

        public Card(int width, IReadOnlyList<CardRow> rows) : base(0, 0, width, rows.Count * ScreenRowHeight)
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
                if (!Style.IsColumn)
                {
                    row.Height = ScreenRowHeight;
                    y += ScreenRowHeight;
                    continue;
                }

                MeasureInColumn(row, width - (ColumnPadding * 2));
                y += row.Height + RowGap;
            }

            MeasuredHeight = Style.IsColumn && _rows.Count > 0 ? y - RowGap : y;
        }

        public override void Paint(Painter painter, int top)
        {
            bool column = Style.IsColumn;
            if (!column)
            {
                painter.DrawFrame(TouchSkin.GetFrame("list"), 0, top, Width, Height);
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
                if (column)
                {
                    PaintInColumn(painter, row, i, x, y, width);
                }
                else
                {
                    PaintOnScreen(painter, row, i, x, y, width);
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
            else if (row.Switch is Switch control)
            {
                control.IsChecked = !control.IsChecked;
                control.Changed?.Invoke();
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
        /// right of a wide row, and is what is tapped. In a column the whole row is, but for one
        /// that has a Click too: there it is the switch and what is around it.
        /// </summary>
        /// <param name="fromRight">How far the place is from the row's right edge.</param>
        /// <param name="down">How far it is from the row's top.</param>
        private static bool IsOnSwitch(CardRow row, int fromRight, int down)
        {
            Frame frame = TouchSkin.GetFrame("check.on.normal");
            if (Style.IsColumn)
            {
                return !row.HasBoth || fromRight <= ColumnPadding + frame.PictureWidth + AccessoryGap;
            }

            int top = (row.Height - frame.PictureHeight) / 2;
            return fromRight > ScreenPadding && fromRight <= ScreenPadding + frame.PictureWidth && down >= top && down < top + frame.PictureHeight;
        }

        /// <summary>Paints what is on the right of a row: its switch, or the arrow of one that can be tapped.</summary>
        /// <returns>The width it takes, 0 for a row that has nothing there.</returns>
        private static int PaintAccessory(Painter painter, CardRow row, bool pressed, int right, int y)
        {
            Frame frame;
            if (row.Switch is not null)
            {
                frame = TouchSkin.GetFrame($"check.{(row.Switch.IsChecked ? "on" : "off")}.{(pressed ? "depressed" : "normal")}");
            }
            else if (row.Click is not null)
            {
                frame = TouchSkin.GetFrame("list.arrow");
            }
            else
            {
                return 0;
            }

            painter.DrawPicture(frame, right - Padding - frame.PictureWidth, y, frame.PictureWidth, row.Height);
            return frame.PictureWidth;
        }

        private void PaintOnScreen(Painter painter, CardRow row, int index, int x, int y, int width)
        {
            if (PressedItem == RowItem(index))
            {
                painter.DrawFrame(TouchSkin.GetFrame("list.selection"), x, y, width, row.Height);
            }

            int textY = y + ((row.Height - Style.Body.Height) / 2);
            painter.DrawText(row.Title, Style.Body, TouchSkin.TextColor, x + ScreenPadding, textY);

            int right = x + width - ScreenPadding;
            int accessory = PaintAccessory(painter, row, PressedItem == SwitchItem(index), x + width, y);
            right -= accessory == 0 ? 0 : accessory + ScreenPadding;

            // A value too long for what its title leaves is cut there.
            int room = right - x - ScreenPadding - row.FittedTitle.FullWidth;
            painter.DrawText(row.FittedValue.For(room), Style.Body, TouchSkin.DimTextColor, right - row.FittedValue.WidthFor(room), textY);

            if (index < _rows.Count - 1)
            {
                // The skin places the line at the bottom of the rectangle and stretches it across.
                painter.DrawFrame(TouchSkin.GetFrame("list.separator"), x + ScreenPadding, y, width - (ScreenPadding * 2), row.Height);
            }
        }

        private void PaintInColumn(Painter painter, CardRow row, int index, int x, int y, int width)
        {
            TouchPalette palette = TouchSkin.Palette;
            bool pressed = PressedItem == RowItem(index) || PressedItem == SwitchItem(index);
            painter.FillRounded(x, y, width, row.Height, Radius, pressed ? palette.SurfacePressed : palette.Surface);

            int accessory = PaintAccessory(painter, row, false, x + width, y);
            int room = width - (ColumnPadding * 2) - (accessory == 0 ? 0 : accessory + AccessoryGap);
            int left = x + ColumnPadding;
            if (row.Switch is not null && !row.HasBoth)
            {
                PaintLines(painter, row, left, y + ((row.Height - (row.Lines.Count * Style.Body.Height)) / 2), room);
                return;
            }

            painter.DrawText(row.FittedTitle.For(room), Style.Small, palette.DimText, left, y + VerticalPadding);
            PaintLines(painter, row, left, y + VerticalPadding + Style.Small.Height, room);
        }

        private static void PaintLines(Painter painter, CardRow row, int x, int top, int room)
        {
            for (int i = 0; i < row.Lines.Count; i++)
            {
                painter.DrawText(row.Lines[i].For(room), Style.Body, TouchSkin.TextColor, x, top + (i * Style.Body.Height));
            }
        }

        /// <summary>Puts the text of a row on its lines, and gives the row the height they take.</summary>
        private static void MeasureInColumn(CardRow row, int room)
        {
            Frame? accessory = row.Switch is not null ? TouchSkin.GetFrame("check.on.normal") : row.Click is not null ? TouchSkin.GetFrame("list.arrow") : null;
            room -= accessory is null ? 0 : accessory.PictureWidth + AccessoryGap;

            bool titled = row.Switch is null || row.HasBoth;
            List<string> lines = TextLines.Wrap(titled ? row.Value : row.Title, Style.Body, room, MaxLines);
            if (lines.Count == 0)
            {
                // A value not given yet keeps its place.
                lines.Add(string.Empty);
            }

            row.Lines.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                row.Lines.Add(new FittedText(lines[i], Style.Body));
            }

            int height = (titled ? Style.Small.Height : 0) + (row.Lines.Count * Style.Body.Height) + (VerticalPadding * 2);
            row.Height = row.Switch is null ? height : Math.Max(MinSwitchRowHeight, height);
        }
    }
}
