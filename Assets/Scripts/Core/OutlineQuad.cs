using UnityEngine;

namespace HyperDream
{
    public readonly struct OutlineQuad
    {
        public readonly Vector3 LowerLeft, LowerRight, UpperLeft, UpperRight;

        public OutlineQuad(Vector3 lowerLeft, Vector3 lowerRight, Vector3 upperLeft, Vector3 upperRight)
        {
            LowerLeft = lowerLeft;
            LowerRight = lowerRight;
            UpperLeft = upperLeft;
            UpperRight = upperRight;
        }

        public Vector3 Point(float x, float y) =>
            Vector3.LerpUnclamped(Vector3.LerpUnclamped(LowerLeft, LowerRight, x),
                Vector3.LerpUnclamped(UpperLeft, UpperRight, x), y);

        public static OutlineQuad Lerp(OutlineQuad a, OutlineQuad b, float t) =>
            new OutlineQuad(Vector3.Lerp(a.LowerLeft, b.LowerLeft, t), Vector3.Lerp(a.LowerRight, b.LowerRight, t),
                Vector3.Lerp(a.UpperLeft, b.UpperLeft, t), Vector3.Lerp(a.UpperRight, b.UpperRight, t));

        public OutlineQuad ClampMagnitude(float maximum) =>
            new OutlineQuad(Vector3.ClampMagnitude(LowerLeft, maximum), Vector3.ClampMagnitude(LowerRight, maximum),
                Vector3.ClampMagnitude(UpperLeft, maximum), Vector3.ClampMagnitude(UpperRight, maximum));

        public static OutlineQuad operator +(OutlineQuad a, OutlineQuad b) =>
            new OutlineQuad(a.LowerLeft + b.LowerLeft, a.LowerRight + b.LowerRight, a.UpperLeft + b.UpperLeft, a.UpperRight + b.UpperRight);

        public static OutlineQuad operator -(OutlineQuad a, OutlineQuad b) =>
            new OutlineQuad(a.LowerLeft - b.LowerLeft, a.LowerRight - b.LowerRight, a.UpperLeft - b.UpperLeft, a.UpperRight - b.UpperRight);

        public static OutlineQuad operator *(OutlineQuad a, float b) =>
            new OutlineQuad(a.LowerLeft * b, a.LowerRight * b, a.UpperLeft * b, a.UpperRight * b);
    }
}
