// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Button of a layout: its text, and how far what it started is.</summary>
    internal sealed class ButtonElement : ComponentElement
    {
        private readonly Button _button;

        public override string Text
        {
            get => _button.Text;
            set => _button.Text = value;
        }

        public override int Progress
        {
            get => _button.Progress;
            set => _button.Progress = value;
        }

        public ButtonElement(string id, ScreenLayout layout, Button button) : base(id, "Button", layout, button)
        {
            _button = button;
        }
    }
}
