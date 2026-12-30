// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>
    /// A Page of a layout: showing it puts it in place of the page shown, and its text is the
    /// title the screen has while it is.
    /// </summary>
    internal sealed class PageElement : LayoutElement
    {
        private readonly ScreenLayout _layout;
        private readonly LayoutPage _page;

        public PageElement(string id, ScreenLayout layout, LayoutPage page) : base(id, "Page")
        {
            _layout = layout;
            _page = page;
        }

        public override void SetText(string text)
        {
            _layout.SetTitle(_page, text);
        }

        public override string GetText()
        {
            return _page.Title ?? _layout.Title;
        }

        /// <exception cref="LayoutException">The page was asked to hide: a screen with pages always shows one.</exception>
        public override void SetShown(bool shown)
        {
            if (!shown)
            {
                throw new LayoutException($"Page '{Id}' cannot be hidden: showing another page takes its place.");
            }

            _layout.ShowPage(_page);
        }

        public override void ScrollToTop()
        {
            _layout.ScrollToTop(_page);
        }
    }
}
