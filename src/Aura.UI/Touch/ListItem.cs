// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>A row of a list as the list paints it.</summary>
    internal sealed class ListItem
    {
        /// <summary>What stands between a row's note and its detail on the second line of a column's row.</summary>
        private const string DetailSeparator = " \u00B7 ";

        /// <summary>The picture on the left of the row, null for none.</summary>
        public Frame? Icon { get; }

        /// <summary>The color of a square with the title's first letter on it, null for none.</summary>
        public Color? Tile { get; }

        public FittedText Title { get; }

        /// <summary>The line under the title, null for none.</summary>
        public FittedText? Note { get; }

        /// <summary>What is on the right of the row, null for nothing: a column has it in the note.</summary>
        public FittedText? Detail { get; }

        public bool IsMarked { get; set; }

        /// <summary>In a column, where the row's top is in its list, and its height.</summary>
        public int Top { get; set; }

        public int Height { get; set; }

        public ListItem(ListRow row)
        {
            TouchStyle style = TouchSkin.Style;
            string note = row.Note;
            string detail = row.Detail;
            if (style.IsColumn)
            {
                note = note.Length > 0 && detail.Length > 0 ? note + DetailSeparator + detail : note + detail;
                detail = string.Empty;
            }

            Icon = SkinPictures.OfRow(row.Icon);
            Tile = row.Tile;
            Title = new FittedText(row.Title, style.Body);
            Note = note.Length == 0 ? null : new FittedText(note, style.Small);
            Detail = detail.Length == 0 ? null : new FittedText(detail, style.Body);
        }
    }
}
