// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A grid of colors a finger picks one of, <see cref="Columns"/> to a row: each a square with
    /// round corners, and a ring around the one chosen. The colors are the host's to give; the
    /// shapes are the skin's. The skin's corners are in the color of the screen around them, so
    /// the grid sits on the screen's own background.
    /// </summary>
    public sealed class Swatches : Component
    {
        /// <summary>How many colors a row has.</summary>
        public const int Columns = 5;

        /// <summary>Space between two colors, across and down.</summary>
        private const int Gap = 18;

        private readonly Frame _mask;
        private readonly Frame _chosen;
        private readonly Frame _pressed;
        private readonly int _rows;

        private Color[] _colors = [];
        private int _selected = -1;

        /// <summary>The color the finger went down on, -1 while no finger is on the grid.</summary>
        private int _held = -1;

        /// <summary>Called after a tap chose another color. Not called when code sets the choice.</summary>
        public Action? Changed { get; set; }

        /// <summary>How many colors the grid has room for: its rows times <see cref="Columns"/>.</summary>
        public int Capacity => _rows * Columns;

        /// <summary>
        /// The color chosen, from 0, or -1 for none. Setting it calls nothing; an index outside
        /// the colors chooses none.
        /// </summary>
        public int SelectedIndex
        {
            get => _selected;
            set
            {
                int index = value >= 0 && value < _colors.Length ? value : -1;
                if (index != _selected)
                {
                    _selected = index;
                    MarkDirty();
                }
            }
        }

        /// <summary>The side of one color's square on a grid that wide.</summary>
        public static int SwatchSize(int width)
        {
            return (width - ((Columns - 1) * Gap)) / Columns;
        }

        /// <summary>The height of a grid that wide, with that many rows.</summary>
        public static int GridHeight(int width, int rows)
        {
            return (rows * SwatchSize(width)) + ((rows - 1) * Gap);
        }

        /// <param name="rows">How many rows of colors the grid has room for, one at least.</param>
        public Swatches(int x, int y, int width, int rows) : base(x, y, width, GridHeight(width, Math.Max(1, rows)))
        {
            _rows = Math.Max(1, rows);
            _mask = TouchSkin.GetFrame("check.swatch.mask");
            _chosen = TouchSkin.GetFrame("check.swatch.on");
            _pressed = TouchSkin.GetFrame("check.swatch.pressed");
        }

        /// <summary>Replaces the colors, which chooses none. Colors past <see cref="Capacity"/> are not shown.</summary>
        public void SetColors(Color[] colors)
        {
            ArgumentNullException.ThrowIfNull(colors);

            Color[] kept = new Color[Math.Min(colors.Length, Capacity)];
            Array.Copy(colors, kept, kept.Length);
            _colors = kept;
            _selected = -1;
            _held = -1;
            MarkDirty();
        }

        public override void Update()
        {
            PointerManager pointer = Gui.Pointer;
            int under = SwatchAt(pointer.X, pointer.Y);

            int held = _held;
            if (pointer.IsLeftPressOn(this))
            {
                held = under;
            }
            else if (_held >= 0 && !pointer.IsLeftButtonDown)
            {
                // A tap is the release seen on the color the finger went down on.
                held = -1;
                if (under == _held && pointer.IsLeftButtonReleased && under != _selected)
                {
                    _selected = under;
                    MarkDirty();
                    Changed?.Invoke();
                }
            }

            if (held != _held)
            {
                _held = held;
                MarkDirty();
            }
        }

        public override void Draw()
        {
            Clear(Color.Transparent);

            int size = SwatchSize(Width);
            for (int i = 0; i < _colors.Length; i++)
            {
                int x = i % Columns * (size + Gap);
                int y = i / Columns * (size + Gap);

                // The color is the host's: the skin gives its shape, laid over it.
                DrawFilledRectangle(_colors[i], x, y, size, size);
                DrawFrame(_mask, x, y, size, size);

                if (i == _held)
                {
                    DrawFrame(_pressed, x, y, size, size);
                }
                else if (i == _selected)
                {
                    DrawFrame(_chosen, x, y, size, size);
                }
            }
        }

        /// <summary>The color under a point of the screen, -1 for none: the gaps between them are no color.</summary>
        private int SwatchAt(int pointerX, int pointerY)
        {
            int x = pointerX - AbsoluteX;
            int y = pointerY - AbsoluteY;
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                return -1;
            }

            int size = SwatchSize(Width);
            int column = x / (size + Gap);
            int row = y / (size + Gap);
            if (x - (column * (size + Gap)) >= size || y - (row * (size + Gap)) >= size || column >= Columns)
            {
                return -1;
            }

            int index = (row * Columns) + column;
            return index < _colors.Length ? index : -1;
        }
    }
}
