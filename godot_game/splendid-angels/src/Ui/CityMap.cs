using System;
using System.Linq;
using Godot;
using SplendidAngels.Rules;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Choose a mission. Finished ones can be played again, with either angel.</summary>
public partial class CityMap : Control
{
    private readonly Label _title = Kit.Text("", 38, null, true);
    private readonly Label _about = Kit.Text("", 26, null, true);

    public override void _Ready()
    {
        Theme = Kit.Theme;
        var state = GameState.Of(this);
        var finished = state.Save.Missions.Keys;
        AddChild(new CityView { Save = state.Save });

        var heading = Kit.Heading("The city", 64);
        heading.SetAnchorsPreset(LayoutPreset.TopWide);
        heading.OffsetTop = 40f;
        AddChild(heading);

        var size = GetViewportRect().Size;
        Button? next = null;
        for (var i = 0; i < MissionList.All.Length; i++)
        {
            var mission = MissionList.All[i];
            var isBoss = mission.EndsWith("boss", StringComparison.Ordinal);
            var button = Kit.Button(isBoss ? "!" : $"{Array.IndexOf(MissionList.DistrictOf(mission).Missions, mission) + 1}", () =>
            {
                state.CurrentMission = mission;
                state.Go("ui/briefing");
            }, 72f);
            button.Name = mission;
            button.Position = CityView.Place(i, size) - new Vector2(36f, 32f);
            button.Disabled = !MissionList.IsOpen(mission, finished);
            button.FocusMode = button.Disabled ? FocusModeEnum.None : FocusModeEnum.All;
            button.FocusEntered += () => Describe(state, mission);
            button.MouseEntered += () => Describe(state, mission);
            AddChild(button);
            if (!button.Disabled)
                next = button;
        }

        var box = Kit.Column(10);
        _about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _about.CustomMinimumSize = new Vector2(1100f, 72f);
        box.AddChild(_title);
        box.AddChild(_about);
        var line = Kit.Line();
        line.AddChild(Kit.Button("Upgrades", () => state.Go("ui/upgrades"), 280f));
        if (MissionList.IsGameFinished(finished))
            line.AddChild(Kit.Button("See the ending", () => state.Go("ui/ending"), 320f));
        line.AddChild(Kit.Button("Title screen", () => state.Go("ui/title"), 280f));
        box.AddChild(line);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Kit.Box(Art.Pen.Paper, Art.Pen.Ink, 5, 22, 14));
        panel.AddChild(box);
        var bottom = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        bottom.SetAnchorsPreset(LayoutPreset.BottomWide);
        bottom.OffsetBottom = -14f;
        bottom.OffsetTop = -262f;
        bottom.AddChild(panel);
        AddChild(bottom);
        next?.GrabFocus();
        Sound.Music("title");
    }

    private void Describe(GameState state, string mission)
    {
        var map = new MissionMap(FileAccess.GetFileAsString($"res://data/missions/{mission}.txt"));
        var district = MissionList.DistrictOf(mission);
        _title.Text = $"{district.Name}: {map.Text("title")}";
        if (!state.Save.Missions.TryGetValue(mission, out var result))
        {
            _about.Text = $"{district.Evil}. {map.Text("intro")}";
            return;
        }
        var who = state.Angels.First(a => a.Id == result.Angel).DisplayName;
        _about.Text = $"{who} freed it in {(result.InColour ? "full colour" : "black-and-white ink")}. "
            + $"Destroyed {result.Destroyed}, calmed {result.Calmed}, people helped {result.PeopleHelped}, sketches {result.Sketches}.";
    }
}
