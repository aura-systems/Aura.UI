/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Context menu
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System.Collections.Generic;
using Aura.UI.Components;
using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The menu a right click on a component opens over every window (Component.ContextMenu), and the
    /// list of a DropDown. Its entries are added with AddEntry, top to bottom.
    /// </summary>
    public class ContextMenu : Window, IPopup
    {
        public List<ContextMenuEntry> Entries;

        private bool _opened = false;

        /// <summary>
        /// Whether the menu is shown, with its entries.
        /// </summary>
        public bool Opened
        {
            get
            {
                return _opened;
            }
            set
            {
                Visible = value;
                _opened = value;

                foreach (var entry in Entries)
                {
                    entry.Visible = value;
                }
            }
        }

        public ContextMenu(int x, int y, int width, int height) : base(x, y, width, height)
        {
            Frame = Gui.Skin.GetFrame("window.borderless");
            Visible = false;
            HasBorders = false;
            Entries = new List<ContextMenuEntry>();
        }

        public void AddEntry(ContextMenuEntry entry)
        {
            AddChild(entry);
            Entries.Add(entry);
        }

        /// <summary>
        /// Opens the menu under that place and on its right, or over it and on its left where the
        /// screen has no room.
        /// </summary>
        public void OpenAt(int x, int y)
        {
            Y = y + Height >= Gui.ScreenHeight ? y - Height : y;
            X = x + Width >= Gui.ScreenWidth ? x - Width : x;
            Show();
        }

        /// <summary>
        /// Opens the menu where it is.
        /// </summary>
        public void Show()
        {
            Opened = true;
            Gui.Windows.ContextMenu = this;
            Gui.Windows.BringToFront(this);
        }

        /// <summary>
        /// Closes the menu. Nothing when it is not open.
        /// </summary>
        public void CloseMenu()
        {
            if (!Opened)
            {
                return;
            }

            Opened = false;

            if (Gui.Windows.ContextMenu == this)
            {
                Gui.Windows.ContextMenu = null;
            }
        }

        void IPopup.Close()
        {
            CloseMenu();
        }

        public void TakeClick(int x, int y)
        {
            CloseMenu();

            foreach (var entry in Entries)
            {
                if (entry.IsInside(x, y))
                {
                    // GEN3-GAP(null-deref): invoking a null delegate halts the kernel.
                    if (entry.Click != null)
                    {
                        entry.Click();
                    }

                    return;
                }
            }
        }

        public void DrawOn(Canvas screen)
        {
            Update();
            Draw();
            screen.DrawCanvas(GetBuffer(), X, Y);
        }

        public override void Update()
        {
            foreach (var entry in Entries)
            {
                entry.Update();
            }
        }

        public override void Draw()
        {
            base.Draw();

            int currentY = 0;

            foreach (var entry in Entries)
            {
                entry.Y = currentY;
                currentY += entry.Height;
                entry.Draw(this);
            }
        }
    }
}
