/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Skin of the components
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using System.Collections.Generic;

namespace Aura.UI.Skins
{
    /// <summary>
    /// A skin: the frames the components are drawn with, by name. The kit embeds one, Suave, for the
    /// desktop's components (Gui.Skin). A host reads its own from wherever it keeps it: the touch
    /// components have none but the one the host gives them (Theme.Use).
    /// </summary>
    public class Skin
    {
        /// <summary>
        /// The name of the skin the library embeds.
        /// </summary>
        public const string DefaultName = "Suave";

        private readonly Dictionary<string, Frame> _frames;

        /// <summary>
        /// The name of the skin's bitmap ("SuaveSheet").
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Reads a skin.
        /// </summary>
        /// <param name="xml">The skin's XML, without a byte order mark.</param>
        /// <param name="readBitmap">
        /// Gives the bytes of a bitmap of the skin (a BMP file) from the contentPath its XML names.
        /// </param>
        public Skin(string xml, Func<string, byte[]> readBitmap)
        {
            SkinReader reader = new SkinReader(xml, readBitmap);
            _frames = reader.Frames;
            Name = reader.Name;
        }

        /// <summary>
        /// Reads the skin the library embeds.
        /// </summary>
        public static Skin LoadDefault()
        {
            return new Skin(
                EmbeddedResources.ReadText("Themes/" + DefaultName + ".skin.xml"),
                contentPath => EmbeddedResources.Read("Themes/" + contentPath + ".bmp"));
        }

        /// <summary>
        /// The frame of that name ("button.normal").
        /// </summary>
        /// <exception cref="KeyNotFoundException">The skin has none.</exception>
        public Frame GetFrame(string name)
        {
            return _frames[name];
        }
    }
}
