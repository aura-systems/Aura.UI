/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Entry of a context menu
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

namespace Aura.UI.Desktop
{
    /// <summary>
    /// An entry of a ContextMenu: a click runs its Click and closes the menu.
    /// </summary>
    public class ContextMenuEntry : Button
    {
        public const int ConstHeight = 16 + 4;

        private readonly ContextMenu _menu;

        public ContextMenuEntry(string text, int width, ContextMenu menu) : base(text, 0, 0, width, ConstHeight)
        {
            TextAlignStyle = TextAlign.Left;
            _menu = menu;
            Visible = false;
        }

        public override void HandleLeftClick()
        {
            base.HandleLeftClick();
            _menu.Opened = false;
        }
    }
}
