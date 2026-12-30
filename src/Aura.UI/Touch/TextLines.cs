// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using System.Text;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>Cuts a text to the width a component has: on one line, or on the lines it takes.</summary>
    public static class TextLines
    {
        /// <summary>The text, or its start and an ellipsis when it is wider than that width in that font.</summary>
        public static string Fit(string text, Font font, int width)
        {
            if (width <= 0)
            {
                return string.Empty;
            }

            if (font.MeasureString(text) <= width)
            {
                return text;
            }

            string ellipsis = TouchSkin.Style.Ellipsis;
            int room = width - font.MeasureString(ellipsis);
            int used = 0;
            int length = 0;
            while (length < text.Length)
            {
                used += font.GetAdvance(text[length]);
                if (used > room)
                {
                    break;
                }

                length++;
            }

            while (length > 0 && text[length - 1] == ' ')
            {
                length--;
            }

            return length == 0 ? string.Empty : text.Substring(0, length) + ellipsis;
        }

        /// <summary>
        /// The lines of a text, each as wide as that width at most in that font. A line ends at a
        /// space where it can, and a word longer than a line is cut. A line break of the text
        /// starts a line. In a column, where room is short, blank lines and runs of spaces are
        /// taken out.
        /// </summary>
        /// <param name="width">How many pixels a line has room for.</param>
        /// <param name="maxLines">The most lines wanted: a text that has more ends with an ellipsis.</param>
        public static List<string> Wrap(string text, Font font, int width, int maxLines)
        {
            List<string> lines = [];
            if (width < 1 || maxLines < 1)
            {
                return lines;
            }

            TouchStyle style = TouchSkin.Style;
            if (style.IsColumn)
            {
                text = Pack(text);
            }

            int start = 0;
            while (lines.Count < maxLines && start < text.Length)
            {
                // As many characters as the width has room for, one at least.
                int end = start;
                int used = 0;
                while (end < text.Length && text[end] != '\n')
                {
                    used += font.GetAdvance(text[end]);
                    if (used > width && end > start)
                    {
                        break;
                    }

                    end++;
                }

                if (end < text.Length && text[end] == '\n')
                {
                    lines.Add(text.Substring(start, end - start));
                    start = end + 1;
                    continue;
                }

                int length = end - start;
                if (end < text.Length && text[end] != ' ')
                {
                    // The line ends inside a word: back to its last space, unless it is one long word.
                    int space = text.LastIndexOf(' ', end - 1, length);
                    if (space > start)
                    {
                        length = space - start;
                    }
                }

                lines.Add(text.Substring(start, length));
                start += length;
                while (start < text.Length && text[start] == ' ')
                {
                    start++;
                }

                // The break that ended the line is not a line of its own.
                if (start < text.Length && text[start] == '\n')
                {
                    start++;
                }
            }

            if (start < text.Length && !string.IsNullOrWhiteSpace(text.Substring(start)))
            {
                int last = lines.Count - 1;
                lines[last] = Fit(lines[last] + style.Ellipsis, font, width);
            }

            return lines;
        }

        /// <summary>A text without its blank lines, and with one space between two words.</summary>
        private static string Pack(string text)
        {
            StringBuilder packed = new(text.Length);
            char pending = '\0';
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n' || c == ' ')
                {
                    // A break wins over the spaces around it.
                    pending = pending == '\n' ? pending : c;
                    continue;
                }

                if (pending != '\0' && packed.Length > 0)
                {
                    packed.Append(pending);
                }

                pending = '\0';
                packed.Append(c);
            }

            return packed.ToString();
        }
    }
}
