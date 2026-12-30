// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Rows a finger picks one of: a tap selects the row it lands on, which stays lit, and a finger
    /// that stays on a row is a hold. While the list is marking, a tap turns the row's mark.
    /// <para>
    /// On a phone the rows are in a frame, drawn like those of a card, and scroll in it under the
    /// finger. On a watch each is a shape of its own, and what a phone has on the right of a row is on
    /// its second line.
    /// </para>
    /// </summary>
    public sealed partial class ListBox : ScrollingComponent
    {
        /// <summary>The width and the height of the picture of a row, or of its tile.</summary>
        private const int IconSize = 56;

        private readonly List<FittedRow> _rows = [];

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
                int index = value >= 0 && value < _rows.Count ? value : NoItem;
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

        protected override int ContentHeight => _rows.Count * _rowHeight;

        /// <param name="rows">How many rows of one line the list shows on a phone: its height, until it is given another.</param>
        public ListBox(int width, int rows) : base(0, 0, width, rows * RowHeight)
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
            _rows.Clear();
            _rowHeight = RowHeight;
            _hasIcons = false;
            _selectedIndex = NoItem;
            _endTold = 0;
            Add(rows);
            KeepWithin(_rows.Count);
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
            if (_marking && index >= 0 && index < _rows.Count && _rows[index].IsMarked != marked)
            {
                _rows[index].IsMarked = marked;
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
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].IsMarked)
                {
                    marked.Add(i);
                }
            }

            return marked;
        }

        /// <summary>Brings a row in sight: in the middle of a watch, no further than it takes on a phone. A row the list does not have is left out.</summary>
        public void ShowRow(int index)
        {
            if (index < 0 || index >= _rows.Count)
            {
                return;
            }

            if (Style.IsWatch)
            {
                RowToShow = index;
                MarkDirty();
                return;
            }

            int top = index * _rowHeight;
            JumpTo(Math.Clamp(Offset, top + _rowHeight - Height, top));
        }

        /// <summary>Says that the end of the list nears, once for the rows it has.</summary>
        internal void TellEnd()
        {
            if (Ended is not null && _rows.Count > 0 && _rows.Count != _endTold)
            {
                _endTold = _rows.Count;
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
            if (!Style.IsWatch)
            {
                MeasuredHeight = Height;
                return;
            }

            MeasuredHeight = MeasureOnWatch(width);
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsWatch)
            {
                PaintOnWatch(painter, top);
                return;
            }

            PaintOnPhone(painter);
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (!Style.IsWatch)
            {
                int row = (y + Offset) / _rowHeight;
                return row >= 0 && row < _rows.Count ? row : NoItem;
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                FittedRow row = _rows[i];
                int itemTop = top + row.Top;
                if (y < itemTop || y >= itemTop + row.Height)
                {
                    continue;
                }

                int half = painter.WidthAt(itemTop, row.Height) / 2;
                return x >= painter.CenterX - half && x < painter.CenterX + half ? i : NoItem;
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            if (item < 0 || item >= _rows.Count)
            {
                return;
            }

            if (_marking)
            {
                _rows[item].IsMarked = !_rows[item].IsMarked;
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
            if (item >= 0 && item < _rows.Count && CanHold(item))
            {
                SelectedIndex = item;
                Held?.Invoke();
            }
        }

        private void Add(IReadOnlyList<ListRow> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                FittedRow row = new(rows[i]);
                _rows.Add(row);
                _hasIcons |= row.Icon is not null;
                if (row.Note is not null)
                {
                    _rowHeight = TallRowHeight;
                }
            }
        }

        private void MarkAll(bool marked)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].IsMarked = marked;
            }

            MarkDirty();
        }
    }
}
