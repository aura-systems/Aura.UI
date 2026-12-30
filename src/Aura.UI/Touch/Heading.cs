// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The title of a dialog, and the top of a column: the time, for a panel that has no status
    /// bar, and under it what the screen is.
    /// </summary>
    internal sealed class Heading : TouchComponent
    {
        private const int LineGap = 2;

        private readonly FittedText _title = new(string.Empty, Style.Body);
        private string? _time;

        /// <summary>The time, as text ("09:41"), null for a heading that has none.</summary>
        public string? Time
        {
            get => _time;
            set
            {
                if (value != _time)
                {
                    _time = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>What the screen or the dialog is. Empty for nothing.</summary>
        public string Title
        {
            get => _title.Text;
            set => _title.Text = value;
        }

        public Heading() : base(0, 0, 0, 0)
        {
        }

        public override void Measure(int width)
        {
            int height = _time is null ? 0 : Style.Small.Height;
            if (Title.Length > 0)
            {
                height += Style.Body.Height + (_time is null ? 0 : LineGap);
            }

            MeasuredHeight = height;
        }

        public override void Paint(Painter painter, int top)
        {
            Font small = Style.Small;
            Font body = Style.Body;
            int y = top;
            if (_time is not null)
            {
                painter.DrawText(_time, small, painter.IsLit ? TouchSkin.TextColor : TouchSkin.DimTextColor, painter.CenterX - (small.MeasureString(_time) / 2), y);
                y += small.Height + LineGap;
            }

            if (Title.Length == 0)
            {
                return;
            }

            int room = painter.WidthAt(y, body.Height);
            if (Style.IsColumn)
            {
                painter.DrawText(_title.For(room), body, painter.IsLit ? TouchSkin.TextColor : TouchSkin.Accent.PressedColor, painter.CenterX - (_title.WidthFor(room) / 2), y);
            }
            else
            {
                painter.DrawText(_title.For(room), body, TouchSkin.TextColor, painter.CenterX - (room / 2), y);
            }
        }
    }
}
