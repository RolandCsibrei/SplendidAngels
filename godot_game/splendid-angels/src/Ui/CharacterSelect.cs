using Godot;
using SplendidAngels.Angels;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Choose Lulu or Dominique. The cards follow the order of <see cref="GameState.AngelPaths"/>.</summary>
public partial class CharacterSelect : Control
{
    public override void _Ready()
    {
        var state = GameState.Of(this);
        var cards = GetNode("%Cards");
        for (var i = 0; i < state.Angels.Length; i++)
        {
            var index = i;
            var stats = state.Angels[i];
            var card = cards.GetChild<Button>(i);
            card.GetNode<AngelVisual>("Preview").Stats = stats;
            card.GetNode<Label>("Name").Text = stats.DisplayName;
            card.GetNode<Label>("Summary").Text = stats.Summary;
            card.Pressed += () => Play(index);
        }
        cards.GetChild<Button>(state.ChosenIndex).GrabFocus();
    }

    private void Play(int index)
    {
        GameState.Of(this).Choose(index);
        GetTree().ChangeSceneToFile("res://scenes/levels/test_room.tscn");
    }
}
