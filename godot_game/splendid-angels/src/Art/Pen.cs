using Godot;

namespace SplendidAngels.Art;

/// <summary>Shared drawing helpers: filled shapes with the hand-drawn outline used across the game.</summary>
public static class Pen
{
    public static readonly Color Ink = new("1d1b26");
    public static readonly Color Paper = new("f8f4ea");

    public static void Shape(this CanvasItem on, Vector2[] points, Color fill, float outline = 3f)
    {
        on.DrawColoredPolygon(points, fill);
        if (outline > 0f)
            on.DrawPolyline([.. points, points[0]], Outline(fill), outline, true);
    }

    public static void Dot(this CanvasItem on, Vector2 at, float radius, Color fill, float outline = 3f)
    {
        on.DrawCircle(at, radius, fill, true, -1f, true);
        if (outline > 0f)
            on.DrawArc(at, radius, 0f, Mathf.Tau, 28, Outline(fill), outline, true);
    }

    /// <summary>A limb or strap with round ends.</summary>
    public static void Limb(this CanvasItem on, Vector2 from, Vector2 to, float width, Color fill, float outline = 3f)
    {
        if (outline > 0f)
            Capsule(on, from, to, width + outline * 2f, Outline(fill));
        Capsule(on, from, to, width, fill);
    }

    public static void Heart(this CanvasItem on, Vector2 at, float size, Color fill)
    {
        on.DrawCircle(at + new Vector2(-0.45f, 0f) * size, size * 0.55f, fill, true, -1f, true);
        on.DrawCircle(at + new Vector2(0.45f, 0f) * size, size * 0.55f, fill, true, -1f, true);
        on.DrawColoredPolygon([at + new Vector2(-0.95f, 0.2f) * size, at + new Vector2(0.95f, 0.2f) * size, at + new Vector2(0f, 1.25f) * size], fill);
    }

    public static Vector2[] Box(float x, float y, float width, float height) =>
        [new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)];

    public static Vector2[] Oval(Vector2 centre, float radiusX, float radiusY, int points = 24)
    {
        var result = new Vector2[points];
        for (var i = 0; i < points; i++)
            result[i] = centre + new Vector2(Mathf.Cos(i * Mathf.Tau / points) * radiusX, Mathf.Sin(i * Mathf.Tau / points) * radiusY);
        return result;
    }

    /// <summary>A steady pseudo-random number from 0 to 1, so scenery looks the same every time.</summary>
    public static float Noise(int seed)
    {
        var x = (uint)seed * 2654435761u;
        x ^= x >> 15;
        x *= 2246822519u;
        x ^= x >> 13;
        return (x & 0xffffff) / (float)0x1000000;
    }

    private static void Capsule(CanvasItem on, Vector2 from, Vector2 to, float width, Color fill)
    {
        on.DrawLine(from, to, fill, width, true);
        on.DrawCircle(from, width / 2f, fill, true, -1f, true);
        on.DrawCircle(to, width / 2f, fill, true, -1f, true);
    }

    private static Color Outline(Color fill) => new(Ink, fill.A);
}
