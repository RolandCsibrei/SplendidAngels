using Godot;
using SplendidAngels.World;

namespace SplendidAngels.Skills;

/// <summary>Follows someone, stops shots and pushes shades away.</summary>
public partial class Bubble(Node2D owner, float seconds, float radius) : Node2D, IShield
{
    private float _left = seconds;
    private float _wobble;

    public Bubble() : this(null!, 0f, 0f) { }

    public bool Stops(Vector2 at, float size)
    {
        if (Position.DistanceTo(at) > radius + size)
            return false;
        _wobble = 1f;
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        _left -= (float)delta;
        if (_left <= 0f || !IsInstanceValid(owner))
        {
            QueueFree();
            return;
        }
        _wobble = Mathf.MoveToward(_wobble, 0f, (float)delta * 3f);
        Position = owner.GlobalPosition + new Vector2(0f, -48f);
        Mission.Of(this).PushShades(Position, radius, 300f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var alpha = _left < 1f && Mathf.PosMod(_left, 0.2f) < 0.1f ? 0.3f : 0.9f;
        var size = radius * (1f + 0.08f * _wobble);
        DrawCircle(Vector2.Zero, size, new Color(0.35f, 0.6f, 1f, 0.2f));
        DrawArc(Vector2.Zero, size, 0f, Mathf.Tau, 48, new Color(0.45f, 0.7f, 1f, alpha), 5f, true);
        DrawArc(Vector2.Zero, size - 12f, -2.4f, -1.5f, 12, new Color(1f, 1f, 1f, alpha), 5f, true);
    }
}
