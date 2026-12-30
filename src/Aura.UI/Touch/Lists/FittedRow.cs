// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>A <see cref="ListRow"/> as the list paints it: its texts cut to the room they have, its picture found.</summary>
    internal sealed class FittedRow
    {
        /// <summary>What stands between a row's note and its detail on the second line of a watch's row.</summary>
        private const string DetailSeparator = " \u00B7 ";

        /// <summary>The picture on the left of the row, null for none.</summary>
        public Frame? Icon { get; }

        /// <summary>The color of a square with the title's first letter on it, null for none.</summary>
        public Color? Tile { get; }

        public FittedText Title { get; }

        /// <summary>The line under the title, null for none.</summary>
        public FittedText? Note { get; }

        /// <summary>What is on the right of the row, null for nothing: a watch has it in the note.</summary>
        public FittedText? Detail { get; }

        public bool IsMarked { get; set; }

        /// <summary>On a watch, where the row's top is in its list, and its height.</summary>
        public int Top { get; set; }

        public int Height { get; set; }

        public FittedRow(ListRow row)
        {
            Style style = Theme.Style;
            string note = row.Note;
            string detail = row.Detail;
            if (style.IsWatch)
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
