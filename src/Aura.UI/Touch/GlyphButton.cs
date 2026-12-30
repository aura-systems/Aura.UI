// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A button that shows a picture of the skin instead of a text, on the color of what holds it:
    /// Back and Home on a phone's navigation bar, for two.
    /// </summary>
    public sealed class GlyphButton : TouchButton
    {
        /// <summary>Space between the edge of the button and what lights up under the finger.</summary>
        private const int PressedInset = 8;

        private readonly Frame _glyph;
        private readonly Frame _disabledGlyph;

        /// <param name="glyph">The frame of the skin the button shows.</param>
        /// <param name="disabledGlyph">The frame it shows while it is not enabled.</param>
        /// <param name="pressedFrame">The name of the frame that lights up under the finger.</param>
        public GlyphButton(Frame glyph, Frame disabledGlyph, string pressedFrame, int x, int y, int width, int height)
            : base(string.Empty, x, y, width, height, null, pressedFrame)
        {
            _glyph = glyph;
            _disabledGlyph = disabledGlyph;
        }

        public override void Paint(Painter painter, int top)
        {
            // Nothing at rest; under the finger, the skin's frame a little inside the button.
            painter.DrawFrame(OwnFrame, PressedInset, top + PressedInset, Width - (PressedInset * 2), Height - (PressedInset * 2));

            // The skin places a glyph in the middle of the rectangle it is given, at its own size.
            painter.DrawFrame(IsEnabled ? _glyph : _disabledGlyph, 0, top, Width, Height);
        }
    }
}
