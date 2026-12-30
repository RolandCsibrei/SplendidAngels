using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Rules;

namespace SplendidAngels.World;

/// <summary>Remembers progress and the current choice between scenes.</summary>
public partial class GameState : Node
{
    public static readonly string[] AngelPaths = ["res://data/lulu.tres", "res://data/dominique.tres"];

    public AngelStats[] Angels { get; private set; } = [];
    public int ChosenIndex { get; private set; }
    public AngelStats Chosen => Angels[ChosenIndex];
    public SaveData Save { get; private set; } = new();
    public string CurrentMission { get; set; } = MissionList.All[0];

    public static GameState Of(Node node) => node.GetNode<GameState>("/root/GameState");

    public override void _EnterTree()
    {
        Angels = [.. AngelPaths.Select(path => GD.Load<AngelStats>(path))];
        UseSave(SaveFile.Load());
    }

    public void NewGame() => UseSave(new SaveData());

    public void Choose(int index)
    {
        ChosenIndex = Mathf.PosMod(index, Angels.Length);
        Save.LastAngel = Chosen.Id;
    }

    public AngelProgress ProgressOf(AngelStats angel) => Save.For(angel.Id);

    public void Finish(string mission, MissionResult result)
    {
        Save.Missions[mission] = result;
        SaveFile.Write(Save);
    }

    public void Go(string scene) =>
        GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, $"res://scenes/{scene}.tscn");

    private void UseSave(SaveData save)
    {
        Save = save;
        var last = System.Array.FindIndex(Angels, a => a.Id == save.LastAngel);
        ChosenIndex = Mathf.Max(0, last);
    }
}
