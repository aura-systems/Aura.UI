// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>A row of a <see cref="TouchList"/>: a title, and what may go with it.</summary>
    public readonly struct ListRow
    {
        /// <summary>The picture on the left of the row.</summary>
        public RowIcon Icon { get; }

        public string Title { get; }

        /// <summary>A second line under the title, dimmer. Empty for none.</summary>
        public string Note { get; }

        /// <summary>What the right of the row says, dimmer, which a column puts on the second line. Empty for nothing.</summary>
        public string Detail { get; }

        /// <summary>
        /// The color of a square with the first letter of the title on it, in place of a picture:
        /// the row of an app, in the list of a watch's apps. Null for none.
        /// </summary>
        public Color? Tile { get; init; }

        public ListRow(RowIcon icon, string title, string note, string detail)
        {
            Icon = icon;
            Title = title;
            Note = note;
            Detail = detail;
        }
    }
}
