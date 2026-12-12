using UnityEngine;

namespace HyperDream
{
    public static class OutlineDiagnosticCoordinates
    {
        public static Color32[] MaskBoundary(float[] mask, int size, float level)
        {
            var pixels = new Color32[size * size];
            for (var row = 0; row < size; row++)
                for (var col = 0; col < size; col++)
                {
                    if (mask[row * size + col] < level) continue;
                    if (row > 0 && row < size - 1 && col > 0 && col < size - 1 &&
                        mask[(row - 1) * size + col] >= level && mask[(row + 1) * size + col] >= level &&
                        mask[row * size + col - 1] >= level && mask[row * size + col + 1] >= level) continue;
                    pixels[(size - 1 - row) * size + col] = new Color32(40, 255, 255, 255);
                }
            return pixels;
        }

        public static float[] ToFullView(float[] points, Rect box, Rect crop)
        {
            var result = new float[points.Length];
            for (var i = 0; i < points.Length; i += 2)
            {
                result[i] = crop.x + (box.x + points[i] * box.width) * crop.width;
                result[i + 1] = crop.y + (box.y + points[i + 1] * box.height) * crop.height;
            }
            return result;
        }
    }
}
