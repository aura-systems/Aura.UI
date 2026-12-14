// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skin;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The skin the touch components are drawn with: the frames they ask for by name, and the
    /// colors of their text. The kit has no touch skin of its own. The host loads one in the
    /// kit's skin format (<see cref="ThemeManager.Load"/>) and hands it over with
    /// <see cref="Use"/>, once, before it creates a touch component. Gui.Theme stays the skin of
    /// the kit's other components.
    /// <para>
    /// The frames a touch skin has, each component asking for its own when it is created:
    /// "button.normal" and "button.pressed" (TouchButton), "button.quiet.normal" and
    /// "button.quiet.pressed" (QuietButton; ProgressButton draws its progress with
    /// "button.quiet.normal" and "button.normal"), "list", "list.selection", "list.separator" and
    /// "list.arrow" (Card, CardRow, TouchList, CommandBar), "list.mask", "check.mark.off",
    /// "check.mark.on" and "rail.vertical.thumb" (TouchList), "check.off.normal",
    /// "check.off.depressed", "check.on.normal" and "check.on.depressed" (Switch),
    /// "check.swatch.mask", "check.swatch.on" and "check.swatch.pressed" (Swatches),
    /// "window.dialog" (Dialog), "input.normal" and "cursor.caret" (TextField, and
    /// "input.idle" and "input.selection" once one rests on a screen), "window.bar",
    /// "button.key.normal", "button.key.pressed", "button.key.quiet", "button.key.shift",
    /// "button.key.shift.on", "button.key.backspace" and "button.key.enter" (TouchKeyboard). A
    /// component asked for a frame the skin does not have throws when it is created.
    /// </para>
    /// </summary>
    public static class TouchSkin
    {
        private static ThemeManager? s_theme;

        /// <summary>The color of a touch component's text.</summary>
        public static Color TextColor { get; private set; } = Color.White;

        /// <summary>The color of the text that says less: a detail, a note, a placeholder.</summary>
        public static Color DimTextColor { get; private set; } = Color.LightGray;

        /// <summary>The color of the text of what cannot be used now.</summary>
        public static Color OffTextColor { get; private set; } = Color.Gray;

        /// <summary>Gives the touch components their skin. They can be created once it has returned.</summary>
        /// <param name="theme">The skin, loaded.</param>
        /// <param name="text">The color of a component's text.</param>
        /// <param name="dimText">The color of the text that says less.</param>
        /// <param name="offText">The color of the text of what cannot be used now.</param>
        public static void Use(ThemeManager theme, Color text, Color dimText, Color offText)
        {
            ArgumentNullException.ThrowIfNull(theme);

            s_theme = theme;
            TextColor = text;
            DimTextColor = dimText;
            OffTextColor = offText;
        }

        /// <summary>A frame of the skin, by the name the skin's XML gives it ("button.normal").</summary>
        /// <exception cref="InvalidOperationException">The host gave no skin yet.</exception>
        public static Frame GetFrame(string name)
        {
            ThemeManager theme = s_theme ?? throw new InvalidOperationException("The touch components have no skin: TouchSkin.Use gives them one.");
            return theme.GetFrame(name);
        }
    }
}
