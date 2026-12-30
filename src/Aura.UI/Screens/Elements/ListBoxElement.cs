// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A ListBox of a layout: its rows, the one selected, the ones marked, and what it says while it has none.</summary>
    internal sealed class ListBoxElement : ComponentElement
    {
        /// <summary>What an app gives as the index of a row to mean every row.</summary>
        private const int EveryRow = -1;

        /// <summary>What separates the title of a row from its detail, in a row an app gives as one text.</summary>
        private const char DetailSeparator = '\t';

        private readonly ListBox _list;

        public override string Text
        {
            get => _list.Placeholder;
            set => _list.Placeholder = value;
        }

        public override int SelectedIndex
        {
            get => _list.SelectedIndex;
            set => _list.SelectedIndex = value;
        }

        public override bool IsMarking
        {
            get => _list.IsMarking;
            set => _list.IsMarking = value;
        }

        public ListBoxElement(string id, ScreenLayout layout, ListBox list) : base(id, "ListBox", layout, list)
        {
            _list = list;
        }

        public override void SetItems(IReadOnlyList<string> items)
        {
            ListRow[] rows = new ListRow[items.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                string item = items[i];
                int tab = item.IndexOf(DetailSeparator);
                rows[i] = tab < 0
                    ? new ListRow(RowIcon.None, item, string.Empty, string.Empty)
                    : new ListRow(RowIcon.None, item.Substring(0, tab), string.Empty, item.Substring(tab + 1));
            }

            _list.SetRows(rows);
        }

        public override void SetRows(IReadOnlyList<ListRow> rows)
        {
            _list.SetRows(rows);
        }

        public override void AddRows(IReadOnlyList<ListRow> rows)
        {
            _list.AddRows(rows);
        }

        public override void ShowRow(int index)
        {
            _list.ShowRow(index);
        }

        public override void SetMark(int index, bool marked)
        {
            if (index == EveryRow)
            {
                _list.SetAllMarks(marked);
            }
            else
            {
                _list.SetMark(index, marked);
            }
        }

        public override IReadOnlyList<int> GetMarks()
        {
            return _list.GetMarks();
        }
    }
}
