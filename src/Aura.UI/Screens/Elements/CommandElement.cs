// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Command of a CommandBar: the word under its picture, and whether it can be tapped.</summary>
    internal sealed class CommandElement : ScreenElement
    {
        private readonly Command _command;

        public override string Text
        {
            get => _command.Text;
            set => _command.Text = value;
        }

        public override bool IsEnabled
        {
            get => _command.IsEnabled;
            set => _command.IsEnabled = value;
        }

        public CommandElement(string id, Command command) : base(id, "Command")
        {
            _command = command;
        }
    }
}
