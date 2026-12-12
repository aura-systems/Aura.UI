// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A button that can show how far what it started is: while it has a progress, it is the
    /// skin's quiet button with the skin's button over the part that is done, from the left,
    /// and its text over both. It does not answer the finger then: what it started is under
    /// way. Without a progress it is a <see cref="TouchButton"/>.
    /// </summary>
    public sealed class ProgressButton : TouchButton
    {
        /// <summary>The progress of a button that shows none.</summary>
        public const int None = -1;

        /// <summary>The progress of what is done.</summary>
        public const int Whole = 100;

        private readonly Frame _track;
        private readonly Frame _done;
        private int _progress = None;

        /// <summary>
        /// How far what the button started is, in hundredths, or <see cref="None"/>. A value
        /// past either end is the end.
        /// </summary>
        public int Progress
        {
            get => _progress;
            set
            {
                int progress = value < 0 ? None : Math.Min(value, Whole);
                if (progress != _progress)
                {
                    _progress = progress;
                    MarkDirty();
                }
            }
        }

        public ProgressButton(string? text, int x, int y, int width, int height) : base(text, x, y, width, height)
        {
            _track = TouchSkin.GetFrame("button.quiet.normal");
            _done = TouchSkin.GetFrame("button.normal");
        }

        public override void Update()
        {
            // A button that shows a progress is not a button to tap.
            if (_progress == None)
            {
                base.Update();
            }
        }

        public override void Draw()
        {
            if (_progress == None)
            {
                base.Draw();
                return;
            }

            Clear(Color.Transparent);
            DrawFrame(_track, 0, 0, Width, Height);

            int done = Width * _progress / Whole;
            if (done > 0)
            {
                // The frame keeps its corners: the part done is never narrower than they are.
                DrawFrame(_done, 0, 0, Math.Max(done, _done.LeftBorder + _done.RightBorder), Height);
            }

            if (Text is not null)
            {
                int textX = (Width - Gui.Font.MeasureString(Text)) / 2;
                int textY = (Height - Gui.Font.Height) / 2;
                DrawString(Text, Gui.Font, TextColor, textX, textY);
            }
        }
    }
}
