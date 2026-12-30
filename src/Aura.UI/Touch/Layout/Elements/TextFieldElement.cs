// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A TextField of a Dialog: the text it holds, and what it is typed with.</summary>
    internal sealed class TextFieldElement : LayoutElement
    {
        private readonly TextField _field;

        public override FieldKeys Keys
        {
            get => _field.Keys;
            set => _field.Keys = value;
        }

        public override string Hint
        {
            get => _field.Hint;
            set => _field.Hint = value;
        }

        public TextFieldElement(string id, TextField field) : base(id, "TextField")
        {
            _field = field;
        }

        public override void SetText(string text)
        {
            _field.Text = text;
        }

        public override string GetText()
        {
            return _field.Text;
        }
    }
}
