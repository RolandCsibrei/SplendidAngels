using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.Skills;

public enum DrawingKind { Wall, Step, Plant }

/// <summary>Something an angel drew that is solid for a few seconds. The origin is the middle of its base.</summary>
public partial class Drawing(DrawingKind kind, float seconds) : StaticBody2D
{
    private float _age;

    public Drawing() : this(DrawingKind.Step, 0f) { }

    /// <summary>Walls stop shots and shades. Steps and plants do not.</summary>
    public Rect2 Barrier => kind == DrawingKind.Wall ? new Rect2(Position + new Vector2(-22f, -170f), new Vector2(44f, 170f)) : default;

    public override void _Ready()
    {
        if (kind == DrawingKind.Wall)
            Solid(new Vector2(0f, -85f), new Vector2(44f, 170f), false);
        else if (kind == DrawingKind.Step)
            Solid(new Vector2(0f, 8f), new Vector2(190f, 16f), true);
        else
            for (var i = 1; i <= 4; i++)
                Solid(new Vector2(LeafX(i), -120f * i + 8f), new Vector2(110f, 16f), true);
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        if (_age >= seconds)
            QueueFree();
        QueueRedraw();
    }

    public override void _Draw()
    {
        var grow = Mathf.Min(1f, _age / 0.15f);
        var left = seconds - _age;
        var alpha = left < 1.2f ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(left * 9f)) : 1f;
        var ink = new Color(Pen.Ink, alpha);
        if (kind == DrawingKind.Wall)
        {
            for (var i = 0; i < 9; i++)
                DrawLine(new Vector2(-20f + i * 5f, 0f), new Vector2(-20f + i * 5f + (Pen.Noise(i) - 0.5f) * 10f, (-160f - 14f * Pen.Noise(i + 40)) * grow), ink, 7f, true);
            DrawPolyline([new(-24f, 0f), new(-22f, -168f * grow), new(22f, -172f * grow), new(24f, 0f)], new Color(1f, 1f, 1f, alpha), 3f, true);
        }
        else if (kind == DrawingKind.Step)
        {
            for (var i = 0; i < 4; i++)
                DrawLine(new Vector2(-95f, 2f + i * 4f), new Vector2((-95f + 190f * grow) + Pen.Noise(i) * 6f, 1f + i * 4f), ink, 5f, true);
            DrawLine(new Vector2(-95f, 0f), new Vector2(-95f + 190f * grow, 0f), new Color(1f, 1f, 1f, alpha), 2f, true);
        }
        else
        {
            var stem = new Color(0.25f, 0.55f, 0.3f, alpha);
            for (var i = 0; i < 24; i++)
                DrawLine(Stem(i) * new Vector2(1f, grow), Stem(i + 1) * new Vector2(1f, grow), stem, 12f, true);
            for (var i = 1; i <= 4; i++)
                this.Shape(Pen.Oval(new Vector2(LeafX(i), (-120f * i + 8f) * grow), 58f, 13f), new Color(0.36f, 0.78f, 0.42f, alpha));
        }
    }

    private static float LeafX(int i) => i % 2 == 0 ? 34f : -34f;
    private static Vector2 Stem(int i) => new(Mathf.Sin(i * 0.65f) * 14f, -20.5f * i);

    private void Solid(Vector2 centre, Vector2 size, bool oneWay) => AddChild(new CollisionShape2D
    {
        Position = centre,
        Shape = new RectangleShape2D { Size = size },
        OneWayCollision = oneWay,
    });
}
