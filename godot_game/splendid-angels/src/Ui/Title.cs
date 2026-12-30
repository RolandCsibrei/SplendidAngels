using Godot;
using SplendidAngels.Angels;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

public partial class Title : Control
{
    public override void _Ready()
    {
        Theme = Kit.Theme;
        var state = GameState.Of(this);
        AddChild(new CityView { Save = state.Save });

        for (var i = 0; i < state.Angels.Length; i++)
            AddChild(new AngelVisual
            {
                Stats = state.Angels[i],
                Position = new Vector2(i == 0 ? 330f : 1590f, 940f),
                Scale = new Vector2(i == 0 ? 4.6f : -4.6f, 4.6f),
            });

        var heading = Kit.Heading("Splendid Angels", 120);
        heading.SetAnchorsPreset(LayoutPreset.TopWide);
        heading.OffsetTop = 90f;
        AddChild(heading);

        var menu = Kit.Column(18);
        if (SaveFile.Exists)
            menu.AddChild(Kit.Button("Continue", () => state.Go("ui/city_map")));
        menu.AddChild(Kit.Button("New game", () => NewGame(state)));
        menu.AddChild(Kit.Button("Settings", () => AddChild(new SettingsPanel(menu))));
        menu.AddChild(Kit.Button("Quit", () => GetTree().Quit()));
        var sheet = Kit.Sheet(menu);
        sheet.OffsetTop = 180f;
        AddChild(sheet);
        menu.GetChild<Button>(0).GrabFocus();
        Sound.Music("title");
    }

    private void NewGame(GameState state)
    {
        if (!SaveFile.Exists)
        {
            Start(state);
            return;
        }
        var ask = Kit.Column(20);
        ask.AddChild(Kit.Text("Start again? This replaces your saved game.", 32, null, true));
        var line = Kit.Line();
        var layer = new CanvasLayer { Layer = 30 };
        line.AddChild(Kit.Button("Start again", () => Start(state)));
        var keep = Kit.Button("Keep my game", () => { layer.QueueFree(); FindNextValidFocus()?.GrabFocus(); });
        line.AddChild(keep);
        ask.AddChild(line);
        layer.AddChild(Kit.Dim(0.6f));
        layer.AddChild(Kit.Sheet(ask));
        AddChild(layer);
        keep.GrabFocus();
    }

    private static void Start(GameState state)
    {
        state.NewGame();
        SaveFile.Write(state.Save);
        state.Go("ui/city_map");
    }
}
