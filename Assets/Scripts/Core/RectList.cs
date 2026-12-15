namespace HyperDream
{
    /// <summary>A list of rectangles stored as x0, y0, x1, y1 quadruples (the window and door openings of a wall, in the wall's own
    /// coordinates). Pure logic.</summary>
    public static class RectList
    {
        public static bool Contains(float[] rects, int count, float x, float y)
        {
            if (rects == null) return false;
            for (var i = 0; i < count && (i + 1) * 4 <= rects.Length; i++)
            {
                var o = i * 4;
                float x0 = rects[o], y0 = rects[o + 1], x1 = rects[o + 2], y1 = rects[o + 3];
                if (x >= System.Math.Min(x0, x1) && x <= System.Math.Max(x0, x1) && y >= System.Math.Min(y0, y1) && y <= System.Math.Max(y0, y1)) return true;
            }
            return false;
        }
    }
}
