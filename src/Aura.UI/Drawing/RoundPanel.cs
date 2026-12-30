// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Drawing
{
    /// <summary>
    /// The circle a round panel shows of its square canvas: how far it goes on each row, whether a
    /// place is in it, and what is outside cleared.
    /// </summary>
    public sealed class RoundPanel
    {
        private readonly int _size;
        private readonly Color _outside;

        /// <summary>For each row of the canvas, how far the circle goes on each side of its middle.</summary>
        private readonly int[] _halfChords;

        /// <param name="size">The width and the height of the canvas, and the circle's diameter.</param>
        /// <param name="outside">What the canvas is outside the circle.</param>
        public RoundPanel(int size, Color outside)
        {
            _size = size;
            _outside = outside;
            _halfChords = new int[size];
            float radius = size / 2;
            for (int row = 0; row < size; row++)
            {
                float down = row + 0.5f - radius;
                float squared = (radius * radius) - (down * down);
                _halfChords[row] = squared <= 0f ? 0 : (int)MathF.Sqrt(squared);
            }
        }

        /// <summary>How far the circle goes on each side of the middle of a row.</summary>
        public int HalfChord(int row)
        {
            return _halfChords[row];
        }

        /// <summary>Whether a place of the canvas is in the circle.</summary>
        public bool Contains(int x, int y)
        {
            return y >= 0 && y < _size && Math.Abs(x - (_size / 2)) <= _halfChords[y];
        }

        /// <summary>Paints the canvas over outside the circle.</summary>
        public void ClearOutside(Canvas canvas)
        {
            int middle = _size / 2;
            for (int row = 0; row < _size; row++)
            {
                int half = _halfChords[row];
                canvas.DrawFilledRectangle(_outside, 0, row, middle - half, 1);
                canvas.DrawFilledRectangle(_outside, middle + half, row, _size - middle - half, 1);
            }
        }
    }
}
