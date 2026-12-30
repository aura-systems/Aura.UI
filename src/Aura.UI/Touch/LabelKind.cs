// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch
{
    /// <summary>What a <see cref="TouchLabel"/> is for, which says how it is written.</summary>
    public enum LabelKind
    {
        /// <summary>A text of the screen.</summary>
        Body,

        /// <summary>A text that says less, in a dimmer color.</summary>
        Dim,

        /// <summary>A time that is looked at, in large digits on one line.</summary>
        Large,

        /// <summary>What a dialog says under its title.</summary>
        Message
    }
}
