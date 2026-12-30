using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Rules;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Choose Lulu or Dominique before a mission. The cards follow the order of GameState.AngelPaths.</summary>
public partial class Briefing : Control
{
    public override void _Ready()
    {
        Theme = Kit.Theme;
        var state = GameState.Of(this);
        AddChild(new CityView { Save = state.Save });
        AddChild(Kit.Dim(0.45f));
        var map = new MissionMap(FileAccess.GetFileAsString($"res://data/missions/{state.CurrentMission}.txt"));

        var column = Kit.Column(22);
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.SetAnchorsPreset(LayoutPreset.FullRect);
        column.AddChild(Kit.Heading(map.Text("title"), 60));
        var intro = Kit.Heading(map.Text("intro"), 28);
        intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        intro.CustomMinimumSize = new Vector2(1200f, 0f);
        intro.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(intro);
        column.AddChild(Kit.Heading("Who goes?", 36));
        var cards = Kit.Line(60);
        for (var i = 0; i < state.Angels.Length; i++)
        {
            var index = i;
            cards.AddChild(Card(state, state.Angels[i], () =>
            {
                state.Choose(index);
                state.Go("levels/mission");
            }));
        }
        column.AddChild(cards);
        var back = Kit.Button("Back to the city", () => state.Go("ui/city_map"));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(back);
        AddChild(column);
        cards.GetChild<Button>(state.ChosenIndex).GrabFocus();
    }

    private static Button Card(GameState state, AngelStats angel, System.Action pressed)
    {
        var card = Kit.Button("", pressed, 540f);
        card.Name = angel.Id;
        card.CustomMinimumSize = new Vector2(540f, 560f);
        card.AddChild(new AngelVisual { Stats = angel, Position = new Vector2(270f, 330f), Scale = new Vector2(2.6f, 2.6f) });
        Place(card, Kit.Text($"{angel.DisplayName}, level {state.ProgressOf(angel).Level}", 38, null, true), 344f);
        Place(card, Kit.Text(angel.Summary, 25, new Color("5a5468"), true), 402f);
        var points = state.ProgressOf(angel).PointsLeft;
        if (points > 0)
            Place(card, Kit.Text(points == 1 ? "1 upgrade point to spend" : $"{points} upgrade points to spend", 24, new Color("d6336c"), true), 512f);
        return card;
    }

    private static void Place(Button card, Label label, float top)
    {
        label.Position = new Vector2(0f, top);
        label.CustomMinimumSize = new Vector2(540f, 0f);
        label.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(label);
    }
}
