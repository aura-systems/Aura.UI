// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>The list on a phone: a frame its rows scroll in.</summary>
    public sealed partial class ListBox
    {
        /// <summary>The height of a row that is one line, and of the rows when one has a note.</summary>
        private const int RowHeight = 80;
        private const int TallRowHeight = 104;

        private const int PhonePadding = 20;
        private const int MarkSize = 36;

        /// <summary>The space between a row's box, its picture and its text, and between a title and its note.</summary>
        private const int PhoneGap = 20;
        private const int NoteGap = 4;

        private void PaintOnPhone(Painter painter)
        {
            painter.DrawFrame(Theme.GetFrame("list"), 0, 0, Width, Height);
            if (_rows.Count == 0)
            {
                PaintPlaceholder(painter);
                return;
            }

            int first = Offset / _rowHeight;
            int y = (first * _rowHeight) - Offset;
            for (int i = first; i < _rows.Count && y < Height; i++)
            {
                PaintRowOnPhone(painter, i, y);
                y += _rowHeight;
            }

            PaintThumb(painter);
        }

        private void PaintRowOnPhone(Painter painter, int index, int top)
        {
            FittedRow row = _rows[index];
            Font font = Style.Body;
            bool marked = _marking && row.IsMarked;
            if (index == _selectedIndex || index == PressedItem || marked)
            {
                painter.DrawFrame(Theme.GetFrame("list.selection"), 0, top, Width, _rowHeight);
            }

            int left = PhonePadding;
            if (_marking)
            {
                painter.DrawPicture(Theme.GetFrame(marked ? "check.mark.on" : "check.mark.off"), left, top, MarkSize, _rowHeight);
                left += MarkSize + PhoneGap;
            }

            if (_hasIcons)
            {
                if (row.Icon is not null)
                {
                    painter.DrawPicture(row.Icon, left, top, IconSize, _rowHeight);
                }

                left += IconSize + PhoneGap;
            }

            int right = Width - PhonePadding;
            int middle = top + ((_rowHeight - font.Height) / 2);
            if (row.Detail is not null)
            {
                right -= row.Detail.FullWidth;
                painter.DrawText(row.Detail.Text, font, Theme.Colors.DimText, right, middle);
            }

            int room = right - left;
            if (row.Note is not null)
            {
                int titleTop = top + ((_rowHeight - (font.Height * 2) - NoteGap) / 2);
                painter.DrawText(row.Title.For(room), font, Theme.Colors.Text, left, titleTop);
                painter.DrawText(row.Note.For(room), Style.Small, Theme.Colors.DimText, left, titleTop + font.Height + NoteGap);
            }
            else
            {
                painter.DrawText(row.Title.For(room), font, Theme.Colors.Text, left, middle);
            }

            if (index < _rows.Count - 1)
            {
                // The skin places the line at the bottom of the rectangle and stretches it across.
                painter.DrawFrame(Theme.GetFrame("list.separator"), PhonePadding, top, Width - (PhonePadding * 2), _rowHeight);
            }
        }

        private void PaintPlaceholder(Painter painter)
        {
            Font font = Style.Body;
            List<string> lines = TextLines.Wrap(_placeholder, font, Width - (PhonePadding * 2), Math.Max(1, Height / font.Height));
            int top = (Height - (lines.Count * font.Height)) / 2;
            for (int i = 0; i < lines.Count; i++)
            {
                painter.DrawText(lines[i], font, Theme.Colors.DimText, (Width - font.MeasureString(lines[i])) / 2, top + (i * font.Height));
            }
        }
    }
}
