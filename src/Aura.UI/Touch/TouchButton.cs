// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A button for a finger, whose <see cref="Click"/> is called when the finger lifts on it. The
    /// kit's Button clicks when the press starts, which suits a mouse. A quiet one does not ask for
    /// the eye: the second button of a dialog, beside the one that goes on.
    /// <para>
    /// It can show how far what it started is: while it has a <see cref="Progress"/>, it fills from
    /// its left as far as that is, and does not answer the finger.
    /// </para>
    /// <para>
    /// On a phone it has the size it is given. In a column it is in the middle, as wide as its text
    /// asks for. A component with frames of its own derives from it.
    /// </para>
    /// </summary>
    public class TouchButton : TouchComponent
    {
        /// <summary>The progress of a button that shows none.</summary>
        public const int NoProgress = -1;

        /// <summary>The progress of what is done.</summary>
        public const int Whole = 100;

        private const int ScreenHeight = 88;
        private const int ColumnHeight = 64;

        /// <summary>The space on each side of the text of a button, and the least of it for one that shares its row.</summary>
        private const int ScreenPadding = 24;
        private const int ColumnPadding = 28;
        private const int SharedPadding = 14;

        private const int MinColumnWidth = 200;

        private readonly FittedText _text;
        private readonly bool _quiet;

        /// <summary>The frames of a component that has its own, at rest and under the finger. Null for a button's.</summary>
        private readonly Frame? _normal;
        private readonly Frame? _pressed;
        private readonly bool _ownFrames;

        private bool _enabled = true;
        private int _progress = NoProgress;

        /// <summary>Called on a tap.</summary>
        public Action? Click { get; set; }

        /// <summary>What the button says, in its middle.</summary>
        public string Text
        {
            get => _text.Text;
            set
            {
                if (value != _text.Text)
                {
                    _text.Text = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>A button that is not enabled is dimmed and ignores the finger.</summary>
        public bool IsEnabled
        {
            get => _enabled;
            set
            {
                if (value != _enabled)
                {
                    _enabled = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>
        /// How far what the button started is, in hundredths, or <see cref="NoProgress"/>. A value
        /// past either end is the end.
        /// </summary>
        public int Progress
        {
            get => _progress;
            set
            {
                int progress = value < 0 ? NoProgress : Math.Min(value, Whole);
                if (progress != _progress)
                {
                    _progress = progress;
                    MarkDirty();
                }
            }
        }

        /// <summary>The height of a button.</summary>
        internal static int ButtonHeight => Style.IsColumn ? ColumnHeight : ScreenHeight;

        /// <summary>The least width the button has in a row of them.</summary>
        internal int SharedWidth => _text.FullWidth + (SharedPadding * 2);

        internal override int GapAbove => 16;

        /// <summary>A button as wide as its text, until it is given another size.</summary>
        public TouchButton(string text, bool isQuiet = false)
            : this(text, 0, 0, Style.Body.MeasureString(text) + (ScreenPadding * 2), ButtonHeight, isQuiet)
        {
        }

        /// <summary>A button of that size.</summary>
        public TouchButton(string text, int x, int y, int width, int height, bool isQuiet = false) : base(x, y, width, height)
        {
            _text = new FittedText(text, Style.Body);
            _quiet = isQuiet;
        }

        /// <summary>A tappable component with frames of its own.</summary>
        /// <param name="normalFrame">The frame of the skin drawn while the component is at rest, null for none.</param>
        /// <param name="pressedFrame">The frame of the skin drawn while the component is pressed, null for none.</param>
        protected TouchButton(string text, int x, int y, int width, int height, string? normalFrame, string? pressedFrame) : this(text, x, y, width, height)
        {
            _ownFrames = true;
            _normal = normalFrame is null ? null : TouchSkin.GetFrame(normalFrame);
            _pressed = pressedFrame is null ? null : TouchSkin.GetFrame(pressedFrame);
        }

        /// <summary>The frame a component that has its own shows now.</summary>
        protected Frame? OwnFrame => PressedItem == NoItem ? _normal : _pressed;

        public override void Paint(Painter painter, int top)
        {
            int width = WidthOn(painter, top);
            PaintAt(painter, painter.CenterX - (width / 2), top, width, Style.IsColumn ? ColumnPadding : SharedPadding);
        }

        /// <summary>Paints the button in its share of a row.</summary>
        internal void PaintShared(Painter painter, int x, int top, int width)
        {
            PaintAt(painter, x, top, width, SharedPadding);
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            int width = WidthOn(painter, top);
            int left = painter.CenterX - (width / 2);
            return y >= top && y < top + Height && x >= left && x < left + width && TakesTap ? 0 : NoItem;
        }

        public override void Tap(int item)
        {
            Click?.Invoke();
        }

        /// <summary>Whether a tap does something: the button can be used, and nothing that it started goes on.</summary>
        internal bool TakesTap => _enabled && _progress == NoProgress;

        /// <summary>Paints what is behind the text of a button: a frame of the skin on a phone, a round-ended shape in a column.</summary>
        internal static void PaintShape(Painter painter, int x, int top, int width, int height, bool quiet, bool pressed)
        {
            if (Style.IsColumn)
            {
                TouchPalette palette = TouchSkin.Palette;
                Accent accent = TouchSkin.Accent;
                Color fill = quiet ? (pressed ? palette.SurfacePressed : palette.Surface) : pressed ? accent.PressedColor : accent.Color;
                painter.FillRounded(x, top, width, height, height / 2, fill);
                return;
            }

            painter.DrawFrame(TouchSkin.GetFrame(quiet ? (pressed ? "button.quiet.pressed" : "button.quiet.normal") : pressed ? "button.pressed" : "button.normal"), x, top, width, height);
        }

        private void PaintAt(Painter painter, int x, int top, int width, int padding)
        {
            bool pressed = PressedItem != NoItem;
            if (_ownFrames)
            {
                painter.DrawFrame(OwnFrame, x, top, width, Height);
            }
            else if (_progress == NoProgress)
            {
                PaintShape(painter, x, top, width, Height, _quiet || !_enabled, pressed);
            }
            else
            {
                PaintShape(painter, x, top, width, Height, true, false);
                PaintDone(painter, x, top, width);
            }

            int room = width - (padding * 2);
            painter.DrawText(_text.For(room), Style.Body, _enabled ? TouchSkin.TextColor : TouchSkin.OffTextColor, x + ((width - _text.WidthFor(room)) / 2), top + ((Height - Style.Body.Height) / 2));
        }

        /// <summary>The part of what the button started that is done, never narrower than its two round ends.</summary>
        private void PaintDone(Painter painter, int x, int top, int width)
        {
            int done = width * _progress / Whole;
            if (Style.IsColumn)
            {
                PaintShape(painter, x, top, Math.Max(Height, done), Height, false, false);
            }
            else if (done > 0)
            {
                Frame frame = TouchSkin.GetFrame("button.normal");
                PaintShape(painter, x, top, Math.Max(done, frame.LeftBorder + frame.RightBorder), Height, false, false);
            }
        }

        private int WidthOn(Painter painter, int top)
        {
            int room = painter.WidthAt(top, Height);
            return Style.IsColumn ? Math.Min(room, Math.Max(MinColumnWidth, _text.FullWidth + (ColumnPadding * 2))) : room;
        }
    }
}
