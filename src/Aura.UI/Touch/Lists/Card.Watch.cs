// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>The card on a watch: each row a shape of its own, the title over the value.</summary>
    public sealed partial class Card
    {
        private const int RowGap = 6;
        private const int Radius = 26;
        private const int WatchPadding = 22;
        private const int VerticalPadding = 12;

        /// <summary>The space between a row's text and what is on its right.</summary>
        private const int AccessoryGap = 12;

        /// <summary>The most lines a value, or the title of a switch, takes.</summary>
        private const int MaxLines = 2;

        /// <summary>A row with a switch is at least this high: a finger's width.</summary>
        private const int MinSwitchRowHeight = 76;

        private void PaintOnWatch(Painter painter, CardRow row, int index, int x, int y, int width)
        {
            ThemeColors colors = Theme.Colors;
            bool pressed = PressedItem == RowItem(index) || PressedItem == SwitchItem(index);
            painter.FillRounded(x, y, width, row.Height, Radius, pressed ? colors.SurfacePressed : colors.Surface);

            int accessory = PaintAccessory(painter, row, false, x + width, y);
            int room = width - (WatchPadding * 2) - (accessory == 0 ? 0 : accessory + AccessoryGap);
            int left = x + WatchPadding;
            if (row.Switch is not null && !row.HasBoth)
            {
                PaintLines(painter, row, left, y + ((row.Height - (row.Lines.Count * Style.Body.Height)) / 2), room);
                return;
            }

            painter.DrawText(row.FittedTitle.For(room), Style.Small, colors.DimText, left, y + VerticalPadding);
            PaintLines(painter, row, left, y + VerticalPadding + Style.Small.Height, room);
        }

        private static void PaintLines(Painter painter, CardRow row, int x, int top, int room)
        {
            for (int i = 0; i < row.Lines.Count; i++)
            {
                painter.DrawText(row.Lines[i].For(room), Style.Body, Theme.Colors.Text, x, top + (i * Style.Body.Height));
            }
        }

        /// <summary>Puts the text of a row on its lines, and gives the row the height they take.</summary>
        private static void MeasureOnWatch(CardRow row, int room)
        {
            Frame? accessory = row.Switch is not null ? Theme.GetFrame("check.on.normal") : row.Click is not null ? Theme.GetFrame("list.arrow") : null;
            room -= accessory is null ? 0 : accessory.PictureWidth + AccessoryGap;

            bool titled = row.Switch is null || row.HasBoth;
            List<string> lines = TextLines.Wrap(titled ? row.Value : row.Title, Style.Body, room, MaxLines);
            if (lines.Count == 0)
            {
                // A value not given yet keeps its place.
                lines.Add(string.Empty);
            }

            row.Lines.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                row.Lines.Add(new FittedText(lines[i], Style.Body));
            }

            int height = (titled ? Style.Small.Height : 0) + (row.Lines.Count * Style.Body.Height) + (VerticalPadding * 2);
            row.Height = row.Switch is null ? height : Math.Max(MinSwitchRowHeight, height);
        }
    }
}
