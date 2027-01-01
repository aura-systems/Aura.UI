// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Aura.UI.Drawing;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Input
{
    /// <summary>
    /// The mark of the pointer on a screen made for a finger: a ring, thicker while it presses. A
    /// ring and not a disc, so what is under the finger stays visible.
    /// </summary>
    public sealed class PointerMark
    {
        private readonly int _radius;
        private readonly int _thickness;
        private readonly int _pressedThickness;
        private readonly Color _color;

        private int _x;
        private int _y;

        /// <summary>Whether the pointer was pressing, the last time it was followed.</summary>
        public bool IsPressed { get; private set; }

        /// <param name="x">Where the pointer is until it is followed.</param>
        /// <param name="thickness">How thick the ring is at rest.</param>
        /// <param name="pressedThickness">How thick it is while the pointer presses.</param>
        public PointerMark(int x, int y, int radius, int thickness, int pressedThickness, Color color)
        {
            _x = x;
            _y = y;
            _radius = radius;
            _thickness = thickness;
            _pressedThickness = pressedThickness;
            _color = color;
        }

        /// <summary>Takes where the kit's pointer is. Call it once a pass, after the pointer's own update.</summary>
        /// <returns>True when it moved, pressed or lifted since the last call: the mark is to be drawn again.</returns>
        public bool Follow()
        {
            PointerManager pointer = Gui.Pointer;
            if (pointer.X == _x && pointer.Y == _y && pointer.IsLeftButtonDown == IsPressed)
            {
                return false;
            }

            _x = pointer.X;
            _y = pointer.Y;
            IsPressed = pointer.IsLeftButtonDown;
            return true;
        }

        /// <summary>Draws the mark on the screen. Call it once the frame is composed, before it is shown.</summary>
        public void Draw(Canvas screen)
        {
            // The next frame takes the mark away from here. The ring's soft edge goes a pixel past its radius.
            int reach = _radius + 1;
            Gui.Windows.Invalidate(_x - reach, _y - reach, reach * 2, reach * 2);
            SoftShapes.DrawRing(screen, _x, _y, _radius, IsPressed ? _pressedThickness : _thickness, _color);
        }
    }
}
