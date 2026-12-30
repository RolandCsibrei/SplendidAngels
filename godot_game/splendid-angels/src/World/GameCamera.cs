using Godot;
using SplendidAngels.Angels;

namespace SplendidAngels.World;

/// <summary>Follows the angel, looks ahead in the direction she runs, and shakes on impact.</summary>
public partial class GameCamera : Camera2D
{
    private float _ahead;
    private float _shake;

    [Export] public float LookAhead { get; set; } = 240f;
    [Export] public float Rise { get; set; } = 170f;

    public AngelController? Target { get; set; }

    public void Shake(float strength) => _shake = Mathf.Max(_shake, strength * Settings.ScreenShake);

    public void Jump()
    {
        if (Target is null)
            return;
        Position = Target.GlobalPosition - new Vector2(0f, Rise);
        ResetSmoothing();
    }

    public void LimitTo(Vector2 size)
    {
        LimitLeft = 0;
        LimitTop = -400;
        LimitRight = (int)size.X;
        LimitBottom = (int)size.Y;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target is null)
            return;
        var dt = (float)delta;
        var wanted = Mathf.Clamp(Target.Velocity.X / Target.Stats.RunSpeed, -1f, 1f) * LookAhead;
        _ahead = Mathf.Lerp(_ahead, wanted, 1f - Mathf.Exp(-3f * dt));
        var goal = Target.GlobalPosition + new Vector2(_ahead, -Rise);
        Position = Position.Lerp(goal, 1f - Mathf.Exp(-9f * dt));
        _shake = Mathf.MoveToward(_shake, 0f, dt * 40f);
        Offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * _shake;
    }
}
