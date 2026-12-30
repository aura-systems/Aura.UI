// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A Dialog of a layout: what it says under its title, and whether it is open.</summary>
    internal sealed class DialogElement : LayoutElement
    {
        private readonly ScreenLayout _layout;
        private readonly Dialog _dialog;

        public DialogElement(string id, ScreenLayout layout, Dialog dialog) : base(id, "Dialog")
        {
            _layout = layout;
            _dialog = dialog;
        }

        public override void SetText(string text)
        {
            _dialog.Message = text;
        }

        public override string GetText()
        {
            return _dialog.Message;
        }

        public override void SetShown(bool shown)
        {
            if (shown)
            {
                _layout.Open(_dialog);
            }
            else
            {
                _layout.Close(_dialog);
            }
        }
    }
}
