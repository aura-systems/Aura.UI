// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A bar of commands, for the bottom of a screen: each a glyph of the touch skin over a
    /// word, and all the same width. A tap on a command runs it. A command that is not enabled is
    /// dimmed and ignores the finger.
    /// </summary>
    public sealed class CommandBar : Component
    {
        public const int BarHeight = 108;

        /// <summary>The most commands a bar has room for.</summary>
        public const int MaxCommands = 5;

        private const int GlyphSize = 40;
        private const int GlyphTop = 14;
        private const int LabelTop = 62;

        /// <summary>Space between the edge of a command and what lights up under the finger.</summary>
        private const int PressedInset = 6;

        /// <summary>How opaque the glyph of a command that is not enabled is drawn, of 255.</summary>
        private const byte DisabledOpacity = 80;

        private readonly List<Command> _commands = [];
        private readonly Frame _pressed;

        /// <summary>The command the finger went down on and still holds, -1 for none.</summary>
        private int _held = -1;

        /// <summary>How many commands the bar has.</summary>
        public int Count => _commands.Count;

        public CommandBar(int x, int y, int width) : base(x, y, width, BarHeight)
        {
            SetNormalFrame(TouchSkin.GetFrame("list"));
            _pressed = TouchSkin.GetFrame("list.selection");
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

        /// <summary>A tap is a press and a release on the same command, as on a button.</summary>
        public override void Update()
        {
            PointerManager pointer = Gui.Pointer;
            int command = CommandAt(pointer.X, pointer.Y);

            if (pointer.IsLeftPressOn(this))
            {
                Hold(command >= 0 && _commands[command].IsEnabled ? command : -1);
            }
            else if (_held >= 0 && !pointer.IsLeftButtonDown)
            {
                int held = _held;
                Hold(-1);

                // A bar hidden while a command was held comes back with the button already up:
                // that one is not a tap.
                if (command == held && pointer.IsLeftButtonReleased && _commands[held].IsEnabled)
                {
                    _commands[held].Click?.Invoke();
                }
            }
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            DrawFrame(Frame, 0, 0, Width, Height);
            if (_commands.Count == 0)
            {
                return;
            }

            int slot = Width / _commands.Count;
            for (int i = 0; i < _commands.Count; i++)
            {
                Command command = _commands[i];
                int left = i * slot;
                if (i == _held)
                {
                    DrawFrame(_pressed, left + PressedInset, PressedInset, slot - (PressedInset * 2), Height - (PressedInset * 2));
                }

                if (command.IsEnabled)
                {
                    // The skin places a glyph in the middle of the rectangle it is given.
                    DrawFrame(command.Glyph, left, GlyphTop, slot, GlyphSize);
                }
                else
                {
                    DrawFaded(command.Glyph, left, GlyphTop, slot, GlyphSize);
                }

                Color color = command.IsEnabled ? TouchSkin.DimTextColor : TouchSkin.OffTextColor;
                DrawString(command.Text, Gui.Font, color, left + ((slot - Gui.Font.MeasureString(command.Text)) / 2), LabelTop);
            }
        }

        /// <summary>
        /// Draws a glyph, a frame that is one picture, in the middle of a rectangle, at its own
        /// size and faded: what a command that is not enabled shows of it.
        /// </summary>
        private void DrawFaded(Frame glyph, int x, int y, int width, int height)
        {
            if (glyph.Regions.Length == 0)
            {
                return;
            }

            Frame.Region region = glyph.Regions[0];
            Rectangle source = region.SourceRegion;
            if (region.Texture is null || source is null)
            {
                return;
            }

            System.Drawing.Rectangle destination = new(x + ((width - source.Width) / 2), y + ((height - source.Height) / 2), source.Width, source.Height);
            GetBuffer().DrawImage(region.Texture, destination, new System.Drawing.Rectangle(source.Left, source.Top, source.Width, source.Height), DisabledOpacity);
        }

        private void Hold(int command)
        {
            if (command != _held)
            {
                _held = command;
                MarkDirty();
            }
        }

        /// <summary>The command under a point of the panel, -1 when the point is off the bar.</summary>
        private int CommandAt(int panelX, int panelY)
        {
            if (_commands.Count == 0 || !IsInside(panelX, panelY))
            {
                return -1;
            }

            int command = (panelX - AbsoluteX) / (Width / _commands.Count);
            return command >= 0 && command < _commands.Count ? command : -1;
        }
    }
}
