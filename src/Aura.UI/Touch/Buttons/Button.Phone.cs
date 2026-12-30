// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>The button on a phone: the skin's frames.</summary>
    public partial class Button
    {
        private const int PhoneHeight = 88;

        /// <summary>The space on each side of the text of a button that is as wide as it asks for.</summary>
        private const int PhonePadding = 24;

        private static void PaintPhoneShape(Painter painter, int x, int top, int width, int height, bool quiet, bool pressed)
        {
            string name = quiet ? (pressed ? "button.quiet.pressed" : "button.quiet.normal") : pressed ? "button.pressed" : "button.normal";
            painter.DrawFrame(Theme.GetFrame(name), x, top, width, height);
        }

        /// <summary>The width of the two round ends of the skin's button.</summary>
        private static int PhoneEndsWidth()
        {
            Frame frame = Theme.GetFrame("button.normal");
            return frame.LeftBorder + frame.RightBorder;
        }
    }
}
