// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Touch
{
    /// <summary>
    /// What the touch components look like: the frames of a skin, the colors that are in no frame,
    /// the accent, and the style, a phone's or a watch's. The kit has no touch skin of its own: the
    /// host gives one with <see cref="Use"/>, once, before it creates a touch component.
    /// <para>
    /// The frames a touch skin has, each component asking for its own:
    /// "button.normal", "button.pressed", "button.quiet.normal" and "button.quiet.pressed"
    /// (Button, ButtonRow, Dialog), "list", "list.selection", "list.separator" and "list.arrow"
    /// (Card, ListBox, CommandBar), "list.mask", "check.mark.off", "check.mark.on" and
    /// "rail.vertical.thumb" (ListBox, TextArea), "check.off.normal", "check.off.depressed",
    /// "check.on.normal" and "check.on.depressed" (Card), "check.swatch.mask", "check.swatch.on" and
    /// "check.swatch.pressed" (Swatches), "window.dialog" (Dialog), "input.normal" and
    /// "cursor.caret" (TextField, and "input.idle" and "input.selection" once one rests on a
    /// screen), "window.bar", "button.key.normal", "button.key.pressed", "button.key.quiet",
    /// "button.key.shift", "button.key.shift.on", "button.key.backspace" and "button.key.enter"
    /// (Keyboard), and the pictures <see cref="SkinPictures"/> names. A component asked for a
    /// frame the skin does not have throws.
    /// </para>
    /// <para>
    /// On a watch (<see cref="Touch.Style.IsWatch"/>) the components take the pictures of the skin (the
    /// icons, the switch, the marks, the arrow) and draw the shapes around them in code, in the
    /// <see cref="Colors"/> and the <see cref="Accent"/>.
    /// </para>
    /// </summary>
    public static class Theme
    {
        private static Skin? s_skin;
        private static Style? s_style;

        /// <summary>Reads the picture of the accent's shares, null for a skin that has none.</summary>
        private static Func<Image>? s_readShares;

        /// <summary>Paints the sheet in another accent, once the skin took one.</summary>
        private static AccentPainter? s_painter;

        /// <summary>The colors that are in no frame of the skin.</summary>
        public static ThemeColors Colors { get; private set; } = new();

        /// <summary>How the components are arranged and how they answer the finger.</summary>
        /// <exception cref="InvalidOperationException">The host gave no skin yet.</exception>
        public static Style Style => s_style ?? throw NoSkin();

        /// <summary>The accent the skin is painted in.</summary>
        public static Accent Accent { get; private set; } = Accent.Palette[0];

        /// <summary>Gives the touch components their look. They can be created once it has returned.</summary>
        /// <param name="skin">The skin, read from the host's own files.</param>
        /// <param name="colors">The colors that are in no frame of the skin.</param>
        /// <param name="style">How the components are arranged and how they answer the finger.</param>
        /// <param name="readShares">
        /// Reads the picture that says how much of each pixel of the skin's sheet is the accent, the
        /// first time the skin takes another accent than the one it is drawn in. Null for a skin
        /// that keeps its own.
        /// </param>
        public static void Use(Skin skin, ThemeColors colors, Style style, Func<Image>? readShares = null)
        {
            ArgumentNullException.ThrowIfNull(skin);
            ArgumentNullException.ThrowIfNull(colors);
            ArgumentNullException.ThrowIfNull(style);

            s_skin = skin;
            Colors = colors;
            s_style = style;
            s_readShares = readShares;
            s_painter = null;
            Accent = Accent.Palette[0];
        }

        /// <summary>A frame of the skin, by the name the skin's XML gives it ("button.normal").</summary>
        /// <exception cref="InvalidOperationException">The host gave no skin yet.</exception>
        /// <exception cref="KeyNotFoundException">The skin has no frame of that name.</exception>
        public static Frame GetFrame(string name)
        {
            Skin skin = s_skin ?? throw NoSkin();
            return skin.GetFrame(name);
        }

        /// <summary>
        /// Paints the skin in an accent, and has what is drawn in code take it. A component shows the
        /// accent the next time it is drawn.
        /// </summary>
        /// <exception cref="InvalidOperationException">The skin has no picture of the accent's shares, or no sheet: it keeps the accent it had.</exception>
        /// <exception cref="ArgumentException">The picture is not of the sheet's size: the skin keeps the accent it had.</exception>
        public static void UseAccent(Accent accent)
        {
            ArgumentNullException.ThrowIfNull(accent);

            if (s_painter is null && !ReferenceEquals(accent, Accent.Palette[0]))
            {
                // Every frame is a region of the one sheet.
                Frame.Region[] regions = GetFrame("button.normal").Regions;
                Image sheet = (regions.Length == 0 ? null : regions[0].Texture) ?? throw new InvalidOperationException("the skin has no sheet.");
                Func<Image> readShares = s_readShares ?? throw new InvalidOperationException("the skin has no picture of its accent.");
                s_painter = new AccentPainter(sheet, readShares());
            }

            s_painter?.Paint(accent);
            Accent = accent;
        }

        private static InvalidOperationException NoSkin()
        {
            return new InvalidOperationException("The touch components have no skin: Theme.Use gives them one.");
        }
    }
}
