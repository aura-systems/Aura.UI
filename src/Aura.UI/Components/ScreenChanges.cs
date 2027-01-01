// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Components
{
    /// <summary>
    /// What changed on the screen since the last frame, as the tiles of a grid, and the composing
    /// of those tiles alone. A tile is composed aside, then copied to the screen: what is around it
    /// is neither read nor written. Where a root component has no translucent pixel it is copied, and
    /// what is behind it is not composed.
    /// </summary>
    internal sealed class ScreenChanges
    {
        /// <summary>
        /// The width and the height of a tile. The mark of a finger is on 4 to 9 of them; smaller
        /// ones would cost more in calls than they save in pixels.
        /// </summary>
        private const int TileSize = 32;

        private const int OpaqueAlpha = unchecked((int)0xFF000000);

        /// <summary>A root component as a frame showed it.</summary>
        private readonly record struct ShownRoot(Component Component, Rectangle Area, byte Opacity);

        private readonly Canvas _screen;
        private readonly Canvas _tile = new(TileSize, TileSize);
        private readonly int[] _tilePixels;
        private readonly int _columns;
        private readonly int _rows;

        /// <summary>Whether each tile changed, row after row, and how many did.</summary>
        private readonly bool[] _changed;
        private int _count;

        /// <summary>The root components of the last frame, from the one behind to the one in front, and those of the frame being composed.</summary>
        private List<ShownRoot> _shown = [];
        private List<ShownRoot> _roots = [];

        /// <summary>Everything is to be composed at first.</summary>
        public ScreenChanges(Canvas screen)
        {
            _screen = screen;
            _tilePixels = PixelsOf(_tile);
            _columns = (screen.Width + TileSize - 1) / TileSize;
            _rows = (screen.Height + TileSize - 1) / TileSize;
            _changed = new bool[_columns * _rows];
            AddAll();
        }

        /// <summary>Adds a rectangle of the screen. What of it is outside the screen is left out.</summary>
        public void Add(Rectangle area)
        {
            int left = Math.Max(area.Left, 0);
            int top = Math.Max(area.Top, 0);
            int right = Math.Min(area.Right, _screen.Width);
            int bottom = Math.Min(area.Bottom, _screen.Height);
            if (left >= right || top >= bottom)
            {
                return;
            }

            for (int row = top / TileSize; row <= (bottom - 1) / TileSize; row++)
            {
                for (int column = left / TileSize; column <= (right - 1) / TileSize; column++)
                {
                    ref bool changed = ref _changed[(row * _columns) + column];
                    _count += changed ? 0 : 1;
                    changed = true;
                }
            }
        }

        /// <summary>Adds the whole screen.</summary>
        public void AddAll()
        {
            Array.Fill(_changed, true);
            _count = _changed.Length;
        }

        /// <summary>Composes what changed from the visible root components, in that order, and starts again with nothing changed.</summary>
        public void Compose(List<Component> components)
        {
            FindRoots(components);
            if (_count > _changed.Length / 2)
            {
                // Each pixel of a tile is written twice: on most of the screen, composing in place costs less.
                for (int i = 0; i < _roots.Count; i++)
                {
                    ShownRoot root = _roots[i];
                    int[] pixels = PixelsOf(root.Component.GetBuffer());
                    if (root.Opacity == byte.MaxValue && IsOpaque(pixels))
                    {
                        _screen.DrawArray(pixels, root.Area.X, root.Area.Y, root.Area.Width, root.Area.Height);
                    }
                    else
                    {
                        _screen.DrawCanvas(root.Component.GetBuffer(), root.Area.X, root.Area.Y, root.Opacity);
                    }
                }
            }
            else
            {
                for (int i = 0; i < _changed.Length && _count > 0; i++)
                {
                    if (_changed[i])
                    {
                        _count--;
                        ComposeTile(i % _columns * TileSize, i / _columns * TileSize);
                    }
                }
            }

            Array.Clear(_changed);
            _count = 0;
        }

        /// <summary>
        /// Lists the roots of this frame. One that came, went, moved, faded or changed place in the
        /// order since the last frame changes the screen where it was and where it is.
        /// </summary>
        private void FindRoots(List<Component> components)
        {
            (_shown, _roots) = (_roots, _shown);
            _roots.Clear();
            for (int i = 0; i < components.Count; i++)
            {
                Component component = components[i];
                if (component.IsRoot && component.Visible)
                {
                    _roots.Add(new ShownRoot(component, component.ScreenArea, component.Opacity));
                }
            }

            for (int i = 0; i < Math.Max(_shown.Count, _roots.Count); i++)
            {
                if (i < _shown.Count && i < _roots.Count && _shown[i] == _roots[i])
                {
                    continue;
                }

                if (i < _shown.Count)
                {
                    Add(_shown[i].Area);
                }

                if (i < _roots.Count)
                {
                    Add(_roots[i].Area);
                }
            }
        }

        private void ComposeTile(int left, int top)
        {
            Rectangle area = Rectangle.Intersect(new(left, top, TileSize, TileSize), new(0, 0, _screen.Width, _screen.Height));
            int first = _roots.Count - 1;
            while (first >= 0 && !TryCopyToTile(_roots[first], area))
            {
                first--;
            }

            if (first < 0)
            {
                _tile.Clear(Color.Black);
            }

            for (int i = first + 1; i < _roots.Count; i++)
            {
                ShownRoot root = _roots[i];
                if (root.Area.IntersectsWith(area))
                {
                    _tile.DrawCanvas(root.Component.GetBuffer(), root.Area.X - left, root.Area.Y - top, root.Opacity);
                }
            }

            _screen.DrawArray(_tilePixels, left, top, TileSize, TileSize);
        }

        /// <summary>Puts on the tile what a root component has there, when it covers all of it and nothing behind shows through.</summary>
        private bool TryCopyToTile(ShownRoot root, Rectangle area)
        {
            if (root.Opacity != byte.MaxValue || !root.Area.Contains(area))
            {
                return false;
            }

            ReadOnlySpan<int> pixels = PixelsOf(root.Component.GetBuffer());
            for (int row = 0; row < area.Height; row++)
            {
                int start = ((area.Y - root.Area.Y + row) * root.Area.Width) + area.X - root.Area.X;
                ReadOnlySpan<int> line = pixels.Slice(start, area.Width);
                if (!IsOpaque(line))
                {
                    return false;
                }

                line.CopyTo(_tilePixels.AsSpan(row * TileSize));
            }

            return true;
        }

        /// <summary>Whether no pixel is translucent. Those of a block are looked at together: a translucent one leaves a hole in the alpha they share.</summary>
        private static bool IsOpaque(ReadOnlySpan<int> pixels)
        {
            const int Block = 256;

            while (pixels.Length >= Vector128<int>.Count)
            {
                int length = Math.Min(pixels.Length, Block) & ~(Vector128<int>.Count - 1);
                Vector128<int> shared = Vector128<int>.AllBitsSet;
                foreach (Vector128<int> four in MemoryMarshal.Cast<int, Vector128<int>>(pixels.Slice(0, length)))
                {
                    shared &= four;
                }

                Vector128<int> opaque = Vector128.Create(OpaqueAlpha);
                if ((shared & opaque) != opaque)
                {
                    return false;
                }

                pixels = pixels.Slice(length);
            }

            foreach (int pixel in pixels)
            {
                if ((pixel & OpaqueAlpha) != OpaqueAlpha)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>A canvas always has pixels: only what it returns them as says otherwise.</summary>
        private static int[] PixelsOf(Canvas canvas)
        {
            return canvas.GetBuffer() ?? [];
        }
    }
}
