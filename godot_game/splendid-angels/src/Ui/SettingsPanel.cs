using System;
using Godot;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Volume, screen shake, full screen and buttons. Opens on top of the title or the pause menu.</summary>
public partial class SettingsPanel(Control returnTo) : CanvasLayer
{
    private Button? _waiting;
    private string _waitingAction = "";
    private bool _waitingPad;

    public SettingsPanel() : this(null!) { }

    public override void _Ready()
    {
        Layer = 40;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(Kit.Dim(0.7f));
        var box = Kit.Column(12);
        box.AddChild(Kit.Text("Settings", 44, null, true));
        var choices = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        choices.AddThemeConstantOverride("h_separation", 24);
        choices.AddThemeConstantOverride("v_separation", 10);
        box.AddChild(choices);
        var first = Choice(choices, "Music", () => Percent(Settings.Music), () => Settings.Music = Step(Settings.Music));
        Choice(choices, "Sound effects", () => Percent(Settings.Effects), () => Settings.Effects = Step(Settings.Effects));
        Choice(choices, "Screen shake", () => Percent(Settings.ScreenShake), () => Settings.ScreenShake = Step(Settings.ScreenShake));
        Choice(choices, "Full screen", () => Settings.FullScreen ? "On" : "Off", () => Settings.FullScreen = !Settings.FullScreen);

        box.AddChild(Kit.Text("Buttons: keyboard and gamepad", 28, null, true));
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var (action, label) in Settings.Bindable)
        {
            grid.AddChild(Kit.Text(label, 22));
            grid.AddChild(Binding(action, false));
            grid.AddChild(Binding(action, true));
        }
        box.AddChild(grid);
        var close = Kit.Button("Done", Close);
        close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        box.AddChild(close);
        AddChild(Kit.Sheet(box));
        first.GrabFocus();
    }

    public override void _Input(InputEvent @event)
    {
        if (_waiting is null)
        {
            if (@event.IsActionPressed("pause"))
            {
                GetViewport().SetInputAsHandled();
                Close();
            }
            return;
        }
        var isPad = @event is InputEventJoypadButton { Pressed: true } or InputEventJoypadMotion { AxisValue: > 0.6f or < -0.6f };
        var isKey = @event is InputEventKey { Pressed: true, Echo: false };
        if (!isPad && !isKey)
            return;
        GetViewport().SetInputAsHandled();
        if (@event is InputEventKey { PhysicalKeycode: Key.Escape } && _waitingAction != "pause")
        {
            Finish();
            return;
        }
        if (isPad != _waitingPad)
            return;
        Settings.Replace(_waitingAction, Clean(@event));
        Settings.Save();
        Finish();
    }

    private Button Choice(GridContainer grid, string label, Func<string> value, Action change)
    {
        grid.AddChild(Kit.Text(label, 26));
        Button button = null!;
        button = Kit.Button(value(), () =>
        {
            change();
            Settings.Save();
            button.Text = value();
        }, 220f);
        button.CustomMinimumSize = new Vector2(220f, 50f);
        grid.AddChild(button);
        return button;
    }

    private Button Binding(string action, bool pad)
    {
        Button button = null!;
        button = Kit.Button(Settings.Name(Settings.Bound(action, pad)), () =>
        {
            Finish();
            (_waiting, _waitingAction, _waitingPad) = (button, action, pad);
            button.Text = pad ? "Press..." : "Press a key";
        }, 170f);
        button.CustomMinimumSize = new Vector2(170f, 44f);
        button.AddThemeFontSizeOverride("font_size", 20);
        return button;
    }

    private void Finish()
    {
        if (_waiting is not null)
            _waiting.Text = Settings.Name(Settings.Bound(_waitingAction, _waitingPad));
        _waiting = null;
    }

    private void Close()
    {
        Sound.Play("click");
        QueueFree();
        if (returnTo.GetChildCount() > 0)
            (returnTo.FindChildren("*", "Button", true, false)[0] as Button)?.GrabFocus();
    }

    /// <summary>Keeps only what identifies the button, so it matches any device and modifier.</summary>
    private static InputEvent Clean(InputEvent input) => input switch
    {
        InputEventKey key => new InputEventKey { PhysicalKeycode = key.PhysicalKeycode },
        InputEventJoypadButton button => new InputEventJoypadButton { ButtonIndex = button.ButtonIndex, Device = -1 },
        InputEventJoypadMotion motion => new InputEventJoypadMotion { Axis = motion.Axis, AxisValue = Mathf.Sign(motion.AxisValue), Device = -1 },
        _ => input,
    };

    private static float Step(float value) => value >= 0.99f ? 0f : Mathf.Min(1f, Mathf.Snapped(value + 0.1f, 0.1f));
    private static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";
}
