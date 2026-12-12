// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>A row of a <see cref="TouchList"/>: a title, and what may go with it.</summary>
    public readonly struct TouchListRow
    {
        /// <summary>The picture on the left of the row, a frame of a skin. Null for none.</summary>
        public Frame? Icon { get; }

        public string Title { get; }

        /// <summary>A second line under the title, dimmer. Empty for none.</summary>
        public string Note { get; }

        /// <summary>What the right of the row says, dimmer. Empty for nothing.</summary>
        public string Detail { get; }

        public TouchListRow(Frame? icon, string title, string note, string detail)
        {
            Icon = icon;
            Title = title;
            Note = note;
            Detail = detail;
        }
    }
}
