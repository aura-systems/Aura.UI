// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>
    /// A TextArea of a layout: the text of many lines it holds, as long as a file's. A system's storage puts
    /// it there and writes it back without the text passing through the app.
    /// </summary>
    internal sealed class TextAreaElement : ComponentElement
    {
        private readonly TextArea _area;

        public override string Text
        {
            get => _area.Text;
            set => _area.Text = value;
        }

        public override bool HoldsFileText => true;

        public override string FileText
        {
            get => _area.FileText;
            set => _area.FileText = value;
        }

        public TextAreaElement(string id, ScreenLayout layout, TextArea area) : base(id, "TextArea", layout, area)
        {
            _area = area;
        }
    }
}
