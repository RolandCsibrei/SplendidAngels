using System.Text.RegularExpressions;
using Godot;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Names of the current buttons, for whichever of keyboard and gamepad was used last. An autoload.</summary>
public partial class Keys : Node
{
    public static bool UsesPad { get; private set; }

    public static string Of(string action) => Settings.Name(Settings.Bound(action, UsesPad));

    /// <summary>Replaces {jump} and other action names in a text with their buttons.</summary>
    public static string Fill(string text) =>
        Regex.Replace(text, @"\{(\w+)\}", match => InputMap.HasAction(match.Groups[1].Value) ? Of(match.Groups[1].Value) : match.Value);

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey or InputEventMouseButton)
            UsesPad = false;
        else if (@event is InputEventJoypadButton || @event is InputEventJoypadMotion { AxisValue: > 0.5f or < -0.5f })
            UsesPad = true;
    }
}
