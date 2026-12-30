// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Rows a finger picks one of: a tap selects the row it lands on, which stays lit, and a finger
    /// that stays on a row is a hold. While the list is marking, a tap turns the row's mark.
    /// <para>
    /// On a phone the rows are in a frame, drawn like those of a card, and scroll in it under the
    /// finger. In a column they are rows of the column, each a shape of its own, and what a phone
    /// has on the right of a row is on its second line.
    /// </para>
    /// </summary>
    public sealed class TouchList : ScrollingComponent
    {
        /// <summary>On a phone, the height of a row that is one line, and of the rows when one has a note.</summary>
        private const int RowHeight = 80;
        private const int TallRowHeight = 104;

        private const int ScreenPadding = 20;
        private const int IconSize = 56;
        private const int MarkSize = 36;

        /// <summary>On a phone, the space between a row's box, its picture and its text, and between a title and its note.</summary>
        private const int ScreenGap = 20;
        private const int NoteGap = 4;

        private const int RowGap = 6;
        private const int Radius = 26;
        private const int ColumnPadding = 22;
        private const int IconPadding = 12;
        private const int IconGap = 14;
        private const int VerticalPadding = 10;

        /// <summary>In a column, the height of a row of one line, without a picture and with one.</summary>
        private const int PlainRowHeight = 64;
        private const int IconRowHeight = 76;

        /// <summary>The corners of the square an app's letter is on.</summary>
        private const int TileRadius = 14;

        /// <summary>In a column, the most lines the text of a list with no row takes.</summary>
        private const int MaxPlaceholderLines = 6;

        private readonly List<ListItem> _items = [];
        private readonly List<FittedText> _placeholderLines = [];

        private string _placeholder = string.Empty;
        private int _rowHeight = RowHeight;
        private bool _hasIcons;
        private int _selectedIndex = NoItem;
        private bool _marking;

        /// <summary>How many rows the list had when it last said that its end nears.</summary>
        private int _endTold;

        /// <summary>Called after a tap selected another row. Not called when code sets the selection.</summary>
        public Action? Changed { get; set; }

        /// <summary>Called after every tap on a row, once the row is the one selected.</summary>
        public Action? Tapped { get; set; }

        /// <summary>
        /// Called when a finger stayed on a row, once the row is the one selected. The finger taps
        /// nothing when it lifts.
        /// </summary>
        public Action? Held { get; set; }

        /// <summary>Called after a tap turned a row's mark, while the list is marking.</summary>
        public Action? Marked { get; set; }

        /// <summary>
        /// Called when the last rows near the part that is shown, once for the rows the list has:
        /// the time to add the rows that follow, for a list that is filled as it is read.
        /// </summary>
        public Action? Ended { get; set; }

        /// <summary>The row selected, from 0, or -1 for none. An index the list has no row for selects none.</summary>
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int index = value >= 0 && value < _items.Count ? value : NoItem;
                if (index != _selectedIndex)
                {
                    _selectedIndex = index;
                    MarkDirty();
                }
            }
        }

        /// <summary>Whether a tap marks a row. A list that starts or stops marking has no mark.</summary>
        public bool IsMarking
        {
            get => _marking;
            set
            {
                if (value != _marking)
                {
                    _marking = value;
                    MarkAll(false);
                }
            }
        }

        /// <summary>What the list says while it has no row, on as many lines as it takes.</summary>
        public string Placeholder
        {
            get => _placeholder;
            set
            {
                if (value != _placeholder)
                {
                    _placeholder = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>In a column, the row that is to be brought in sight, <see cref="TouchComponent.NoItem"/> for none.</summary>
        internal int RowToShow { get; set; } = NoItem;

        protected override int ContentHeight => _items.Count * _rowHeight;

        /// <param name="rows">How many rows of one line the list shows on a phone: its height, until it is given another.</param>
        public TouchList(int width, int rows) : base(0, 0, width, rows * RowHeight)
        {
        }

        /// <summary>
        /// Replaces the rows, and clears the selection and the marks. On a phone the rows are taller
        /// when one of them has a note, and all leave room for a picture when one has one. A finger
        /// that is down on a row keeps holding the row at that place: a list filled again on a timer
        /// must not lose the tap it interrupts.
        /// </summary>
        public void SetRows(IReadOnlyList<ListRow> rows)
        {
            _items.Clear();
            _rowHeight = RowHeight;
            _hasIcons = false;
            _selectedIndex = NoItem;
            _endTold = 0;
            Add(rows);
            KeepWithin(_items.Count);
            MarkDirty();
        }

        /// <summary>
        /// Adds rows after the ones the list has. The selection, the marks and the place the list
        /// is scrolled to stay, and the new rows have no mark.
        /// </summary>
        public void AddRows(IReadOnlyList<ListRow> rows)
        {
            Add(rows);
            MarkDirty();
        }

        /// <summary>Marks a row or clears its mark, while the list is marking. A row the list does not have is left out.</summary>
        public void SetMark(int index, bool marked)
        {
            if (_marking && index >= 0 && index < _items.Count && _items[index].IsMarked != marked)
            {
                _items[index].IsMarked = marked;
                MarkDirty();
            }
        }

        /// <summary>Marks every row or clears every mark, while the list is marking.</summary>
        public void SetAllMarks(bool marked)
        {
            if (_marking)
            {
                MarkAll(marked);
            }
        }

        /// <summary>The rows that are marked, from 0, in order.</summary>
        public List<int> GetMarks()
        {
            List<int> marked = [];
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].IsMarked)
                {
                    marked.Add(i);
                }
            }

            return marked;
        }

        /// <summary>Brings a row in sight: in the middle of a column, no further than it takes on a phone. A row the list does not have is left out.</summary>
        public void ShowRow(int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }

            if (Style.IsColumn)
            {
                RowToShow = index;
                MarkDirty();
                return;
            }

            int top = index * _rowHeight;
            JumpTo(Math.Clamp(Offset, top + _rowHeight - Height, top));
        }

        /// <summary>In a column, where the middle of the row to show is from the list's top.</summary>
        internal int MiddleOfRowToShow()
        {
            ListItem item = _items[RowToShow];
            return item.Top + (item.Height / 2);
        }

        /// <summary>Says that the end of the list nears, once for the rows it has.</summary>
        internal void TellEnd()
        {
            if (Ended is not null && _items.Count > 0 && _items.Count != _endTold)
            {
                _endTold = _items.Count;
                Ended();
            }
        }

        public override void Update()
        {
            base.Update();
            if (Offset + Height >= MaxOffset)
            {
                TellEnd();
            }
        }

        public override void Measure(int width)
        {
            if (!Style.IsColumn)
            {
                MeasuredHeight = Height;
                return;
            }

            _placeholderLines.Clear();
            if (_items.Count == 0)
            {
                foreach (string line in TextLines.Wrap(_placeholder, Style.Small, width - (ColumnPadding * 2), MaxPlaceholderLines))
                {
                    _placeholderLines.Add(new FittedText(line, Style.Small));
                }

                MeasuredHeight = _placeholderLines.Count * Style.Small.Height;
                return;
            }

            int y = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                ListItem item = _items[i];
                item.Top = y;
                item.Height = item.Note is not null ? Style.Body.Height + Style.Small.Height + (VerticalPadding * 2)
                    : item.Icon is null && item.Tile is null ? PlainRowHeight
                    : IconRowHeight;
                y += item.Height + RowGap;
            }

            MeasuredHeight = y - RowGap;
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsColumn)
            {
                PaintInColumn(painter, top);
                return;
            }

            painter.DrawFrame(TouchSkin.GetFrame("list"), 0, 0, Width, Height);
            if (_items.Count == 0)
            {
                PaintPlaceholder(painter);
                return;
            }

            int first = Offset / _rowHeight;
            int y = (first * _rowHeight) - Offset;
            for (int i = first; i < _items.Count && y < Height; i++)
            {
                PaintRowOnScreen(painter, i, y);
                y += _rowHeight;
            }

            PaintThumb(painter);
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (!Style.IsColumn)
            {
                int row = (y + Offset) / _rowHeight;
                return row >= 0 && row < _items.Count ? row : NoItem;
            }

            for (int i = 0; i < _items.Count; i++)
            {
                ListItem item = _items[i];
                int itemTop = top + item.Top;
                if (y < itemTop || y >= itemTop + item.Height)
                {
                    continue;
                }

                int half = painter.WidthAt(itemTop, item.Height) / 2;
                return x >= painter.CenterX - half && x < painter.CenterX + half ? i : NoItem;
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            if (item < 0 || item >= _items.Count)
            {
                return;
            }

            if (_marking)
            {
                _items[item].IsMarked = !_items[item].IsMarked;
                MarkDirty();
                Marked?.Invoke();
                return;
            }

            bool changed = item != _selectedIndex;
            SelectedIndex = item;
            if (changed)
            {
                Changed?.Invoke();
            }

            Tapped?.Invoke();
        }

        public override bool CanHold(int item)
        {
            return Held is not null && !_marking;
        }

        public override void Hold(int item)
        {
            if (item >= 0 && item < _items.Count && CanHold(item))
            {
                SelectedIndex = item;
                Held?.Invoke();
            }
        }

        private void Add(IReadOnlyList<ListRow> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                ListItem item = new(rows[i]);
                _items.Add(item);
                _hasIcons |= item.Icon is not null;
                if (item.Note is not null)
                {
                    _rowHeight = TallRowHeight;
                }
            }
        }

        private void MarkAll(bool marked)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].IsMarked = marked;
            }

            MarkDirty();
        }

        private void PaintRowOnScreen(Painter painter, int index, int top)
        {
            ListItem item = _items[index];
            Font font = Style.Body;
            bool marked = _marking && item.IsMarked;
            if (index == _selectedIndex || index == PressedItem || marked)
            {
                painter.DrawFrame(TouchSkin.GetFrame("list.selection"), 0, top, Width, _rowHeight);
            }

            int left = ScreenPadding;
            if (_marking)
            {
                painter.DrawPicture(TouchSkin.GetFrame(marked ? "check.mark.on" : "check.mark.off"), left, top, MarkSize, _rowHeight);
                left += MarkSize + ScreenGap;
            }

            if (_hasIcons)
            {
                if (item.Icon is not null)
                {
                    painter.DrawPicture(item.Icon, left, top, IconSize, _rowHeight);
                }

                left += IconSize + ScreenGap;
            }

            int right = Width - ScreenPadding;
            int middle = top + ((_rowHeight - font.Height) / 2);
            if (item.Detail is not null)
            {
                right -= item.Detail.FullWidth;
                painter.DrawText(item.Detail.Text, font, TouchSkin.DimTextColor, right, middle);
            }

            int room = right - left;
            if (item.Note is not null)
            {
                int titleTop = top + ((_rowHeight - (font.Height * 2) - NoteGap) / 2);
                painter.DrawText(item.Title.For(room), font, TouchSkin.TextColor, left, titleTop);
                painter.DrawText(item.Note.For(room), Style.Small, TouchSkin.DimTextColor, left, titleTop + font.Height + NoteGap);
            }
            else
            {
                painter.DrawText(item.Title.For(room), font, TouchSkin.TextColor, left, middle);
            }

            if (index < _items.Count - 1)
            {
                // The skin places the line at the bottom of the rectangle and stretches it across.
                painter.DrawFrame(TouchSkin.GetFrame("list.separator"), ScreenPadding, top, Width - (ScreenPadding * 2), _rowHeight);
            }
        }

        private void PaintPlaceholder(Painter painter)
        {
            Font font = Style.Body;
            List<string> lines = TextLines.Wrap(_placeholder, font, Width - (ScreenPadding * 2), Math.Max(1, Height / font.Height));
            int top = (Height - (lines.Count * font.Height)) / 2;
            for (int i = 0; i < lines.Count; i++)
            {
                painter.DrawText(lines[i], font, TouchSkin.DimTextColor, (Width - font.MeasureString(lines[i])) / 2, top + (i * font.Height));
            }
        }

        private void PaintInColumn(Painter painter, int top)
        {
            for (int i = 0; i < _placeholderLines.Count; i++)
            {
                int y = top + (i * Style.Small.Height);
                FittedText line = _placeholderLines[i];
                int room = painter.WidthAt(y, Style.Small.Height) - (ColumnPadding * 2);
                painter.DrawText(line.For(room), Style.Small, TouchSkin.DimTextColor, painter.CenterX - (line.WidthFor(room) / 2), y);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                int y = top + _items[i].Top;
                if (y >= painter.Height)
                {
                    break;
                }

                if (y + _items[i].Height > 0)
                {
                    PaintRowInColumn(painter, i, y);
                }
            }
        }

        private void PaintRowInColumn(Painter painter, int index, int y)
        {
            ListItem item = _items[index];
            TouchPalette palette = TouchSkin.Palette;
            int width = painter.WidthAt(y, item.Height);
            int x = painter.CenterX - (width / 2);
            bool selected = index == _selectedIndex && !_marking;
            Color fill = PressedItem == index ? palette.SurfacePressed : selected ? TouchSkin.Accent.Color : palette.Surface;
            painter.FillRounded(x, y, width, item.Height, Radius, fill);

            int left = x + ColumnPadding;
            int right = x + width - ColumnPadding;
            if (item.Icon is not null)
            {
                painter.DrawPicture(item.Icon, x + IconPadding, y, item.Icon.PictureWidth, item.Height);
                left = x + IconPadding + item.Icon.PictureWidth + IconGap;
            }
            else if (item.Tile is Color tile)
            {
                PaintTile(painter, item.Title.Text, tile, x + IconPadding, y + ((item.Height - IconSize) / 2));
                left = x + IconPadding + IconSize + IconGap;
            }

            if (_marking)
            {
                Aura.UI.Skin.Frame mark = TouchSkin.GetFrame(item.IsMarked ? "check.mark.on" : "check.mark.off");
                painter.DrawPicture(mark, right - mark.PictureWidth, y, mark.PictureWidth, item.Height);
                right -= mark.PictureWidth + IconGap;
            }

            int room = right - left;
            if (item.Note is null)
            {
                painter.DrawText(item.Title.For(room), Style.Body, TouchSkin.TextColor, left, y + ((item.Height - Style.Body.Height) / 2));
                return;
            }

            painter.DrawText(item.Title.For(room), Style.Body, TouchSkin.TextColor, left, y + VerticalPadding);
            painter.DrawText(item.Note.For(room), Style.Small, selected ? TouchSkin.TextColor : TouchSkin.DimTextColor, left, y + VerticalPadding + Style.Body.Height);
        }

        private static void PaintTile(Painter painter, string name, Color color, int x, int y)
        {
            painter.FillRounded(x, y, IconSize, IconSize, TileRadius, color);
            string letter = name.Length == 0 ? string.Empty : name.Substring(0, 1);
            painter.DrawText(letter, Style.Body, TouchSkin.TextColor, x + ((IconSize - Style.Body.MeasureString(letter)) / 2), y + ((IconSize - Style.Body.Height) / 2));
        }
    }
}
