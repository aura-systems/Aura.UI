using System;
using System.Collections.Generic;
using System.Text;

namespace Aura.UI.Drawing
{
    public class Bounds
    {
        public int Top;
        public int Left;
        public int Bottom;
        public int Right;

        public int Width => Right - Left;
        public int Height => Bottom - Top;

        public Bounds(int top, int left, int bottom, int right)
        {
            Top = top;
            Left = left;
            Bottom = bottom;
            Right = right;
        }

        public Bounds()
        {
            Top = 0;
            Left = 0;
            Bottom = 0;
            Right = 0;
        }

        public static List<Bounds> RectSplit(Bounds subjectRect, Bounds cuttingRect)
        {
            List<Bounds> outputRects = new List<Bounds>();

            // Clone the subject rect
            Bounds subjectCopy = new Bounds(subjectRect.Top, subjectRect.Left, subjectRect.Bottom, subjectRect.Right);

            // Begin splitting
            // 1 - Split by left edge if that edge is between the subject's left and right edges
            if (cuttingRect.Left >= subjectCopy.Left && cuttingRect.Left <= subjectCopy.Right)
            {
                var newRect = new Bounds(subjectCopy.Top, subjectCopy.Left, subjectCopy.Bottom, cuttingRect.Left - 1);
                outputRects.Add(newRect);
                subjectCopy.Left = cuttingRect.Left;
            }

            // 2 - Split by top edge
            if (cuttingRect.Top >= subjectCopy.Top && cuttingRect.Top <= subjectCopy.Bottom)
            {
                var newRect = new Bounds(subjectCopy.Top, subjectCopy.Left, cuttingRect.Top - 1, subjectCopy.Right);
                outputRects.Add(newRect);
                subjectCopy.Top = cuttingRect.Top;
            }

            // 3 - Split by right edge
            if (cuttingRect.Right >= subjectCopy.Left && cuttingRect.Right <= subjectCopy.Right)
            {
                var newRect = new Bounds(subjectCopy.Top, cuttingRect.Right + 1, subjectCopy.Bottom, subjectCopy.Right);
                outputRects.Add(newRect);
                subjectCopy.Right = cuttingRect.Right;
            }

            // 4 - Split by bottom edge
            if (cuttingRect.Bottom >= subjectCopy.Top && cuttingRect.Bottom <= subjectCopy.Bottom)
            {
                var newRect = new Bounds(cuttingRect.Bottom + 1, subjectCopy.Left, subjectCopy.Bottom, subjectCopy.Right);
                outputRects.Add(newRect);
                subjectCopy.Bottom = cuttingRect.Bottom;
            }

            return outputRects;
        }

        public static void AddClipRect(Bounds addedRect)
        {
            int i = 0;
            while (i < Gui.Windows.ClipRects.Count)
            {
                Bounds curRect = Gui.Windows.ClipRects[i];

                if (!(curRect.Left <= addedRect.Right &&
                      curRect.Right >= addedRect.Left &&
                      curRect.Top <= addedRect.Bottom &&
                      curRect.Bottom >= addedRect.Top))
                {
                    i++;
                    continue;
                }

                Gui.Windows.ClipRects.RemoveAt(i);
                List<Bounds> splitRects = RectSplit(curRect, addedRect);

                foreach (var splitRect in splitRects)
                {
                    Gui.Windows.ClipRects.Add(splitRect);
                }

                i = 0;
            }

            Gui.Windows.ClipRects.Add(addedRect);
        }

        public bool Intersects(Bounds other)
        {
            return !(Left > other.Right || Right < other.Left || Top > other.Bottom || Bottom < other.Top);
        }

        public static Bounds Intersection(Bounds rect1, Bounds rect2)
        {
            if (!rect1.Intersects(rect2)) return null;

            int intersectTop = Math.Max(rect1.Top, rect2.Top);
            int intersectLeft = Math.Max(rect1.Left, rect2.Left);
            int intersectBottom = Math.Min(rect1.Bottom, rect2.Bottom);
            int intersectRight = Math.Min(rect1.Right, rect2.Right);

            return new Bounds(intersectTop, intersectLeft, intersectBottom, intersectRight);
        }

        public bool IsInside(int x, int y)
        {
            return x >= Left && x <= Right && y >= Top && y <= Bottom;
        }
    }
}
