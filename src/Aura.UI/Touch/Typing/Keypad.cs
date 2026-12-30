// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The keys that type an address on a watch: the ten digits, the dot between two numbers, and
    /// one that takes the last character away. Three rows of four, so that they are on the round
    /// panel together with the field above them and the dialog's buttons under them.
    /// </summary>
    internal static class Keypad
    {
        /// <summary>The height of the keys together.</summary>
        public const int Height = (Rows * KeyHeight) + ((Rows - 1) * Gap);

        private const int Rows = 3;
        private const int Columns = 4;
        private const int KeyWidth = 74;
        private const int KeyHeight = 54;
        private const int Gap = 6;
        private const int Radius = 20;
        private const string EraseText = "del";

        /// <summary>What the key that takes a character away stands for.</summary>
        private const char Erase = '<';

        /// <summary>The keys, a row after the other.</summary>
        private const string Keys = "123<456.7890";

        /// <summary>The longest address: four numbers of three digits, and three dots.</summary>
        private const int LongestAddress = 15;

        /// <summary>Whether a key is the one that takes a character away.</summary>
        public static bool Erases(int key)
        {
            return Keys[key] == Erase;
        }

        /// <summary>The text once a key was typed after it. A key that can add nothing does nothing.</summary>
        public static string Type(string text, int key)
        {
            if (Erases(key))
            {
                return text.Length == 0 ? text : text.Substring(0, text.Length - 1);
            }

            return text.Length < LongestAddress ? $"{text}{Keys[key]}" : text;
        }

        /// <summary>Paints the keys, their top at that height of the panel, the one under the finger lit.</summary>
        public static void Paint(Painter painter, int top, int pressed)
        {
            for (int key = 0; key < Keys.Length; key++)
            {
                int x = LeftOf(painter, key % Columns);
                int y = top + (key / Columns * (KeyHeight + Gap));
                painter.FillRounded(x, y, KeyWidth, KeyHeight, Radius, key == pressed ? Theme.Colors.SurfacePressed : Theme.Colors.Surface);

                bool erases = Erases(key);
                string text = erases ? EraseText : Keys[key].ToString();
                Font font = erases ? Theme.Style.Small : Theme.Style.Body;
                Color color = erases ? Theme.Colors.DimText : Theme.Colors.Text;
                painter.DrawText(text, font, color, x + ((KeyWidth - font.MeasureString(text)) / 2), y + ((KeyHeight - font.Height) / 2));
            }
        }

        /// <summary>The key at that place of the panel, <see cref="TouchComponent.NoItem"/> between two.</summary>
        public static int KeyAt(Painter painter, int top, int x, int y)
        {
            for (int key = 0; key < Keys.Length; key++)
            {
                int left = LeftOf(painter, key % Columns);
                int keyTop = top + (key / Columns * (KeyHeight + Gap));
                if (x >= left && x < left + KeyWidth && y >= keyTop && y < keyTop + KeyHeight)
                {
                    return key;
                }
            }

            return TouchComponent.NoItem;
        }

        private static int LeftOf(Painter painter, int column)
        {
            const int Width = (Columns * KeyWidth) + ((Columns - 1) * Gap);
            return painter.CenterX - (Width / 2) + (column * (KeyWidth + Gap));
        }
    }
}
