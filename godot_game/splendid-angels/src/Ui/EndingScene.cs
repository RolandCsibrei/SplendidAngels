using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Rules;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>The city in the mix of ink and colour the player made, and words that fit how they played.</summary>
public partial class EndingScene : Control
{
    private readonly CityView _city = new() { Shown = 0f };
    private readonly VBoxContainer _words = Kit.Column(14);

    private Tween? _playing;
    private float _speed = 1f;

    /// <summary>Any confirm press hurries the ending along.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_accept") && @event is not InputEventMouseButton { Pressed: true })
            return;
        _speed = 8f;
        _playing?.SetSpeedScale(_speed);
    }

    public override async void _Ready()
    {
        Theme = Kit.Theme;
        var state = GameState.Of(this);
        _city.Save = state.Save;
        AddChild(_city);
        for (var i = 0; i < state.Angels.Length; i++)
        {
            var visual = new AngelVisual { Stats = state.Angels[i], Position = new Vector2(i == 0 ? 820f : 1100f, 1010f), Scale = new Vector2(i == 0 ? 2.4f : -2.4f, 2.4f) };
            AddChild(visual);
        }
        _words.SetAnchorsPreset(LayoutPreset.TopWide);
        _words.OffsetTop = 36f;
        AddChild(_words);
        Sound.Music("ending");
        state.Save.SeenEnding = true;
        SaveFile.Write(state.Save);

        var missions = state.Save.Missions.Values.ToArray();
        await Say("The shades are gone, and the city can breathe.", 44);
        var light = _playing = CreateTween().SetSpeedScale(_speed);
        light.TweenProperty(_city, "Shown", (float)MissionList.All.Length, 6.0);
        await ToSignal(light, Tween.SignalName.Finished);
        await Say(Look(missions.Count(m => m.InColour), missions.Length), 28);
        await Say(Way(missions.Sum(m => m.Destroyed), missions.Sum(m => m.Calmed), missions.Sum(m => m.PeopleHelped)), 28);
        await Say("Lulu tunes her violin. Dominique opens the piano.\nKiwi is asleep in a paper bag, and Bruno guards the door.", 28);
        await Say("Splendid Angels", 58);
        var back = Kit.Button("Back to the city", () => state.Go("ui/city_map"));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _words.AddChild(back);
        back.GrabFocus();
    }

    private static string Look(int coloured, int all) => coloured == all
        ? "Every street shines in Dominique's colours."
        : coloured == 0
            ? "Every street stands in Lulu's bold black lines."
            : $"{coloured} of its {all} blocks shine in Dominique's colours, and {all - coloured} stand in Lulu's bold black lines.\nIt has never looked like this before.";

    private static string Way(int destroyed, int calmed, int helped) => (calmed >= destroyed
            ? $"Most shades let go because someone was kind to them: {calmed} calmed and {destroyed} destroyed."
            : $"Most shades fell to courage: {destroyed} destroyed and {calmed} calmed.")
        + $"\n{helped} frightened people were helped back to their feet.";

    private async System.Threading.Tasks.Task Say(string text, int size)
    {
        var label = Kit.Heading(text, size);
        label.Modulate = new Color(1f, 1f, 1f, 0f);
        _words.AddChild(label);
        var tween = _playing = CreateTween().SetSpeedScale(_speed);
        tween.TweenProperty(label, "modulate:a", 1f, 0.8);
        tween.TweenInterval(1.6);
        await ToSignal(tween, Tween.SignalName.Finished);
    }
}
