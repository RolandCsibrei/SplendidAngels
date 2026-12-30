using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.World;

/// <summary>Sky and three rows of buildings that move slower the further away they are.</summary>
public partial class Backdrop : Node2D
{
    private string _district = "station";
    private Vector2 _drawnAt = new(float.MaxValue, 0f);

    public void Setup(string district) => _district = district;

    public override void _Process(double delta)
    {
        var origin = GetViewport().CanvasTransform.AffineInverse() * Vector2.Zero;
        if (origin.DistanceTo(_drawnAt) < 0.5f)
            return;
        _drawnAt = origin;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_drawnAt.X == float.MaxValue)
            return;
        var view = GetViewport().GetVisibleRect().Size;
        Paint(this, _drawnAt, view, _district);
    }

    /// <summary>Also used by the menus.</summary>
    public static void Paint(CanvasItem on, Vector2 origin, Vector2 view, string district)
    {
        var (high, low) = district switch
        {
            "river" => (new Color("7fb7c9"), new Color("e9e2b8")),
            "tower" => (new Color("5b5fa8"), new Color("f3b2b8")),
            _ => (new Color("8cc4ec"), new Color("ffe3bd")),
        };
        on.DrawPolygon([origin, origin + new Vector2(view.X, 0f), origin + view, origin + new Vector2(0f, view.Y)], [high, high, low, low]);
        on.DrawCircle(origin + new Vector2(view.X * 0.78f - origin.X * 0.01f, 210f), 78f, new Color("fff3c9"), true, -1f, true);
        for (var i = 0; i < 6; i++)
        {
            var x = Mathf.PosMod(i * 430f - origin.X * 0.05f + Pen.Noise(i) * 200f, view.X + 500f) - 250f;
            var y = 90f + 170f * Pen.Noise(i + 20);
            for (var k = 0; k < 4; k++)
                on.DrawCircle(origin + new Vector2(x + k * 38f, y - (k % 3) * 14f), 34f - 4f * (k % 2), new Color(1f, 1f, 1f, 0.75f));
        }
        Row(on, origin, view, district, 0.15f, 360f, 170f, low.Lerp(new Color("7c86ad"), 0.55f), 1);
        Haze(on, origin, view, low, 0.3f);
        Row(on, origin, view, district, 0.32f, 260f, 210f, low.Lerp(new Color("59628c"), 0.75f), 2);
        Haze(on, origin, view, low, 0.24f);
        Row(on, origin, view, district, 0.55f, 150f, 260f, new Color("6b6f97").Lerp(high, 0.15f), 3);
        Haze(on, origin, view, low, 0.2f);
    }

    /// <summary>Far things are paler, so the street in front is easy to read.</summary>
    private static void Haze(CanvasItem on, Vector2 origin, Vector2 view, Color colour, float strength) =>
        on.DrawPolygon([origin, origin + new Vector2(view.X, 0f), origin + view, origin + new Vector2(0f, view.Y)],
            [new Color(colour, 0f), new Color(colour, 0f), new Color(colour, strength * 1.5f), new Color(colour, strength * 1.5f)]);

    private static void Row(CanvasItem on, Vector2 origin, Vector2 view, string district, float speed, float height, float width, Color wall, int row)
    {
        var scroll = origin.X * speed;
        var first = Mathf.FloorToInt(scroll / width) - 1;
        var last = Mathf.CeilToInt((scroll + view.X) / width);
        // The horizon also moves a little when she climbs.
        var ground = origin.Y + view.Y - Mathf.Clamp((origin.Y - 400f) * speed * 0.25f, -120f, 120f);
        for (var i = first; i <= last; i++)
        {
            var seed = i * 13 + row * 1009;
            var tall = height * (0.7f + 0.9f * Pen.Noise(seed)) + (district == "tower" ? 190f : 0f) + (4 - row) * 40f;
            var x = origin.X + i * width - scroll;
            var wide = width * (0.72f + 0.24f * Pen.Noise(seed + 1));
            var tint = wall.Lightened(0.12f * Pen.Noise(seed + 2));
            var box = new Rect2(x, ground - tall, wide, tall + 200f);
            on.DrawRect(box, tint);
            on.DrawRect(box, new Color(Pen.Ink, 0.35f + 0.15f * row), false, 3f);
            Roof(on, district, x, ground - tall, wide, tint, seed);
            for (var wy = ground - tall + 34f; wy < ground - 30f; wy += 54f)
                for (var wx = x + 18f; wx < x + wide - 34f; wx += 44f)
                {
                    var lit = Pen.Noise(seed + (int)(wx - x) * 3 + (int)(wy - ground)) > 0.6f;
                    on.DrawRect(new Rect2(wx, wy, 22f, 30f), lit ? new Color("ffe7a3") : tint.Darkened(0.28f));
                }
        }
    }

    private static void Roof(CanvasItem on, string district, float x, float y, float wide, Color wall, int seed)
    {
        var kind = Pen.Noise(seed + 5);
        var roof = wall.Darkened(0.2f);
        if (district == "river")
        {
            if (kind > 0.45f)
                on.Shape([new(x + wide * 0.6f, y), new(x + wide * 0.64f, y - 130f), new(x + wide * 0.78f, y - 130f), new(x + wide * 0.82f, y)], roof);
            else
                for (var i = 0; i < 3; i++)
                    on.Shape([new(x + i * wide / 3f, y), new(x + i * wide / 3f, y - 40f), new(x + (i + 1) * wide / 3f, y)], roof);
        }
        else if (district == "tower")
        {
            on.DrawLine(new Vector2(x + wide / 2f, y), new Vector2(x + wide / 2f, y - 60f - 50f * kind), Pen.Ink, 4f, true);
            on.DrawCircle(new Vector2(x + wide / 2f, y - 60f - 50f * kind), 6f, new Color("ff7a7a"));
        }
        else if (kind > 0.35f)
        {
            on.Shape([new(x - 8f, y), new(x + wide / 2f, y - 50f - 40f * kind), new(x + wide + 8f, y)], roof);
        }
        else
        {
            on.Shape(Pen.Box(x + wide * 0.2f, y - 36f, wide * 0.3f, 36f), roof);
        }
    }
}
