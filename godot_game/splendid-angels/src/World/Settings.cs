using System.Linq;
using Godot;

namespace SplendidAngels.World;

/// <summary>Volume, screen shake, full screen and key bindings, kept apart from the save game.</summary>
public static class Settings
{
    private const string Path = "user://settings.cfg";

    public static readonly (string Action, string Label)[] Bindable =
    [
        ("move_left", "Move left"), ("move_right", "Move right"), ("move_up", "Aim up"), ("move_down", "Aim down"),
        ("jump", "Jump and glide"), ("dash", "Dash"),
        ("skill_1", "Skill 1"), ("skill_2", "Skill 2"), ("skill_3", "Skill 3"), ("skill_4", "Skill 4"),
        ("help", "Hold to help"), ("call_animal", "Call animal"), ("pause", "Pause"),
    ];

    public static float Music { get; set; } = 0.7f;
    public static float Effects { get; set; } = 0.8f;
    public static float ScreenShake { get; set; } = 1f;
    public static bool FullScreen { get; set; }

    public static void Load()
    {
        var file = new ConfigFile();
        if (file.Load(Path) == Error.Ok)
        {
            Music = (float)file.GetValue("sound", "music", Music);
            Effects = (float)file.GetValue("sound", "effects", Effects);
            ScreenShake = (float)file.GetValue("screen", "shake", ScreenShake);
            FullScreen = (bool)file.GetValue("screen", "full", FullScreen);
            foreach (var (action, _) in Bindable)
            {
                if (file.GetValue("keys", action, new Variant()).As<InputEvent>() is { } key)
                    Replace(action, key);
                if (file.GetValue("pad", action, new Variant()).As<InputEvent>() is { } button)
                    Replace(action, button);
            }
        }
        Apply();
    }

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("sound", "music", Music);
        file.SetValue("sound", "effects", Effects);
        file.SetValue("screen", "shake", ScreenShake);
        file.SetValue("screen", "full", FullScreen);
        foreach (var (action, _) in Bindable)
        {
            if (Bound(action, false) is { } key)
                file.SetValue("keys", action, key);
            if (Bound(action, true) is { } button)
                file.SetValue("pad", action, button);
        }
        file.Save(Path);
        Apply();
    }

    public static void Apply()
    {
        SetBus("Music", Music);
        SetBus("Effects", Effects);
        if (DisplayServer.GetName() == "headless")
            return;
        var wanted = FullScreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        if ((DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen) != FullScreen)
            DisplayServer.WindowSetMode(wanted);
    }

    public static InputEvent? Bound(string action, bool pad) =>
        InputMap.ActionGetEvents(action).FirstOrDefault(e => IsPad(e) == pad);

    /// <summary>Puts the new key or button in place of the old ones of the same kind.</summary>
    public static void Replace(string action, InputEvent input)
    {
        foreach (var old in InputMap.ActionGetEvents(action).Where(e => IsPad(e) == IsPad(input)))
            InputMap.ActionEraseEvent(action, old);
        InputMap.ActionAddEvent(action, input);
    }

    public static string Name(InputEvent? input) => input switch
    {
        InputEventKey key => Short(OS.GetKeycodeString(key.PhysicalKeycode != Key.None
            ? DisplayServer.GetName() == "headless" ? key.PhysicalKeycode : DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode)
            : key.Keycode)),
        InputEventJoypadButton button => button.ButtonIndex switch
        {
            JoyButton.A => "A", JoyButton.B => "B", JoyButton.X => "X", JoyButton.Y => "Y",
            JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB", JoyButton.Start => "Start", JoyButton.Back => "Back",
            JoyButton.DpadLeft => "D-pad left", JoyButton.DpadRight => "D-pad right", JoyButton.DpadUp => "D-pad up", JoyButton.DpadDown => "D-pad down",
            _ => button.ButtonIndex.ToString(),
        },
        InputEventJoypadMotion motion => motion.Axis switch
        {
            JoyAxis.TriggerLeft => "LT", JoyAxis.TriggerRight => "RT", _ => "Stick",
        },
        _ => "-",
    };

    private static string Short(string key) => key switch
    {
        "Semicolon" => ";", "Apostrophe" => "'", "Comma" => ",", "Period" => ".", "Slash" => "/",
        "BracketLeft" => "[", "BracketRight" => "]", "Minus" => "-", "Equal" => "=", "Backslash" => "\\",
        _ => key,
    };

    private static bool IsPad(InputEvent e) => e is InputEventJoypadButton or InputEventJoypadMotion;

    private static void SetBus(string name, float volume)
    {
        var bus = AudioServer.GetBusIndex(name);
        if (bus < 0)
            return;
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(volume, 0.0001f)));
        AudioServer.SetBusMute(bus, volume <= 0.001f);
    }
}
