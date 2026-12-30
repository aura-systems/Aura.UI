// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>The list on a watch: rows of the column, each a shape of its own.</summary>
    public sealed partial class ListBox
    {
        private const int RowGap = 6;
        private const int Radius = 26;
        private const int WatchPadding = 22;
        private const int IconPadding = 12;
        private const int IconGap = 14;
        private const int VerticalPadding = 10;

        /// <summary>The height of a row of one line, without a picture and with one.</summary>
        private const int PlainRowHeight = 64;
        private const int IconRowHeight = 76;

        /// <summary>The corners of the square an app's letter is on.</summary>
        private const int TileRadius = 14;

        /// <summary>The most lines the text of a list with no row takes.</summary>
        private const int MaxPlaceholderLines = 6;

        private readonly List<FittedText> _placeholderLines = [];

        /// <summary>The row that is to be brought in sight, <see cref="TouchComponent.NoItem"/> for none.</summary>
        internal int RowToShow { get; set; } = NoItem;

        /// <summary>Where the middle of the row to show is from the list's top.</summary>
        internal int MiddleOfRowToShow()
        {
            FittedRow row = _rows[RowToShow];
            return row.Top + (row.Height / 2);
        }

        /// <summary>Places the rows one under the other, or the text of a list that has none.</summary>
        /// <returns>The height they take.</returns>
        private int MeasureOnWatch(int width)
        {
            _placeholderLines.Clear();
            if (_rows.Count == 0)
            {
                foreach (string line in TextLines.Wrap(_placeholder, Style.Small, width - (WatchPadding * 2), MaxPlaceholderLines))
                {
                    _placeholderLines.Add(new FittedText(line, Style.Small));
                }

                return _placeholderLines.Count * Style.Small.Height;
            }

            int y = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                FittedRow row = _rows[i];
                row.Top = y;
                row.Height = row.Note is not null ? Style.Body.Height + Style.Small.Height + (VerticalPadding * 2)
                    : row.Icon is null && row.Tile is null ? PlainRowHeight
                    : IconRowHeight;
                y += row.Height + RowGap;
            }

            return y - RowGap;
        }

        private void PaintOnWatch(Painter painter, int top)
        {
            for (int i = 0; i < _placeholderLines.Count; i++)
            {
                int y = top + (i * Style.Small.Height);
                FittedText line = _placeholderLines[i];
                int room = painter.WidthAt(y, Style.Small.Height) - (WatchPadding * 2);
                painter.DrawText(line.For(room), Style.Small, Theme.Colors.DimText, painter.CenterX - (line.WidthFor(room) / 2), y);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                int y = top + _rows[i].Top;
                if (y >= painter.Height)
                {
                    break;
                }

                if (y + _rows[i].Height > 0)
                {
                    PaintRowOnWatch(painter, i, y);
                }
            }
        }

        private void PaintRowOnWatch(Painter painter, int index, int y)
        {
            FittedRow row = _rows[index];
            ThemeColors colors = Theme.Colors;
            int width = painter.WidthAt(y, row.Height);
            int x = painter.CenterX - (width / 2);
            bool selected = index == _selectedIndex && !_marking;
            Color fill = PressedItem == index ? colors.SurfacePressed : selected ? Theme.Accent.Color : colors.Surface;
            painter.FillRounded(x, y, width, row.Height, Radius, fill);

            int left = x + WatchPadding;
            int right = x + width - WatchPadding;
            if (row.Icon is not null)
            {
                painter.DrawPicture(row.Icon, x + IconPadding, y, row.Icon.PictureWidth, row.Height);
                left = x + IconPadding + row.Icon.PictureWidth + IconGap;
            }
            else if (row.Tile is Color tile)
            {
                PaintTile(painter, row.Title.Text, tile, x + IconPadding, y + ((row.Height - IconSize) / 2));
                left = x + IconPadding + IconSize + IconGap;
            }

            if (_marking)
            {
                Frame mark = Theme.GetFrame(row.IsMarked ? "check.mark.on" : "check.mark.off");
                painter.DrawPicture(mark, right - mark.PictureWidth, y, mark.PictureWidth, row.Height);
                right -= mark.PictureWidth + IconGap;
            }

            int room = right - left;
            if (row.Note is null)
            {
                painter.DrawText(row.Title.For(room), Style.Body, Theme.Colors.Text, left, y + ((row.Height - Style.Body.Height) / 2));
                return;
            }

            painter.DrawText(row.Title.For(room), Style.Body, Theme.Colors.Text, left, y + VerticalPadding);
            painter.DrawText(row.Note.For(room), Style.Small, selected ? Theme.Colors.Text : Theme.Colors.DimText, left, y + VerticalPadding + Style.Body.Height);
        }

        private static void PaintTile(Painter painter, string name, Color color, int x, int y)
        {
            painter.FillRounded(x, y, IconSize, IconSize, TileRadius, color);
            string letter = name.Length == 0 ? string.Empty : name.Substring(0, 1);
            painter.DrawText(letter, Style.Body, Theme.Colors.Text, x + ((IconSize - Style.Body.MeasureString(letter)) / 2), y + ((IconSize - Style.Body.Height) / 2));
        }
    }
}
