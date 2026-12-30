// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;

namespace Aura.UI.Screens
{
    /// <summary>
    /// An app's code asked an element of its screen for something it does not have: the text of a
    /// switch, the rows of a label. The mistake is the app's.
    /// </summary>
    public sealed class ScreenException : Exception
    {
        public ScreenException(string message) : base(message)
        {
        }
    }
}
