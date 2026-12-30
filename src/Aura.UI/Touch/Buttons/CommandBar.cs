// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>
    /// Commands side by side, each a picture of the skin over a word, and all the same width. A tap
    /// on a command runs it. On a phone they are a bar, for the bottom of a screen. A watch has no
    /// room for a bar that stays: they are round buttons, each with its word under it.
    /// </summary>
    public sealed partial class CommandBar : TouchComponent
    {
        /// <summary>The most commands a bar has room for.</summary>
        public const int MaxCommands = 5;

        /// <summary>How opaque the picture of a command that is not enabled is drawn, of 255.</summary>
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
        /// <param name="text">The word under the picture.</param>
        public Command Add(Frame glyph, string text)
        {
            Command command = new(this, glyph, text);
            _commands.Add(command);
            MarkDirty();
            return command;
        }

        public override void Measure(int width)
        {
            MeasuredHeight = !Style.IsWatch ? BarHeight : _commands.Count == 0 ? 0 : WatchHeight;
        }

        public override void Paint(Painter painter, int top)
        {
            if (!Style.IsWatch)
            {
                painter.DrawFrame(Theme.GetFrame("list"), 0, top, Width, BarHeight);
            }

            Place(painter, top, out int left, out int slot);
            for (int i = 0; i < _commands.Count; i++)
            {
                if (Style.IsWatch)
                {
                    PaintOnWatch(painter, i, left + (i * slot), top, slot);
                }
                else
                {
                    PaintOnPhone(painter, i, left + (i * slot), top, slot);
                }
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (_commands.Count == 0 || y < top || y >= top + (Style.IsWatch ? MeasuredHeight : BarHeight))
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

        /// <summary>How opaque the picture of a command is drawn.</summary>
        private static byte OpacityOf(Command command)
        {
            return command.IsEnabled ? byte.MaxValue : DisabledOpacity;
        }

        /// <summary>The color of the word of a command.</summary>
        private static Color ColorOf(Command command)
        {
            return command.IsEnabled ? Theme.Colors.DimText : Theme.Colors.OffText;
        }

        /// <summary>Where the first command is across the canvas, and how wide each is: they share the width there is.</summary>
        private void Place(Painter painter, int top, out int left, out int slot)
        {
            int count = Math.Max(1, _commands.Count);
            if (Style.IsWatch)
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
