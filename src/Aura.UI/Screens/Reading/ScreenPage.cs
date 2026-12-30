// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Layout;

namespace Aura.UI.Screens
{
    /// <summary>
    /// A page of a screen: elements that are shown together, in place of the ones of the page
    /// shown before. A screen with pages shows one at a time.
    /// </summary>
    internal sealed class ScreenPage
    {
        /// <summary>What places the page's elements on a phone, and shows or hides them all.</summary>
        public StackNode Node { get; }

        /// <summary>What the top of the screen says while the page is shown, null for the screen's own title.</summary>
        public string? Title { get; set; }

        /// <summary>On a watch, how far the page is scrolled.</summary>
        public int Scroll { get; set; }

        public ScreenPage(StackNode node, string? title)
        {
            Node = node;
            Title = title;
        }
    }
}
