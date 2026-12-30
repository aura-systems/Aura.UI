// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>The colors on a watch: discs, the space between them what the panel leaves.</summary>
    public sealed partial class Swatches
    {
        private const int Diameter = 56;
        private const int RowGap = 12;

        /// <summary>The most space between two discs of a row, and the least where the panel is narrow.</summary>
        private const int MaxGap = 16;
        private const int MinGap = 4;

        /// <summary>The ring of the color chosen, and the space between it and the color.</summary>
        private const int RingWidth = 4;
        private const int RingGap = 4;

        private void PaintDisc(Painter painter, int index, int x, int y)
        {
            if (index != _selected)
            {
                SoftShapes.FillDisc(painter.Canvas, x, y, Diameter, _colors[index]);
                return;
            }

            const int Inset = RingWidth + RingGap;
            SoftShapes.FillDisc(painter.Canvas, x, y, Diameter, Theme.Colors.Text);
            SoftShapes.FillDisc(painter.Canvas, x + RingWidth, y + RingWidth, Diameter - (RingWidth * 2), Theme.Colors.Background);
            SoftShapes.FillDisc(painter.Canvas, x + Inset, y + Inset, Diameter - (Inset * 2), _colors[index]);
        }

        /// <summary>Where a disc is: the discs of a row share the width there is for it.</summary>
        private static Rectangle PlaceDisc(Painter painter, int top, int index)
        {
            int y = top + (index / Columns * (Diameter + RowGap));
            int gap = Math.Clamp((painter.WidthAt(y, Diameter) - (Columns * Diameter)) / (Columns - 1), MinGap, MaxGap);
            int x = painter.CenterX - (((Columns * Diameter) + ((Columns - 1) * gap)) / 2) + (index % Columns * (Diameter + gap));
            return new Rectangle(x, y, Diameter, Diameter);
        }
    }
}
