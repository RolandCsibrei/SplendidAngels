using Godot;

namespace SplendidAngels.Angels;

/// <summary>Everything that makes one angel different from the other. Edit the .tres files in data/.</summary>
[GlobalClass]
public partial class AngelStats : Resource
{
    [Export] public string DisplayName { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Summary { get; set; } = "";

    [ExportGroup("Running")]
    [Export] public float RunSpeed { get; set; } = 480f;
    [Export] public float Acceleration { get; set; } = 3200f;
    /// <summary>How quickly she stops. Lower values slide further.</summary>
    [Export] public float Braking { get; set; } = 3200f;

    [ExportGroup("Air")]
    [Export] public float JumpHeight { get; set; } = 160f;
    [Export] public float Gravity { get; set; } = 1800f;
    [Export] public float MaxFallSpeed { get; set; } = 1000f;
    [Export] public float GlideFallSpeed { get; set; } = 220f;

    [ExportGroup("Dash")]
    [Export] public float DashSpeed { get; set; } = 1400f;
    [Export] public float DashSeconds { get; set; } = 0.16f;

    [ExportGroup("Stamina")]
    [Export] public float MaxStamina { get; set; } = 100f;
    [Export] public float DashCost { get; set; } = 20f;
    [Export] public float GlideCostPerSecond { get; set; } = 10f;
    [Export] public float StaminaPerSecond { get; set; } = 25f;

    [ExportGroup("Placeholder look")]
    [Export] public Color Hair { get; set; } = Colors.White;
    [Export] public Color HairUnderside { get; set; } = Colors.White;
    [Export] public float HairLength { get; set; } = 20f;
    [Export] public Color Accent { get; set; } = Colors.Gold;
    [Export] public Color Heart { get; set; } = Colors.Pink;
}
