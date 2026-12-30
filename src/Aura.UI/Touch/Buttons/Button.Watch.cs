// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>The button on a watch: a shape with two round ends, as wide as its text asks for.</summary>
    public partial class Button
    {
        private const int WatchHeight = 64;
        private const int WatchPadding = 28;
        private const int MinWatchWidth = 200;

        private static void PaintWatchShape(Painter painter, int x, int top, int width, int height, bool quiet, bool pressed)
        {
            ThemeColors colors = Theme.Colors;
            Accent accent = Theme.Accent;
            Color fill = quiet ? (pressed ? colors.SurfacePressed : colors.Surface) : pressed ? accent.PressedColor : accent.Color;
            painter.FillRounded(x, top, width, height, height / 2, fill);
        }

        private int WatchWidth(int room)
        {
            return Math.Min(room, Math.Max(MinWatchWidth, _text.FullWidth + (WatchPadding * 2)));
        }
    }
}
