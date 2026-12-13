// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>Cuts a text into the lines a component is wide enough for.</summary>
    public static class TextLines
    {
        /// <summary>
        /// The lines of a text, each as wide as that width at most in that font. A line ends at a
        /// space where it can, and a word longer than a line is cut. A line break of the text
        /// starts a line.
        /// </summary>
        /// <param name="width">How many pixels a line has room for.</param>
        /// <param name="maxLines">The most lines wanted: what is past them is left out.</param>
        public static List<string> Wrap(string text, Font font, int width, int maxLines)
        {
            List<string> lines = [];
            if (width < 1)
            {
                return lines;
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

            return lines;
        }
    }
}
