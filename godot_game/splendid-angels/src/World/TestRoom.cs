using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Ui;

namespace SplendidAngels.World;

/// <summary>Grey-box room for milestone 1: long run, tall shaft and wide gap.</summary>
public partial class TestRoom : Node2D
{
    [Export] public float FallLimit { get; set; } = 1500f;

    private AngelController _angel = null!;
    private Hud _hud = null!;
    private bool _anonymous;

    public override void _Ready()
    {
        _angel = GetNode<AngelController>("Angel");
        _hud = GetNode<Hud>("Hud");
        _hud.Angel = _angel;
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
            _hud.Anonymous = _anonymous;
        }
        else if (@event.IsActionPressed("back_to_choice"))
        {
            GetTree().ChangeSceneToFile("res://scenes/ui/character_select.tscn");
        }
    }
}
