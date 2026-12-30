using System.Linq;
using Godot;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

public partial class PauseMenu : CanvasLayer
{
    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;
        GetTree().Paused = true;
        var state = GameState.Of(this);
        AddChild(Kit.Dim(0.6f));
        var line = Kit.Line(60);

        var menu = Kit.Column(16);
        menu.AddChild(Kit.Text("Paused", 44, null, true));
        var go = Kit.Button("Keep playing", Close);
        menu.AddChild(go);
        menu.AddChild(Kit.Button("Settings", () => AddChild(new SettingsPanel(menu))));
        menu.AddChild(Kit.Button("Start the mission again", () => Leave(state, "levels/mission")));
        menu.AddChild(Kit.Button("Back to the city", () => Leave(state, "ui/city_map")));
        line.AddChild(menu);

        var help = Kit.Column(8);
        help.CustomMinimumSize = new Vector2(820f, 0f);
        help.AddChild(Kit.Text($"{state.Chosen.DisplayName}'s skills", 34));
        foreach (var (skill, i) in state.Chosen.Skills.Select((id, i) => (Skills.SkillBook.Make(id), i)))
        {
            help.AddChild(Kit.Text($"{skill.Title} ({Keys.Of($"skill_{i + 1}")})", 26));
            help.AddChild(Kit.Text($"Fight: {skill.FightText}", 20, new Color("b03a4e")));
            help.AddChild(Kit.Text($"Hold {Keys.Of("help")}: {skill.HelpText}", 20, new Color("2f6fb0")));
        }
        help.AddChild(Kit.Text($"{state.Chosen.AnimalName} ({Keys.Of("call_animal")}, with full Splendour): tap to fight, hold for a shield", 20));
        help.AddChild(Kit.Text("More damage than calm destroys a shade.\nMore calm than damage frees the person as a helper.", 20));
        line.AddChild(help);
        AddChild(Kit.Sheet(line));
        go.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("pause"))
            return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Leave(GameState state, string scene)
    {
        // XP earned so far is kept.
        SaveFile.Write(state.Save);
        Close();
        state.Go(scene);
    }

    private void Close()
    {
        GetTree().Paused = false;
        QueueFree();
    }
}
