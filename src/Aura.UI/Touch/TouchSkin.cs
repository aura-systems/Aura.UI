// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skin;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Touch
{
    /// <summary>
    /// What the touch components are drawn with: the frames they ask for by name, the colors that
    /// are in no frame, their style and their accent. The kit has no touch skin of its own. The
    /// host loads one in the kit's skin format (<see cref="ThemeManager.Load"/>) and hands it over
    /// with <see cref="Use"/>, once, before it creates a touch component. Gui.Theme stays the skin
    /// of the kit's other components.
    /// <para>
    /// The frames a touch skin has, each component asking for its own:
    /// "button.normal", "button.pressed", "button.quiet.normal" and "button.quiet.pressed"
    /// (TouchButton, ButtonRow, Dialog), "list", "list.selection", "list.separator" and "list.arrow"
    /// (Card, TouchList, CommandBar), "list.mask", "check.mark.off", "check.mark.on" and
    /// "rail.vertical.thumb" (TouchList, TextArea), "check.off.normal", "check.off.depressed",
    /// "check.on.normal" and "check.on.depressed" (Card), "check.swatch.mask", "check.swatch.on" and
    /// "check.swatch.pressed" (Swatches), "window.dialog" (Dialog), "input.normal" and
    /// "cursor.caret" (TextField, and "input.idle" and "input.selection" once one rests on a
    /// screen), "window.bar", "button.key.normal", "button.key.pressed", "button.key.quiet",
    /// "button.key.shift", "button.key.shift.on", "button.key.backspace" and "button.key.enter"
    /// (TouchKeyboard), and the pictures <see cref="SkinPictures"/> names. A component asked for a
    /// frame the skin does not have throws.
    /// </para>
    /// <para>
    /// A column (<see cref="TouchStyle.IsColumn"/>) takes the pictures of the skin (the icons, the
    /// switch, the marks, the arrow) and draws the shapes around them in code, in the colors of the
    /// <see cref="Palette"/> and of the <see cref="Accent"/>.
    /// </para>
    /// </summary>
    public static class TouchSkin
    {
        private static ThemeManager? s_theme;
        private static TouchStyle? s_style;

        /// <summary>Reads the picture of the accent's shares, null for a skin that has none.</summary>
        private static Func<Image>? s_readShares;

        /// <summary>Paints the sheet in another accent, once the skin took one.</summary>
        private static AccentPainter? s_painter;

        /// <summary>The colors that are in no frame of the skin.</summary>
        public static TouchPalette Palette { get; private set; } = new();

        /// <summary>How the components are arranged and how they answer the finger.</summary>
        /// <exception cref="InvalidOperationException">The host gave no skin yet.</exception>
        public static TouchStyle Style => s_style ?? throw NoSkin();

        /// <summary>The accent the skin is painted in.</summary>
        public static Accent Accent { get; private set; } = Accent.Palette[0];

        /// <summary>The color of a touch component's text.</summary>
        public static Color TextColor => Palette.Text;

        /// <summary>The color of the text that says less: a detail, a note, a placeholder.</summary>
        public static Color DimTextColor => Palette.DimText;

        /// <summary>The color of the text of what cannot be used now.</summary>
        public static Color OffTextColor => Palette.OffText;

        /// <summary>Gives the touch components their skin. They can be created once it has returned.</summary>
        /// <param name="theme">The skin, loaded.</param>
        /// <param name="palette">The colors that are in no frame of the skin.</param>
        /// <param name="style">How the components are arranged and how they answer the finger.</param>
        /// <param name="readShares">
        /// Reads the picture that says how much of each pixel of the skin's sheet is the accent, the
        /// first time the skin takes another accent than the one it is drawn in. Null for a skin
        /// that keeps its own.
        /// </param>
        public static void Use(ThemeManager theme, TouchPalette palette, TouchStyle style, Func<Image>? readShares = null)
        {
            ArgumentNullException.ThrowIfNull(theme);
            ArgumentNullException.ThrowIfNull(palette);
            ArgumentNullException.ThrowIfNull(style);

            s_theme = theme;
            Palette = palette;
            s_style = style;
            s_readShares = readShares;
            s_painter = null;
            Accent = Accent.Palette[0];
        }

        /// <summary>A frame of the skin, by the name the skin's XML gives it ("button.normal").</summary>
        /// <exception cref="InvalidOperationException">The host gave no skin yet.</exception>
        public static Frame GetFrame(string name)
        {
            ThemeManager theme = s_theme ?? throw NoSkin();
            return theme.GetFrame(name);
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
            return new InvalidOperationException("The touch components have no skin: TouchSkin.Use gives them one.");
        }
    }
}
