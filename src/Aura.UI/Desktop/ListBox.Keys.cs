/*
* PROJECT:          Aura Operating System Development
* CONTENT:          List box: the keys
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using Aura.UI.Components;
using Aura.UI.Input;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The keys of the list, while it is the component its owner gives them to.
    /// </summary>
    public partial class ListBox
    {
        /// <summary>
        /// The keys come to the box from now on, rather than to the text box that had them.
        /// </summary>
        public void Focus()
        {
            TextBox textBox = Gui.Pointer.FocusedComponent as TextBox;

            if (textBox != null)
            {
                textBox.SetSelected(false);
            }

            Gui.Pointer.FocusedComponent = this;
        }

        /// <summary>
        /// The owner of the box's window while the box has the keys (it was clicked or focused last,
        /// and its window is the focused one), else null.
        /// </summary>
        private IKeyOwner KeysOwner()
        {
            if (!ReferenceEquals(Gui.Pointer.FocusedComponent, this))
            {
                return null;
            }

            Component root = this;

            while (root.Parent != null)
            {
                root = root.Parent;
            }

            IKeyOwner owner = Gui.Windows.FocusedOwner;
            return owner != null && ReferenceEquals(owner.Root, root) ? owner : null;
        }

        /// <summary>
        /// Moves the selection with the keys typed: up and down a row, Home and End to the first and
        /// last rows, Page Up and Page Down a view. With no row selected, the first move selects the
        /// first row. Enter activates the selected row; the other keys go to the owner.
        /// </summary>
        private void ReadKeys(IKeyOwner owner)
        {
            KeyEvent key;

            // A key's handler may give the keys to another component, or open a window: the next keys
            // are theirs.
            while (ReferenceEquals(KeysOwner(), owner) && KeyboardInput.TryGetKey(out key))
            {
                // GEN3-GAP(null-deref): a null event would halt the kernel.
                if (key == null)
                {
                    continue;
                }

                if (key.Key == Key.Enter)
                {
                    Activate();
                    continue;
                }

                if (Items.Count == 0 || !IsMoveKey(key.Key))
                {
                    owner.HandleKey(key);
                    continue;
                }

                int page = Math.Max(1, VisibleRows - 1);
                int index = _selectedIndex;

                switch (key.Key)
                {
                    case Key.UpArrow:
                        index = index < 0 ? 0 : index - 1;
                        break;
                    case Key.DownArrow:
                        index = index < 0 ? 0 : index + 1;
                        break;
                    case Key.Home:
                        index = 0;
                        break;
                    case Key.End:
                        index = Items.Count - 1;
                        break;
                    case Key.PageUp:
                        index = index < 0 ? 0 : index - page;
                        break;
                    case Key.PageDown:
                        index = index < 0 ? 0 : index + page;
                        break;
                }

                index = Math.Max(0, Math.Min(index, Items.Count - 1));

                if (index != _selectedIndex)
                {
                    Select(index);
                }
            }
        }

        private static bool IsMoveKey(Key key)
        {
            switch (key)
            {
                case Key.UpArrow:
                case Key.DownArrow:
                case Key.Home:
                case Key.End:
                case Key.PageUp:
                case Key.PageDown:
                    return true;
            }

            return false;
        }
    }
}
