// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A Button of a layout: its text, and how far what it started is.</summary>
    internal sealed class ButtonElement : ComponentElement
    {
        private readonly TouchButton _button;

        public ButtonElement(string id, ScreenLayout layout, TouchButton button) : base(id, "Button", layout, button)
        {
            _button = button;
        }

        public override void SetText(string text)
        {
            _button.Text = text;
        }

        public override string GetText()
        {
            return _button.Text;
        }

        public override void SetProgress(int hundredths)
        {
            _button.Progress = hundredths;
        }
    }
}
