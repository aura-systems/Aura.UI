// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The colors of the touch components that are not in a frame of the skin: those of their
    /// text, and those of the shapes a column draws in code, since a skin's frames are sized for a
    /// phone. The accent is <see cref="TouchSkin.Accent"/>.
    /// </summary>
    public sealed class TouchPalette
    {
        /// <summary>The color of a text.</summary>
        public Color Text { get; init; } = Color.White;

        /// <summary>The color of the text that says less: a detail, a note, a placeholder.</summary>
        public Color DimText { get; init; } = Color.LightGray;

        /// <summary>The color of the text of what cannot be used now.</summary>
        public Color OffText { get; init; } = Color.Gray;

        /// <summary>What is behind the components of a column.</summary>
        public Color Background { get; init; } = Color.Black;

        /// <summary>What a row, a field or a quiet button of a column is filled with.</summary>
        public Color Surface { get; init; } = Color.DimGray;

        /// <summary>The same under the finger.</summary>
        public Color SurfacePressed { get; init; } = Color.Gray;
    }
}
