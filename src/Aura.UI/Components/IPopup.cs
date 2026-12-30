// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Components
{
    /// <summary>
    /// A menu that opens over every component, one at a time: the window manager keeps the one that
    /// is open (WindowManager.ContextMenu) and draws it last. The desktop's ContextMenu is one.
    /// </summary>
    public interface IPopup
    {
        bool Opened { get; }

        /// <summary>
        /// Opens the menu at that place of the screen, or beside it where the screen ends.
        /// </summary>
        void OpenAt(int x, int y);

        void Close();

        /// <summary>
        /// A click while the menu is open: it closes, and the entry at that place, if there is one, is run.
        /// </summary>
        void TakeClick(int x, int y);

        /// <summary>
        /// Draws the menu on the screen, at its place.
        /// </summary>
        void DrawOn(Canvas screen);
    }
}
