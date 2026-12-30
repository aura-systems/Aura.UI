// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>
    /// A TextArea of a layout: the text of many lines it holds. It takes as long a text as a file has, which
    /// the storage puts in it and writes back without the text passing through the app.
    /// </summary>
    internal sealed class TextAreaElement : ComponentElement
    {
        private readonly TextArea _area;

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

        public override void SetText(string text)
        {
            _area.Text = text;
        }

        public override string GetText()
        {
            return _area.Text;
        }
    }
}
