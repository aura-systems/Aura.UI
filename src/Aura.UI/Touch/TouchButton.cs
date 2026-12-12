// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A button for a finger: a frame of the touch skin, another one while it is pressed, and a
    /// Click called when the finger lifts on it. The kit's Button clicks when the press starts,
    /// which suits a mouse; a tap is a press and a release that both land on the component, so a
    /// finger that slides off cancels it. The other tappable components derive from
    /// this one, each with frames of its own.
    /// </summary>
    public class TouchButton : Button
    {
        private bool _held;

        /// <summary>A button as the skin draws buttons, with its text in the middle.</summary>
        public TouchButton(string? text, int x, int y, int width, int height)
            : this(text, x, y, width, height, "button.normal", "button.pressed")
        {
        }

        /// <summary>A tappable component with frames of its own.</summary>
        /// <param name="normalFrame">The frame of the skin drawn while the component is at rest, null for none.</param>
        /// <param name="pressedFrame">The frame of the skin drawn while the component is pressed, null for none.</param>
        protected TouchButton(string? text, int x, int y, int width, int height, string? normalFrame, string? pressedFrame)
            : base(text, x, y, width, height)
        {
            TextColor = TouchSkin.TextColor;
            SetFrames(normalFrame, pressedFrame);
        }

        /// <summary>The click of the kit comes with the press. A tap waits for the release, in Update.</summary>
        public override void HandleLeftClick()
        {
        }

        public override void Update()
        {
            PointerManager pointer = Gui.Pointer;
            bool inside = IsInside(pointer.X, pointer.Y);

            if (pointer.IsLeftPressOn(this))
            {
                _held = true;
            }
            else if (_held && !pointer.IsLeftButtonDown)
            {
                // A tap is the release seen on the component. A component hidden while it was held (Back
                // from a key) comes back with the button already up: that one is not a tap.
                _held = false;
                if (inside && pointer.IsLeftButtonReleased)
                {
                    OnTap();
                }
            }

            State next = _held && inside ? State.Pressed : State.Normal;
            if (next != State)
            {
                State = next;
                UpdateFrame();
                MarkDirty();
            }
        }

        /// <summary>The finger lifted on the component. Calls Click.</summary>
        protected virtual void OnTap()
        {
            Click?.Invoke();
        }

        /// <summary>
        /// Gives the component the frames of the skin it shows: one at rest, one while it is pressed,
        /// either of them null for nothing. They replace the three the kit's Button took from the
        /// kit's skin. A finger does not hover, so the kit's highlighted frame is the one at rest.
        /// </summary>
        protected void SetFrames(string? normalFrame, string? pressedFrame)
        {
            SetNormalFrame(FrameOrNone(normalFrame));
            SetHighlightedFrame(FrameOrNone(normalFrame));
            SetPressedFrame(FrameOrNone(pressedFrame));

            // The frame shown is the one of the state the component is in now.
            UpdateFrame();
            MarkDirty();
        }

        /// <summary>The frame of the state the component is in, over the whole component, and its text in the middle.</summary>
        public override void Draw()
        {
            Clear(Color.Transparent);
            DrawFrame(Frame, 0, 0, Width, Height);

            if (Text is not null)
            {
                int textX = (Width - Gui.Font.MeasureString(Text)) / 2;
                int textY = (Height - Gui.Font.Height) / 2;
                DrawString(Text, Gui.Font, TextColor, textX, textY);
            }
        }

        private static Frame? FrameOrNone(string? name)
        {
            return name is null ? null : TouchSkin.GetFrame(name);
        }
    }
}
