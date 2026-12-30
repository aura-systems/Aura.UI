// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A color the touch components can take as their accent: the color of the buttons, the
    /// switches, the pictures of the lists. A touch skin is drawn in the first accent of
    /// <see cref="Palette"/>, and <see cref="TouchSkin.UseAccent"/> paints it in another.
    /// </summary>
    public sealed class Accent
    {
        /// <summary>
        /// The accents there are, in the order a picker shows them. A color's pressed one is 40% of
        /// the way to white, but for the first, whose two colors are the ones a skin is drawn in.
        /// </summary>
        public static readonly Accent[] Palette =
        [
            new("Blue", 0x2F8FE8, 0x7CC4FF),
            new("Teal", 0x1E9FA8, 0x78C5CB),
            new("Green", 0x2EA87E, 0x82CBB2),
            new("Lime", 0x6FA83A, 0xA9CB89),
            new("Amber", 0xD9A21B, 0xE8C776),
            new("Orange", 0xD97A2B, 0xE8AF80),
            new("Red", 0xD25252, 0xE49797),
            new("Pink", 0xD6559A, 0xE699C2),
            new("Purple", 0x8A5CD6, 0xB99DE6),
            new("Slate", 0x5B6B8A, 0x9DA6B9)
        ];

        /// <summary>The accent's name, as a picker and a settings file give it.</summary>
        public string Name { get; }

        /// <summary>Its red, green and blue, a byte each: 0xRRGGBB.</summary>
        public int Rgb { get; }

        /// <summary>The color it lights up to under the finger, as 0xRRGGBB.</summary>
        public int PressedRgb { get; }

        /// <summary>The accent as a color to draw with.</summary>
        public Color Color { get; }

        /// <summary>The color it lights up to, as a color to draw with.</summary>
        public Color PressedColor { get; }

        private Accent(string name, int rgb, int pressedRgb)
        {
            Name = name;
            Rgb = rgb;
            PressedRgb = pressedRgb;
            Color = ToColor(rgb);
            PressedColor = ToColor(pressedRgb);
        }

        /// <summary>The place of the accent with that name in <see cref="Palette"/>, without regard to case; -1 for none.</summary>
        public static int Find(string name)
        {
            for (int i = 0; i < Palette.Length; i++)
            {
                if (string.Equals(Palette[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The color of a 0xRRGGBB, opaque.</summary>
        internal static Color ToColor(int rgb)
        {
            return Color.FromArgb(0xFF, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }
}
