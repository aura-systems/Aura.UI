// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

using System.Collections.Generic;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Skins
{
    /// <summary>
    /// The icons of the kit, by name ("16-close.bmp", "00-cursor.bmp"). A host adds
    /// its own with Add.
    /// </summary>
    public class IconSet
    {
        private static readonly string[] s_defaultIcons =
        {
            "16-close.bmp",
            "16-minimize.bmp",
            "16-program.bmp",
            "00-cursor.bmp",
            "00-grab.bmp",
            "00-resize-horizontal.bmp",
            "00-resize-vertical.bmp",
        };

        private readonly Dictionary<string, Bitmap> _icons = new Dictionary<string, Bitmap>();

        /// <summary>
        /// The icons the components themselves draw.
        /// </summary>
        public static IconSet LoadDefault()
        {
            IconSet icons = new IconSet();

            foreach (string name in s_defaultIcons)
            {
                icons.Add(name, new Bitmap(EmbeddedResources.Read("Icons/" + name)));
            }

            return icons;
        }

        /// <summary>
        /// Adds an icon, or replaces the one of that name.
        /// </summary>
        public void Add(string name, Bitmap icon)
        {
            _icons[name] = icon;
        }

        /// <summary>
        /// The icon of that name.
        /// </summary>
        /// <exception cref="KeyNotFoundException">No icon has that name.</exception>
        public Bitmap Get(string key)
        {
            Bitmap bitmap;

            if (key != null && _icons.TryGetValue(key, out bitmap))
            {
                return bitmap;
            }

            throw new KeyNotFoundException(key + " not found");
        }

        /// <summary>
        /// The icon of that name, false when there is none.
        /// </summary>
        public bool TryGet(string key, out Bitmap icon)
        {
            icon = null;
            return key != null && _icons.TryGetValue(key, out icon);
        }
    }
}
