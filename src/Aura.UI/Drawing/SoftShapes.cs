// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Drawing
{
    /// <summary>
    /// Shapes with soft edges, where Cosmos's own circles have hard ones: a rectangle with round
    /// corners, which is a pill or a disc when its corners are as round as it is high, a ring, a
    /// bolt.
    /// </summary>
    public static class SoftShapes
    {
        /// <summary>A pixel of a bolt is looked at that many times each way, for its edges to be soft.</summary>
        private const int Looks = 4;

        /// <summary>The corners of a bolt, across and down, in hundredths of its width and of its height.</summary>
        private static readonly int[] s_boltAcross = [66, 4, 44, 32, 96, 56];
        private static readonly int[] s_boltDown = [0, 58, 58, 100, 40, 40];

        /// <summary>
        /// Fills a rectangle with round corners. A pixel on a corner's edge takes the color by how
        /// much of it the shape covers. What falls outside the canvas is left out.
        /// </summary>
        public static void FillRounded(Canvas canvas, int x, int y, int width, int height, int radius, Color color)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            radius = Math.Max(0, Math.Min(radius, Math.Min(width, height) / 2));
            canvas.DrawFilledRectangle(color, x, y + radius, width, height - (radius * 2));

            float inner = (radius - 0.5f) * (radius - 0.5f);
            float outer = (radius + 0.5f) * (radius + 0.5f);
            for (int row = 0; row < radius; row++)
            {
                int top = y + row;
                int bottom = y + height - 1 - row;
                float dy = radius - row - 0.5f;

                // From the corner inwards: nothing, then the edge, then the first pixel that is whole.
                int whole = radius;
                for (int column = 0; column < radius; column++)
                {
                    float dx = radius - column - 0.5f;
                    float squared = (dx * dx) + (dy * dy);
                    if (squared <= inner)
                    {
                        whole = column;
                        break;
                    }

                    if (squared >= outer)
                    {
                        continue;
                    }

                    int alpha = (int)(((radius + 0.5f - MathF.Sqrt(squared)) * 255f) + 0.5f);
                    if (alpha <= 0)
                    {
                        continue;
                    }

                    Color edge = Color.FromArgb(Math.Min(alpha, 255), color);
                    int left = x + column;
                    int right = x + width - 1 - column;
                    canvas.DrawPoint(edge, left, top);
                    canvas.DrawPoint(edge, right, top);
                    canvas.DrawPoint(edge, left, bottom);
                    canvas.DrawPoint(edge, right, bottom);
                }

                int span = width - (whole * 2);
                if (span > 0)
                {
                    canvas.DrawFilledRectangle(color, x + whole, top, span, 1);
                    canvas.DrawFilledRectangle(color, x + whole, bottom, span, 1);
                }
            }
        }

        /// <summary>Fills a disc of that diameter, its top left corner at (x, y).</summary>
        public static void FillDisc(Canvas canvas, int x, int y, int diameter, Color color)
        {
            FillRounded(canvas, x, y, diameter, diameter, diameter / 2, color);
        }

        /// <summary>
        /// Draws a ring, its center on the corner four pixels share: a pixel takes the color by
        /// how much of it the ring covers. What falls outside the canvas is left out.
        /// </summary>
        public static void DrawRing(Canvas canvas, int centerX, int centerY, int outerRadius, int thickness, Color color)
        {
            float half = thickness / 2f;
            float middle = outerRadius - half;

            // No pixel nearer the center than the first bound, or farther than the second, is covered.
            int inner = Math.Max(0, outerRadius - thickness - 1);
            float innerSquared = inner * inner;
            float outerSquared = (outerRadius + 1) * (outerRadius + 1);

            for (int y = centerY - outerRadius - 1; y <= centerY + outerRadius; y++)
            {
                float dy = y + 0.5f - centerY;
                for (int x = centerX - outerRadius - 1; x <= centerX + outerRadius; x++)
                {
                    float dx = x + 0.5f - centerX;
                    float squared = (dx * dx) + (dy * dy);
                    if (squared < innerSquared || squared > outerSquared)
                    {
                        continue;
                    }

                    float coverage = 0.5f + half - MathF.Abs(MathF.Sqrt(squared) - middle);
                    if (coverage <= 0f)
                    {
                        continue;
                    }

                    int alpha = coverage >= 1f ? 255 : (int)((coverage * 255f) + 0.5f);
                    canvas.DrawPoint(Color.FromArgb(alpha, color), x, y);
                }
            }
        }

        /// <summary>Fills a bolt of that size, its top left corner at (x, y).</summary>
        public static void FillBolt(Canvas canvas, int x, int y, int width, int height, Color color)
        {
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    int inside = 0;
                    for (int look = 0; look < Looks * Looks; look++)
                    {
                        float across = (column + (((look % Looks) + 0.5f) / Looks)) * 100f / width;
                        float down = (row + (((look / Looks) + 0.5f) / Looks)) * 100f / height;
                        inside += IsInBolt(across, down) ? 1 : 0;
                    }

                    if (inside > 0)
                    {
                        canvas.DrawPoint(Color.FromArgb(inside * 255 / (Looks * Looks), color), x + column, y + row);
                    }
                }
            }
        }

        /// <summary>Whether a line from that point to the right crosses the bolt's edge an odd number of times.</summary>
        private static bool IsInBolt(float across, float down)
        {
            bool inside = false;
            for (int i = 0; i < s_boltAcross.Length; i++)
            {
                int next = (i + 1) % s_boltAcross.Length;
                float start = s_boltDown[i];
                float end = s_boltDown[next];
                if ((start > down) != (end > down) && across < s_boltAcross[i] + ((down - start) * (s_boltAcross[next] - s_boltAcross[i]) / (end - start)))
                {
                    inside = !inside;
                }
            }

            return inside;
        }
    }
}
