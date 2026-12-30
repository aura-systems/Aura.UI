// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A TextField of a Dialog: the text it holds, and what it is typed with.</summary>
    internal sealed class TextFieldElement : ScreenElement
    {
        private readonly TextField _field;

        public override string Text
        {
            get => _field.Text;
            set => _field.Text = value;
        }

        public override string Hint
        {
            get => _field.Hint;
            set => _field.Hint = value;
        }

        public override FieldKeys Keys
        {
            get => _field.Keys;
            set => _field.Keys = value;
        }

        public TextFieldElement(string id, TextField field) : base(id, "TextField")
        {
            _field = field;
        }
    }
}
