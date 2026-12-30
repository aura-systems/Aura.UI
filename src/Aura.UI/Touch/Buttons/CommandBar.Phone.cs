// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch
{
    /// <summary>The commands on a phone: a bar.</summary>
    public sealed partial class CommandBar
    {
        private const int BarHeight = 108;
        private const int GlyphSize = 40;
        private const int GlyphTop = 14;
        private const int LabelTop = 62;

        /// <summary>The space between the edge of a command and what lights up under the finger.</summary>
        private const int PressedInset = 6;

        private void PaintOnPhone(Painter painter, int index, int x, int top, int slot)
        {
            Command command = _commands[index];
            if (PressedItem == index)
            {
                painter.DrawFrame(Theme.GetFrame("list.selection"), x + PressedInset, top + PressedInset, slot - (PressedInset * 2), BarHeight - (PressedInset * 2));
            }

            painter.DrawPicture(command.Glyph, x, top + GlyphTop, slot, GlyphSize, OpacityOf(command));
            painter.DrawText(command.Label.For(slot), Style.Small, ColorOf(command), x + ((slot - command.Label.WidthFor(slot)) / 2), top + LabelTop);
        }
    }
}
