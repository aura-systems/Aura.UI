// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

using System;
using System.Collections.Generic;
using Aura.UI.Drawing;
using Aura.UI.Xml;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Skins
{
    /// <summary>
    /// Reads a skin's XML: the bitmaps it names, and the frames cut from them, by name.
    /// </summary>
    internal sealed class SkinReader
    {
        /// <summary>
        /// What the name of a frame the kit draws starts with: a skin's others are not read.
        /// </summary>
        private static readonly string[] s_kinds = { "window", "button", "slider", "rail", "cursor", "check", "input", "list" };

        private readonly Dictionary<string, Bitmap> _bitmaps = new Dictionary<string, Bitmap>();

        public Dictionary<string, Frame> Frames { get; } = new Dictionary<string, Frame>();

        /// <summary>
        /// The contentPath of the last bitmap the skin names ("SuaveSheet"), null for a skin that names none.
        /// </summary>
        public string Name { get; private set; }

        /// <param name="xml">The skin's XML, without a byte order mark.</param>
        /// <param name="readBitmap">
        /// Gives the bytes of a bitmap (a BMP file) from its contentPath. One it throws for is
        /// skipped, and nothing is drawn of the frames cut from it.
        /// </param>
        public SkinReader(string xml, Func<string, byte[]> readBitmap)
        {
            NanoXMLNode skin = new NanoXMLDocument(xml).RootNode;

            foreach (NanoXMLNode part in skin.SubNodes)
            {
                if (part.Name == "resources")
                {
                    ReadBitmaps(part, readBitmap);
                }
            }

            foreach (NanoXMLNode part in skin.SubNodes)
            {
                if (part.Name == "frames")
                {
                    ReadFrames(part);
                }
            }
        }

        private void ReadBitmaps(NanoXMLNode resources, Func<string, byte[]> readBitmap)
        {
            foreach (NanoXMLNode node in resources.SubNodes)
            {
                if (node.Name != "bitmap")
                {
                    continue;
                }

                string name = Value(node, "name");
                Name = Value(node, "contentPath");

                if (name == null)
                {
                    continue;
                }

                try
                {
                    _bitmaps.Add(name, new Bitmap(readBitmap(Name)));
                }
                catch (Exception)
                {
                    // The regions cut from it have no texture, and are not drawn.
                }
            }
        }

        private void ReadFrames(NanoXMLNode frames)
        {
            foreach (NanoXMLNode node in frames.SubNodes)
            {
                string name = node.Name == "frame" ? Value(node, "name") : null;

                if (name != null && IsDrawn(name))
                {
                    Frames.Add(name, new Frame(ReadRegions(node)));
                }
            }
        }

        private Frame.Region[] ReadRegions(NanoXMLNode frame)
        {
            var regions = new List<Frame.Region>();

            foreach (NanoXMLNode node in frame.SubNodes)
            {
                if (node.Name != "region")
                {
                    continue;
                }

                int left = int.Parse(Value(node, "x"));
                int top = int.Parse(Value(node, "y"));
                Bitmap texture;
                _bitmaps.TryGetValue(Value(node, "source"), out texture);

                regions.Add(new Frame.Region
                {
                    // The id is optional (the cursor frame's region has none).
                    Id = Value(node, "id"),
                    Texture = texture,
                    HorizontalPlacement = Value(node, "hplacement"),
                    VerticalPlacement = Value(node, "vplacement"),
                    SourceRegion = new Bounds(top, left, top + int.Parse(Value(node, "h")), left + int.Parse(Value(node, "w")))
                });
            }

            return regions.ToArray();
        }

        private static bool IsDrawn(string name)
        {
            foreach (string kind in s_kinds)
            {
                if (name.StartsWith(kind))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The value of an attribute, null when the node does not have it.
        /// </summary>
        private static string Value(NanoXMLNode node, string name)
        {
            // GEN3-GAP(null-deref): GetAttribute returns null for a missing attribute; dereferencing it
            // is a fatal #PF on gen3 (gen2 silently read low memory).
            NanoXMLAttribute attribute = node.GetAttribute(name);
            return attribute == null ? null : attribute.Value;
        }
    }
}
