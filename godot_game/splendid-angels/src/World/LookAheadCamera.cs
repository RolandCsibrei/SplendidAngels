using Godot;
using SplendidAngels.Angels;

namespace SplendidAngels.World;

/// <summary>Shifts the view towards where the angel is heading.</summary>
public partial class LookAheadCamera : Camera2D
{
    [Export] public float Distance { get; set; } = 240f;
    /// <summary>Higher values catch up sooner.</summary>
    [Export] public float Responsiveness { get; set; } = 3f;

    public override void _PhysicsProcess(double delta)
    {
        var angel = GetParent<AngelController>();
        var target = Mathf.Clamp(angel.Velocity.X / angel.Stats.RunSpeed, -1f, 1f) * Distance;
        var blend = 1f - Mathf.Exp(-Responsiveness * (float)delta);
        Offset = new Vector2(Mathf.Lerp(Offset.X, target, blend), Offset.Y);
    }
}
