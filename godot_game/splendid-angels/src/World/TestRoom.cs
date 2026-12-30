using Godot;
using SplendidAngels.Angels;

namespace SplendidAngels.World;

/// <summary>Grey room for tuning how the angels move. Open it in the editor and press F6.</summary>
public partial class TestRoom : Node2D
{
    [Export] public float FallLimit { get; set; } = 1500f;

    private AngelController _angel = null!;
    private bool _anonymous;

    public override void _Ready()
    {
        _angel = GetNode<AngelController>("Angel");
        var camera = new GameCamera { Target = _angel };
        AddChild(camera);
        camera.Jump();
        _angel.Become(GameState.Of(this).Chosen);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_angel.GlobalPosition.Y > FallLimit)
            _angel.ReturnToSafety();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("swap_angel"))
        {
            var state = GameState.Of(this);
            state.Choose(state.ChosenIndex + 1);
            _angel.Become(state.Chosen);
        }
        else if (@event.IsActionPressed("hide_identity"))
        {
            _anonymous = !_anonymous;
            _angel.GetNode<AngelVisual>("Visual").Anonymous = _anonymous;
        }
        else if (@event.IsActionPressed("pause"))
        {
            GameState.Of(this).Go("ui/title");
        }
    }
}
