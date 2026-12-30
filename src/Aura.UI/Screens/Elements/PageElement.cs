// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Screens
{
    /// <summary>
    /// A Page of a layout: showing it puts it in place of the page shown, and its text is the
    /// title the screen has while it is.
    /// </summary>
    internal sealed class PageElement : ScreenElement
    {
        private readonly ScreenLayout _layout;
        private readonly ScreenPage _page;

        public override string Text
        {
            get => _page.Title ?? _layout.Title;
            set => _layout.SetTitle(_page, value);
        }

        /// <exception cref="ScreenException">The page was asked to hide: a screen with pages always shows one.</exception>
        public override bool Visible
        {
            get => _layout.IsShown(_page);
            set
            {
                if (!value)
                {
                    throw new ScreenException($"Page '{Id}' cannot be hidden: showing another page takes its place.");
                }

                _layout.ShowPage(_page);
            }
        }

        public PageElement(string id, ScreenLayout layout, ScreenPage page) : base(id, "Page")
        {
            _layout = layout;
            _page = page;
        }

        public override void ScrollToTop()
        {
            _layout.ScrollToTop(_page);
        }
    }
}
