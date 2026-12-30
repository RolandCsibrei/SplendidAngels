using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Rules;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

public partial class ResultsPanel(MissionResult result, AngelProgress progress, AngelStats angel, string closing) : CanvasLayer
{
    public ResultsPanel() : this(null!, null!, null!, "") { }

    public override async void _Ready()
    {
        Layer = 25;
        // Lets the colour or ink wash over the street first.
        await ToSignal(GetTree().CreateTimer(2.2), SceneTreeTimer.SignalName.Timeout);
        if (!IsInsideTree())
            return;
        var state = GameState.Of(this);
        var box = Kit.Column(14);
        box.AddChild(Kit.Text(angel.PaintsInColour ? "The colour is back" : "The lines are back", 46, null, true));
        if (closing.Length > 0)
        {
            var words = Kit.Text(closing, 27, null, true);
            words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            words.CustomMinimumSize = new Vector2(900f, 0f);
            box.AddChild(words);
        }
        box.AddChild(Kit.Text($"Shades destroyed: {result.Destroyed}     Shades calmed: {result.Calmed}", 26, null, true));
        box.AddChild(Kit.Text($"People helped: {result.PeopleHelped}     Sketches found: {result.Sketches}", 26, null, true));
        box.AddChild(Kit.Text($"{angel.DisplayName} is level {progress.Level}", 30, null, true));
        box.AddChild(new ProgressBar { MaxValue = 1.0, Step = 0.001, Value = Experience.Progress(progress.Xp), ShowPercentage = false, CustomMinimumSize = new Vector2(600f, 22f), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });
        if (progress.PointsLeft > 0)
            box.AddChild(Kit.Text($"Upgrade points to spend: {progress.PointsLeft}", 26, new Color("d6336c"), true));
        var ending = MissionList.IsGameFinished(state.Save.Missions.Keys) && !state.Save.SeenEnding;
        var go = Kit.Button("Continue", () => state.Go(ending ? "ui/ending" : "ui/city_map"));
        go.Name = "Continue";
        go.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        box.AddChild(go);
        AddChild(Kit.Sheet(box));
        go.GrabFocus();
    }
}
