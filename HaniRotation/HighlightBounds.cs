using System;
using System.Numerics;

namespace HaniRotation;

internal readonly record struct HighlightBounds(Vector2 Min, Vector2 Max, float Thickness)
{
    public const int Layers = 4;
    public static float Brightness(double seconds) => (float)(0.85 + 0.15 * Math.Cos(Math.Tau * seconds / 1.4));
    public static bool TryFit(Vector2 origin, Vector2 size, int layer, out HighlightBounds outline)
    {
        outline = default;
        float side = MathF.Min(size.X, size.Y);
        if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y) ||
            !float.IsFinite(size.X) || !float.IsFinite(size.Y) || side <= 12 || layer is < 0 or >= Layers) return false;
        const float stroke = 2f;
        // Keep the entire stroke and its antialiased edge inside the button.
        var inset = new Vector2(stroke * 0.5f + 1f + layer);
        outline = new(origin + inset, origin + size - inset, stroke);
        return true;
    }
}
