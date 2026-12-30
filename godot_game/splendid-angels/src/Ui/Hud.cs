using Godot;
using SplendidAngels.Angels;

namespace SplendidAngels.Ui;

public partial class Hud : CanvasLayer
{
    private Label _name = null!;
    private ProgressBar _stamina = null!;

    public AngelController? Angel { get; set; }
    public bool Anonymous { get; set; }

    public override void _Ready()
    {
        _name = GetNode<Label>("%AngelName");
        _stamina = GetNode<ProgressBar>("%Stamina");
    }

    public override void _Process(double delta)
    {
        if (Angel is null)
            return;
        _name.Text = Anonymous ? "?" : Angel.Stats.DisplayName;
        _stamina.Value = Angel.Stamina.Fraction;
    }
}
