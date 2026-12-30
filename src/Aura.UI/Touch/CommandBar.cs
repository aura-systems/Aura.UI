// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Commands side by side, each a glyph of the touch skin over a word, and all the same width. A
    /// tap on a command runs it. On a phone they are a bar, for the bottom of a screen. A column has
    /// no room for a bar that stays: they are round buttons in it, each with its word under it.
    /// </summary>
    public sealed class CommandBar : TouchComponent
    {
        /// <summary>The most commands a bar has room for.</summary>
        public const int MaxCommands = 5;

        private const int BarHeight = 108;
        private const int GlyphSize = 40;
        private const int GlyphTop = 14;
        private const int LabelTop = 62;

        /// <summary>On a phone, the space between the edge of a command and what lights up under the finger.</summary>
        private const int PressedInset = 6;

        /// <summary>In a column, the diameter of a command's button, and the least it has where the panel is narrow.</summary>
        private const int MaxDiameter = 68;
        private const int MinDiameter = 44;

        /// <summary>In a column, the most room a command takes across, and the space kept on each side of its button.</summary>
        private const int MaxSlot = 118;
        private const int SlotPadding = 6;

        private const int LabelGap = 4;

        /// <summary>The space a word of a column leaves to the next.</summary>
        private const int WordGap = 4;

        /// <summary>How opaque the glyph of a command that is not enabled is drawn, of 255.</summary>
        private const byte DisabledOpacity = 80;

        private readonly List<Command> _commands = [];

        /// <summary>How many commands the bar has.</summary>
        public int Count => _commands.Count;

        internal override int GapAbove => 20;

        public CommandBar(int width) : base(0, 0, width, BarHeight)
        {
        }

        /// <summary>Adds a command after the ones the bar has.</summary>
        /// <param name="glyph">The frame of the skin the command shows.</param>
        /// <param name="text">The word under the glyph.</param>
        public Command Add(Frame glyph, string text)
        {
            Command command = new(this, glyph, text);
            _commands.Add(command);
            MarkDirty();
            return command;
        }

        public override void Measure(int width)
        {
            MeasuredHeight = !Style.IsColumn ? BarHeight : _commands.Count == 0 ? 0 : MaxDiameter + LabelGap + Style.Small.Height;
        }

        public override void Paint(Painter painter, int top)
        {
            bool column = Style.IsColumn;
            if (!column)
            {
                painter.DrawFrame(TouchSkin.GetFrame("list"), 0, top, Width, BarHeight);
            }

            Place(painter, top, out int left, out int slot);
            for (int i = 0; i < _commands.Count; i++)
            {
                Command command = _commands[i];
                int x = left + (i * slot);
                byte opacity = command.IsEnabled ? byte.MaxValue : DisabledOpacity;
                int labelTop = top + LabelTop;
                int room = slot;
                if (column)
                {
                    int diameter = Math.Clamp(slot - (SlotPadding * 2), MinDiameter, MaxDiameter);
                    int middle = x + (slot / 2);
                    int discTop = top + ((MaxDiameter - diameter) / 2);
                    TouchPalette palette = TouchSkin.Palette;
                    SoftShapes.FillDisc(painter.Canvas, middle - (diameter / 2), discTop, diameter, PressedItem == i ? palette.SurfacePressed : palette.Surface);
                    FrameDrawing.DrawPicture(painter.Canvas, command.Glyph, middle - (command.Glyph.PictureWidth / 2), discTop + ((diameter - command.Glyph.PictureHeight) / 2), opacity);
                    labelTop = top + MaxDiameter + LabelGap;
                    room = slot - WordGap;
                }
                else
                {
                    if (PressedItem == i)
                    {
                        painter.DrawFrame(TouchSkin.GetFrame("list.selection"), x + PressedInset, top + PressedInset, slot - (PressedInset * 2), BarHeight - (PressedInset * 2));
                    }

                    painter.DrawPicture(command.Glyph, x, top + GlyphTop, slot, GlyphSize, opacity);
                }

                Color color = command.IsEnabled ? TouchSkin.DimTextColor : TouchSkin.OffTextColor;
                int width = command.Label.WidthFor(room);
                int labelLeft = column ? x + (slot / 2) - (width / 2) : x + ((slot - width) / 2);
                painter.DrawText(command.Label.For(room), Style.Small, color, labelLeft, labelTop);
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (_commands.Count == 0 || y < top || y >= top + (Style.IsColumn ? MeasuredHeight : BarHeight))
            {
                return NoItem;
            }

            Place(painter, top, out int left, out int slot);
            int index = x < left ? NoItem : (x - left) / slot;
            return index >= 0 && index < _commands.Count && _commands[index].IsEnabled ? index : NoItem;
        }

        public override void Tap(int item)
        {
            if (item >= 0 && item < _commands.Count && _commands[item].IsEnabled)
            {
                _commands[item].Click?.Invoke();
            }
        }

        /// <summary>Where the first command is across the canvas, and how wide each is: they share the width there is.</summary>
        private void Place(Painter painter, int top, out int left, out int slot)
        {
            int count = Math.Max(1, _commands.Count);
            if (Style.IsColumn)
            {
                slot = Math.Min(painter.WidthAt(top, MeasuredHeight) / count, MaxSlot);
                left = painter.CenterX - (slot * count / 2);
            }
            else
            {
                slot = painter.MaxWidth / count;
                left = painter.CenterX - (painter.MaxWidth / 2);
            }
        }
    }
}
