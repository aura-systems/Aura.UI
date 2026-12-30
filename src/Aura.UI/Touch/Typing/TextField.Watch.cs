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

        /// <summary>The text in the two sizes it can have: an address too wide for the field is written smaller, where another text is cut.</summary>
        private readonly FittedText _bodyText = new(string.Empty, Style.Body);
        private readonly FittedText _smallText = new(string.Empty, Style.Small);

        private void PaintOnWatch(Painter painter, int top)
        {
            if (Picker is not null)
            {
                Picker.Paint(painter, top, PressedItem);
                return;
            }

            ThemeColors colors = Theme.Colors;
            Accent accent = Theme.Accent;
            int width = Math.Min(painter.WidthAt(top, WatchHeight), MaxWatchWidth);
            int x = painter.CenterX - (width / 2);

            // An outline in the accent: the field is the one the keys go to.
            painter.FillRounded(x, top, width, WatchHeight, Radius, accent.Color);
            painter.FillRounded(x + Border, top + Border, width - (Border * 2), WatchHeight - (Border * 2), Radius - Border, colors.Surface);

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
    }
}
