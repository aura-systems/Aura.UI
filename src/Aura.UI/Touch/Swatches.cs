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
    /// so the grid sits on the screen's own background. In a column each is a disc.
    /// </summary>
    public sealed class Swatches : TouchComponent
    {
        /// <summary>How many colors a row has.</summary>
        public const int Columns = 5;

        /// <summary>On a phone, the space between two colors, across and down.</summary>
        private const int ScreenGap = 18;

        private const int Diameter = 56;
        private const int RowGap = 12;

        /// <summary>In a column, the most space between two discs of a row, and the least where the panel is narrow.</summary>
        private const int MaxGap = 16;
        private const int MinGap = 4;

        /// <summary>In a column, the ring of the color chosen, and the space between it and the color.</summary>
        private const int RingWidth = 4;
        private const int RingGap = 4;

        private readonly List<Color> _colors = [];
        private readonly int _rows;
        private int _selected = NoItem;

        /// <summary>Called after a tap chose another color. Not called when code sets the choice.</summary>
        public Action? Changed { get; set; }

        /// <summary>How many colors the grid has room for.</summary>
        public int Capacity => Style.IsColumn ? int.MaxValue : _rows * Columns;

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

        /// <param name="rows">How many rows of colors the grid has room for on a phone, one at least. A column gives it the rows its colors take.</param>
        public Swatches(int width, int rows) : base(0, 0, width, (rows * SquareSide(width)) + ((rows - 1) * ScreenGap))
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
            if (!Style.IsColumn)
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
                Place(painter, top, i, out int x, out int y, out int side);
                if (Style.IsColumn)
                {
                    PaintDisc(painter, i, x, y);
                }
                else
                {
                    // The color is the host's: the skin gives its shape, laid over it.
                    painter.Canvas.DrawFilledRectangle(_colors[i], x, y, side, side);
                    painter.DrawFrame(TouchSkin.GetFrame("check.swatch.mask"), x, y, side, side);
                    if (i == PressedItem || i == _selected)
                    {
                        painter.DrawFrame(TouchSkin.GetFrame(i == PressedItem ? "check.swatch.pressed" : "check.swatch.on"), x, y, side, side);
                    }
                }
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            for (int i = 0; i < _colors.Count; i++)
            {
                Place(painter, top, i, out int left, out int colorTop, out int side);
                if (x >= left && x < left + side && y >= colorTop && y < colorTop + side)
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

        private void PaintDisc(Painter painter, int index, int x, int y)
        {
            if (index != _selected)
            {
                SoftShapes.FillDisc(painter.Canvas, x, y, Diameter, _colors[index]);
                return;
            }

            const int Inset = RingWidth + RingGap;
            SoftShapes.FillDisc(painter.Canvas, x, y, Diameter, TouchSkin.TextColor);
            SoftShapes.FillDisc(painter.Canvas, x + RingWidth, y + RingWidth, Diameter - (RingWidth * 2), TouchSkin.Palette.Background);
            SoftShapes.FillDisc(painter.Canvas, x + Inset, y + Inset, Diameter - (Inset * 2), _colors[index]);
        }

        /// <summary>Where a color is: the colors of a row share the width there is for it.</summary>
        private static void Place(Painter painter, int top, int index, out int x, out int y, out int side)
        {
            int gap = ScreenGap;
            int rowGap = ScreenGap;
            if (Style.IsColumn)
            {
                side = Diameter;
                rowGap = RowGap;
                y = top + (index / Columns * (side + rowGap));
                gap = Math.Clamp((painter.WidthAt(y, side) - (Columns * side)) / (Columns - 1), MinGap, MaxGap);
                x = painter.CenterX - (((Columns * side) + ((Columns - 1) * gap)) / 2);
            }
            else
            {
                side = SquareSide(painter.MaxWidth);
                y = top + (index / Columns * (side + rowGap));
                x = painter.CenterX - (painter.MaxWidth / 2);
            }

            x += index % Columns * (side + gap);
        }

        /// <summary>On a phone, the side of one color's square on a grid that wide.</summary>
        private static int SquareSide(int width)
        {
            return (width - ((Columns - 1) * ScreenGap)) / Columns;
        }
    }
}
