// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A grid of colors a finger picks one of, <see cref="Columns"/> to a row, and a ring around the
    /// one chosen. The colors are the host's to give. On a phone each is a square with round
    /// corners, whose shape is the skin's: its corners are in the color of the screen around them,
    /// so the grid sits on the screen's own background. On a watch each is a disc.
    /// </summary>
    public sealed partial class Swatches : TouchComponent
    {
        /// <summary>How many colors a row has.</summary>
        public const int Columns = 5;

        private readonly List<Color> _colors = [];
        private readonly int _rows;
        private int _selected = NoItem;

        /// <summary>Called after a tap chose another color. Not called when code sets the choice.</summary>
        public Action? Changed { get; set; }

        /// <summary>How many colors the grid has room for.</summary>
        public int Capacity => Style.IsWatch ? int.MaxValue : _rows * Columns;

        /// <summary>
        /// The color chosen, from 0, or -1 for none. Setting it calls nothing; an index outside
        /// the colors chooses none.
        /// </summary>
        public int SelectedIndex
        {
            get => _selected;
            set
            {
                int index = value >= 0 && value < _colors.Count ? value : NoItem;
                if (index != _selected)
                {
                    _selected = index;
                    MarkDirty();
                }
            }
        }

        /// <param name="rows">How many rows of colors the grid has room for on a phone, one at least. A watch gives it the rows its colors take.</param>
        public Swatches(int width, int rows) : base(0, 0, width, (rows * SquareSide(width)) + ((rows - 1) * Gap))
        {
            _rows = rows;
        }

        /// <summary>Replaces the colors, each 0xRRGGBB, which chooses none. Colors past <see cref="Capacity"/> are not shown.</summary>
        public void SetColors(IReadOnlyList<int> colors)
        {
            _colors.Clear();
            for (int i = 0; i < colors.Count && i < Capacity; i++)
            {
                _colors.Add(Accent.ToColor(colors[i]));
            }

            _selected = NoItem;
            MarkDirty();
        }

        public override void Measure(int width)
        {
            if (!Style.IsWatch)
            {
                MeasuredHeight = Height;
                return;
            }

            int rows = (_colors.Count + Columns - 1) / Columns;
            MeasuredHeight = rows == 0 ? 0 : (rows * Diameter) + ((rows - 1) * RowGap);
        }

        public override void Paint(Painter painter, int top)
        {
            for (int i = 0; i < _colors.Count; i++)
            {
                Rectangle place = Place(painter, top, i);
                if (Style.IsWatch)
                {
                    PaintDisc(painter, i, place.X, place.Y);
                }
                else
                {
                    PaintSquare(painter, i, place.X, place.Y, place.Width);
                }
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            for (int i = 0; i < _colors.Count; i++)
            {
                if (Place(painter, top, i).Contains(x, y))
                {
                    return i;
                }
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            if (item >= 0 && item < _colors.Count && item != _selected)
            {
                SelectedIndex = item;
                Changed?.Invoke();
            }
        }

        /// <summary>Where a color is on the canvas.</summary>
        private static Rectangle Place(Painter painter, int top, int index)
        {
            return Style.IsWatch ? PlaceDisc(painter, top, index) : PlaceSquare(painter, top, index);
        }
    }
}
