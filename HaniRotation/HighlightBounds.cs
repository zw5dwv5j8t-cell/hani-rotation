using System;
using System.Numerics;

namespace HaniRotation;

internal readonly record struct HighlightBounds(Vector2 Min, Vector2 Max, float Thickness)
{
    public const int Layers = 4;
    public static float Brightness(double seconds) => (float)(0.85 + 0.15 * Math.Cos(Math.Tau * seconds / 1.4));
    public static bool TryFit(Vector2 origin, Vector2 size, int layer, out HighlightBounds outline, int percent = 100, int border = 2)
    {
        outline = default;
        float side = MathF.Min(size.X, size.Y);
        if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y) ||
            !float.IsFinite(size.X) || !float.IsFinite(size.Y) || side <= 12 || layer is < 0 or >= Layers) return false;
        var scaled = size * (percent / 100f);
        origin += (size - scaled) / 2;
        size = scaled;
        float stroke = MathF.Min(border, MathF.Min(size.X, size.Y) / 4);
        if (MathF.Min(size.X, size.Y) <= stroke + 2 * (layer + 1) + 1) return false;
        var inset = new Vector2(stroke * 0.5f + 1f + layer);
        outline = new(origin + inset, origin + size - inset, stroke);
        return true;
    }

    // Anchor at the gauge top, but constrain the entire glow to one row pitch.
    public static HighlightBounds PartyRow(Vector2 gauge, float gaugeWidth, float nameLeft, float nameRight, float pitch)
    {
        float pad = MathF.Max(10f, pitch * .14f);
        return new(new(MathF.Min(gauge.X, nameLeft) - pad, gauge.Y + 1),
            new(MathF.Max(gauge.X + gaugeWidth, nameRight) + pad, gauge.Y + pitch - 1), 0);
    }

    public Vector2 Edge(float phase)
    {
        float t = (phase - MathF.Floor(phase)) * 4;
        var point = t switch
        {
            < 1 => Vector2.Lerp(Min, new(Max.X, Min.Y), t),
            < 2 => Vector2.Lerp(new(Max.X, Min.Y), Max, t - 1),
            < 3 => Vector2.Lerp(Max, new(Min.X, Max.Y), t - 2),
            _ => Vector2.Lerp(new(Min.X, Max.Y), Min, t - 3)
        };
        float radius = MathF.Min(5, MathF.Min(Max.X - Min.X, Max.Y - Min.Y) / 2);
        var center = Vector2.Clamp(point, Min + new Vector2(radius), Max - new Vector2(radius));
        return center + Vector2.Normalize(point - center) * radius;
    }
}
