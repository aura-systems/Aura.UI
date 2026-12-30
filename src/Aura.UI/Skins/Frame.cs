using System;
using Aura.UI.Drawing;

namespace Aura.UI.Skins
{
    /// <summary>Frame that can be drawn by the GUI painter</summary>
    public class Frame
    {
        /// <summary>Defines a picture region drawn into a frame</summary>
        public struct Region
        {
            /// <summary>Identification string for the region</summary>
            /// <remarks>
            ///   Used to associate regions with specific behavior
            /// </remarks>
            public string Id;
            /// <summary>Texture the picture region is taken from</summary>
            public Cosmos.Kernel.System.Graphics.Bitmap Texture;
            /// <summary>Area within the texture containing the picture region</summary>
            public Bounds SourceRegion;

            public string HorizontalPlacement;
            public string VerticalPlacement;
        }

        /// <summary>Initializes a new frame</summary>
        /// <param name="regions">Regions needed to be drawn to render the frame</param>
        public Frame(Region[] regions)
        {
            Regions = regions;

            // The border sizes: the stretched regions fill the space between them.
            foreach (Region region in regions)
            {
                if (region.HorizontalPlacement == "left")
                {
                    LeftBorder = Math.Max(LeftBorder, region.SourceRegion.Width);
                }
                else if (region.HorizontalPlacement == "right")
                {
                    RightBorder = Math.Max(RightBorder, region.SourceRegion.Width);
                }

                if (region.VerticalPlacement == "top")
                {
                    TopBorder = Math.Max(TopBorder, region.SourceRegion.Height);
                }
                else if (region.VerticalPlacement == "bottom")
                {
                    BottomBorder = Math.Max(BottomBorder, region.SourceRegion.Height);
                }
            }
        }

        /// <summary>Regions that need to be drawn to render the frame</summary>
        public Region[] Regions;

        /// <summary>Width of the widest left-placed region (0 without)</summary>
        public int LeftBorder;
        /// <summary>Height of the tallest top-placed region (0 without)</summary>
        public int TopBorder;
        /// <summary>Width of the widest right-placed region (0 without)</summary>
        public int RightBorder;
        /// <summary>Height of the tallest bottom-placed region (0 without)</summary>
        public int BottomBorder;

        /// <summary>Width of a frame that is one picture (0 for a frame the skin left without one)</summary>
        public int PictureWidth => Regions.Length == 0 || Regions[0].SourceRegion == null ? 0 : Regions[0].SourceRegion.Width;

        /// <summary>Height of a frame that is one picture (0 for a frame the skin left without one)</summary>
        public int PictureHeight => Regions.Length == 0 || Regions[0].SourceRegion == null ? 0 : Regions[0].SourceRegion.Height;
    }
}
