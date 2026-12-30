using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.World;

/// <summary>A page from someone's sketchbook, worth a little XP.</summary>
public partial class Sketch : Node2D
{
    private float _age;

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        QueueRedraw();
        var mission = Mission.Of(this);
        if (Position.DistanceTo(mission.Angel.Centre) > 62f)
            return;
        mission.FoundSketch(this);
        QueueFree();
    }

    public override void _Draw()
    {
        DrawSetTransform(new Vector2(0f, Mathf.Sin(_age * 3f) * 6f), Mathf.Sin(_age * 2f) * 0.15f, Vector2.One);
        DrawCircle(Vector2.Zero, 34f, new Color(1f, 0.9f, 0.5f, 0.25f + 0.1f * Mathf.Sin(_age * 5f)));
        this.Shape(Pen.Box(-15f, -19f, 30f, 38f), Pen.Paper);
        this.Heart(new Vector2(0f, -4f), 8f, new Color("ff6f9f"));
        DrawLine(new Vector2(-9f, 12f), new Vector2(9f, 12f), Pen.Ink, 2f);
    }
}

/// <summary>A street lamp that becomes the place to wake up after fainting.</summary>
public partial class Checkpoint : Node2D
{
    private float _glow;

    public bool IsLit { get; private set; }

    public override void _PhysicsProcess(double delta)
    {
        var mission = Mission.Of(this);
        if (!IsLit && Position.DistanceTo(mission.Angel.GlobalPosition) < 90f)
        {
            IsLit = true;
            Sound.Play("lamp");
            mission.Angel.Heal(30f);
            mission.WakeAt = Position;
        }
        var wanted = IsLit ? 1f : 0f;
        if (Mathf.IsEqualApprox(_glow, wanted))
            return;
        _glow = Mathf.MoveToward(_glow, wanted, (float)delta * 2f);
        QueueRedraw();
    }

    public override void _Ready() => QueueRedraw();

    public override void _Draw()
    {
        DrawCircle(new Vector2(0f, -170f), 90f * _glow, new Color(1f, 0.85f, 0.45f, 0.22f));
        this.Limb(Vector2.Zero, new Vector2(0f, -146f), 10f, new Color("2f3a4c"));
        this.Shape(Pen.Box(-22f, -8f, 44f, 8f), new Color("2f3a4c"));
        this.Shape([new(-15f, -150f), new(-21f, -190f), new(21f, -190f), new(15f, -150f)], new Color("596072").Lerp(new Color("ffe08a"), _glow));
        this.Shape([new(-26f, -190f), new(0f, -212f), new(26f, -190f)], new Color("2f3a4c"));
    }
}

/// <summary>The way out. It opens once every shade in the street is gone.</summary>
public partial class ExitGate : Node2D
{
    private float _age;
    private float _open;

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        var mission = Mission.Of(this);
        _open = Mathf.MoveToward(_open, mission.IsClear ? 1f : 0f, (float)delta);
        if (_open >= 0.5f && Position.DistanceTo(mission.Angel.GlobalPosition) < 85f)
            mission.Complete();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_open > 0f)
        {
            DrawColoredPolygon(Pen.Oval(new Vector2(0f, -86f), 54f * _open, 84f), new Color(1f, 0.95f, 0.7f, 0.8f));
            for (var i = 0; i < 5; i++)
            {
                var rise = Mathf.PosMod(_age * 0.6f + i * 0.2f, 1f);
                DrawCircle(new Vector2(Mathf.Sin(i * 2f + _age) * 34f, -rise * 160f), 5f * (1f - rise) + 2f, new Color(1f, 1f, 1f, _open * (1f - rise)));
            }
        }
        var frame = new Color("8a8794").Lerp(new Color("ffd65c"), _open);
        this.Limb(new Vector2(-62f, 0f), new Vector2(-62f, -110f), 14f, frame);
        this.Limb(new Vector2(62f, 0f), new Vector2(62f, -110f), 14f, frame);
        DrawArc(new Vector2(0f, -110f), 62f, Mathf.Pi, Mathf.Tau, 30, Pen.Ink, 20f, true);
        DrawArc(new Vector2(0f, -110f), 62f, Mathf.Pi, Mathf.Tau, 30, frame, 14f, true);
        if (_open < 0.5f)
            for (var i = -1; i <= 1; i++)
                this.Limb(new Vector2(i * 28f, 0f), new Vector2(i * 28f, -150f + Mathf.Abs(i) * 12f), 6f, frame);
    }
}
