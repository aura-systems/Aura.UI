// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>The field on a watch: outlined in the accent, with its keys under it, or the numbers it has picked in its place.</summary>
    public sealed partial class TextField
    {
        private const int WatchHeight = 60;
        private const int MaxWatchWidth = 300;
        private const int Radius = 18;
        private const int Border = 2;
        private const int WatchPadding = 18;
        private const int KeysGap = 8;

        /// <summary>Over a keyboard the field is lower, which leaves room for the four rows and the dialog's buttons on the panel.</summary>
        private const int TypedHeight = 46;
        private const int KeyboardTop = TypedHeight + 6;

        /// <summary>The text in the two sizes it can have: an address too wide for the field is written smaller, where another text is cut.</summary>
        private readonly FittedText _bodyText = new(string.Empty, Style.Body);
        private readonly FittedText _smallText = new(string.Empty, Style.Small);

        /// <summary>The hint as it fits over a keyboard.</summary>
        private readonly FittedText _hintText = new(string.Empty, Style.Small);

        private void PaintOnWatch(Painter painter, int top)
        {
            if (Picker is not null)
            {
                Picker.Paint(painter, top, PressedItem);
                return;
            }

            if (Keyboard is not null)
            {
                PaintTyped(painter, top);
                Keyboard.Paint(painter, top + KeyboardTop, PressedItem);
                return;
            }

            ThemeColors colors = Theme.Colors;
            Accent accent = Theme.Accent;
            int width = PaintOutline(painter, top, WatchHeight, out int x);

            int room = width - (WatchPadding * 2) - CaretGap - CaretWidth;
            bool small = HasKeys && _bodyText.FullWidth > room;
            FittedText text = small ? _smallText : _bodyText;
            Font font = small ? Style.Small : Style.Body;
            int textTop = top + ((WatchHeight - font.Height) / 2);
            int textLeft = x + WatchPadding;
            if (_text.Length != 0)
            {
                painter.DrawText(text.For(room), font, colors.Text, textLeft, textTop);
            }
            else
            {
                painter.DrawText(_hint, font, colors.OffText, textLeft + CaretGap + CaretWidth + CaretGap, textTop);
            }

            painter.Canvas.DrawFilledRectangle(accent.PressedColor, textLeft + text.WidthFor(room) + CaretGap, textTop + 2, CaretWidth, font.Height - 4);
            if (HasKeys)
            {
                Keypad.Paint(painter, top + WatchHeight + KeysGap, PressedItem);
            }
        }

        /// <summary>The field over a keyboard: the end of what is typed, where the next character goes.</summary>
        private void PaintTyped(Painter painter, int top)
        {
            int width = PaintOutline(painter, top, TypedHeight, out int x);
            int room = width - (WatchPadding * 2) - CaretGap - CaretWidth;
            Font font = Style.Small;
            int textTop = top + ((TypedHeight - font.Height) / 2);
            int textLeft = x + WatchPadding;
            string shown = EndOf(_text, room, font);
            if (shown.Length > 0)
            {
                painter.DrawText(shown, font, Theme.Colors.Text, textLeft, textTop);
            }
            else
            {
                painter.DrawText(_hintText.For(room - CaretGap), font, Theme.Colors.OffText, textLeft + CaretGap + CaretWidth + CaretGap, textTop);
            }

            painter.Canvas.DrawFilledRectangle(Theme.Accent.PressedColor, textLeft + font.MeasureString(shown) + CaretGap, textTop + 2, CaretWidth, font.Height - 4);
        }

        /// <summary>The field's shape, outlined in the accent: the field is the one the keys go to.</summary>
        /// <returns>How wide it is there.</returns>
        private static int PaintOutline(Painter painter, int top, int height, out int x)
        {
            int width = Math.Min(painter.WidthAt(top, height), MaxWatchWidth);
            x = painter.CenterX - (width / 2);
            painter.FillRounded(x, top, width, height, Radius, Theme.Accent.Color);
            painter.FillRounded(x + Border, top + Border, width - (Border * 2), height - (Border * 2), Radius - Border, Theme.Colors.Surface);
            return width;
        }
    }
}
