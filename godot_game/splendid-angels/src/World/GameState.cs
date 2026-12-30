using Godot;
using SplendidAngels.Angels;

namespace SplendidAngels.World;

/// <summary>The only autoload. Remembers which angel was chosen between scenes.</summary>
public partial class GameState : Node
{
    public static readonly string[] AngelPaths = ["res://data/lulu.tres", "res://data/dominique.tres"];

    public AngelStats[] Angels { get; private set; } = [];
    public int ChosenIndex { get; private set; }
    public AngelStats Chosen => Angels[ChosenIndex];

    public static GameState Of(Node node) => node.GetNode<GameState>("/root/GameState");

    public override void _EnterTree()
    {
        Angels = new AngelStats[AngelPaths.Length];
        for (var i = 0; i < AngelPaths.Length; i++)
            Angels[i] = GD.Load<AngelStats>(AngelPaths[i]);
    }

    public void Choose(int index) => ChosenIndex = Mathf.PosMod(index, Angels.Length);
}
