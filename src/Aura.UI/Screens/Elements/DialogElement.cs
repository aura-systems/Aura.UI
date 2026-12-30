// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Dialog of a layout: what it says under its title, and whether it is open.</summary>
    internal sealed class DialogElement : ScreenElement
    {
        private readonly ScreenLayout _layout;
        private readonly Dialog _dialog;

        public override string Text
        {
            get => _dialog.Message;
            set => _dialog.Message = value;
        }

        public override bool Visible
        {
            get => ReferenceEquals(_layout.OpenDialog, _dialog);
            set
            {
                if (value)
                {
                    _layout.Open(_dialog);
                }
                else
                {
                    _layout.Close(_dialog);
                }
            }
        }

        public DialogElement(string id, ScreenLayout layout, Dialog dialog) : base(id, "Dialog")
        {
            _layout = layout;
            _dialog = dialog;
        }
    }
}
