// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>The colors on a phone: squares with round corners, whose shape is the skin's.</summary>
    public sealed partial class Swatches
    {
        /// <summary>The space between two colors, across and down.</summary>
        private const int Gap = 18;

        private void PaintSquare(Painter painter, int index, int x, int y, int side)
        {
            // The color is the host's: the skin gives its shape, laid over it.
            painter.Canvas.DrawFilledRectangle(_colors[index], x, y, side, side);
            painter.DrawFrame(Theme.GetFrame("check.swatch.mask"), x, y, side, side);
            if (index == PressedItem || index == _selected)
            {
                painter.DrawFrame(Theme.GetFrame(index == PressedItem ? "check.swatch.pressed" : "check.swatch.on"), x, y, side, side);
            }
        }

        /// <summary>Where a square is: they share the width of the grid.</summary>
        private static Rectangle PlaceSquare(Painter painter, int top, int index)
        {
            int side = SquareSide(painter.MaxWidth);
            int x = painter.CenterX - (painter.MaxWidth / 2) + (index % Columns * (side + Gap));
            return new Rectangle(x, top + (index / Columns * (side + Gap)), side, side);
        }

        /// <summary>The side of one color's square on a grid that wide.</summary>
        private static int SquareSide(int width)
        {
            return (width - ((Columns - 1) * Gap)) / Columns;
        }
    }
}
