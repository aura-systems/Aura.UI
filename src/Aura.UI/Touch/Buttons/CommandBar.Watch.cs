// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>The commands on a watch: round buttons, each over its word.</summary>
    public sealed partial class CommandBar
    {
        /// <summary>The diameter of a command's button, and the least it has where the panel is narrow.</summary>
        private const int MaxDiameter = 68;
        private const int MinDiameter = 44;

        /// <summary>The most room a command takes across, and the space kept on each side of its button.</summary>
        private const int MaxSlot = 118;
        private const int SlotPadding = 6;

        private const int LabelGap = 4;

        /// <summary>The space a word leaves to the next.</summary>
        private const int WordGap = 4;

        private static int WatchHeight => MaxDiameter + LabelGap + Style.Small.Height;

        private void PaintOnWatch(Painter painter, int index, int x, int top, int slot)
        {
            Command command = _commands[index];
            int diameter = Math.Clamp(slot - (SlotPadding * 2), MinDiameter, MaxDiameter);
            int middle = x + (slot / 2);
            int discTop = top + ((MaxDiameter - diameter) / 2);
            SoftShapes.FillDisc(painter.Canvas, middle - (diameter / 2), discTop, diameter, PressedItem == index ? Theme.Colors.SurfacePressed : Theme.Colors.Surface);
            FrameDrawing.DrawPicture(painter.Canvas, command.Glyph, middle - (command.Glyph.PictureWidth / 2), discTop + ((diameter - command.Glyph.PictureHeight) / 2), OpacityOf(command));

            int room = slot - WordGap;
            painter.DrawText(command.Label.For(room), Style.Small, ColorOf(command), middle - (command.Label.WidthFor(room) / 2), top + MaxDiameter + LabelGap);
        }
    }
}
