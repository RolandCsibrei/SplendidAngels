using System.Collections.Generic;
using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Rules;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Each level gives one point for a skill, the animal, health or stamina.</summary>
public partial class Upgrades : Control
{
    private Control? _content;

    public override void _Ready()
    {
        Theme = Kit.Theme;
        var state = GameState.Of(this);
        AddChild(new CityView { Save = state.Save });
        AddChild(Kit.Dim(0.45f));
        Build(state, "");
    }

    private void Build(GameState state, string focus)
    {
        _content?.QueueFree();
        var column = Kit.Column(24);
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.SetAnchorsPreset(LayoutPreset.FullRect);
        column.AddChild(Kit.Heading("Upgrades", 60));
        var sheets = Kit.Line(50);
        foreach (var angel in state.Angels)
            sheets.AddChild(Sheet(state, angel));
        column.AddChild(sheets);
        var back = Kit.Button("Back to the city", () => state.Go("ui/city_map"));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(back);
        AddChild(column);
        _content = column;
        var wanted = column.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.Name == focus && !b.Disabled);
        (wanted ?? back).GrabFocus();
    }

    private PanelContainer Sheet(GameState state, AngelStats angel)
    {
        var progress = state.ProgressOf(angel);
        var box = Kit.Column(10);
        box.AddChild(Kit.Text($"{angel.DisplayName}, level {progress.Level}", 38, null, true));
        box.AddChild(new ProgressBar { MaxValue = 1.0, Step = 0.001, Value = Experience.Progress(progress.Xp), ShowPercentage = false, CustomMinimumSize = new Vector2(760f, 22f) });
        box.AddChild(Kit.Text($"Points to spend: {progress.PointsLeft}", 26, new Color("d6336c"), true));
        foreach (var (id, title, text) in Choices(angel))
        {
            var rank = progress.Rank(id);
            var row = Kit.Line(16);
            var words = Kit.Column(0);
            words.CustomMinimumSize = new Vector2(560f, 0f);
            words.AddChild(Kit.Text($"{title}  {rank}/{AngelProgress.TopRank}", 26));
            words.AddChild(Kit.Text(text, 19, new Color("5a5468")));
            row.AddChild(words);
            var name = $"{angel.Id}_{id}";
            var button = Kit.Button(rank == AngelProgress.TopRank ? "Full" : "Improve", () =>
            {
                if (!progress.TryUpgrade(id))
                    return;
                SaveFile.Write(state.Save);
                Sound.Play("level_up");
                Build(state, name);
            }, 180f);
            button.Name = name;
            button.CustomMinimumSize = new Vector2(180f, 52f);
            button.Disabled = progress.PointsLeft <= 0 || rank >= AngelProgress.TopRank;
            row.AddChild(button);
            box.AddChild(row);
        }
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Kit.Box(Art.Pen.Paper, Art.Pen.Ink, 5, 22, 28));
        panel.AddChild(box);
        return panel;
    }

    private static IEnumerable<(string Id, string Title, string Text)> Choices(AngelStats angel)
    {
        foreach (var skill in angel.Skills.Select(SkillBook.Make))
            yield return (skill.Id, skill.Title, skill.Id is "ink" or "blue" or "green" ? "30% stronger, and lasts longer" : "30% stronger");
        yield return ("animal", angel.AnimalName, "Stays 3 seconds longer");
        yield return ("health", "Health", "25 more health");
        yield return ("stamina", "Stamina", "20 more stamina");
    }
}
