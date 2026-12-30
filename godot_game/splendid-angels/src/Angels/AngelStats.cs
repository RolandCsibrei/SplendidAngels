using Godot;

namespace SplendidAngels.Angels;

/// <summary>Everything that makes one angel different from the other. Edit the .tres files in data/.</summary>
[Tool, GlobalClass]
public partial class AngelStats : Resource
{
    /// <summary>Used in the save file, so do not change it once people play.</summary>
    [Export] public string Id { get; set; } = "";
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

    [ExportGroup("Fighting and helping")]
    [Export] public float MaxHealth { get; set; } = 100f;
    [Export] public float XpRate { get; set; } = 1f;
    /// <summary>Skill ids from SkillBook, in button order.</summary>
    [Export] public string[] Skills { get; set; } = [];
    /// <summary>"kiwi" or "bruno".</summary>
    [Export] public string Animal { get; set; } = "";
    [Export] public string AnimalName { get; set; } = "";
    /// <summary>"violin" or "piano". Picks the version of the music.</summary>
    [Export] public string Instrument { get; set; } = "piano";
    /// <summary>Streets she frees return in full colour, otherwise in black-and-white ink.</summary>
    [Export] public bool PaintsInColour { get; set; }

    [ExportGroup("Look")]
    [Export] public Color Hair { get; set; } = Colors.White;
    [Export] public Color HairUnderside { get; set; } = Colors.White;
    [Export] public float HairLength { get; set; } = 20f;
    [Export] public bool Glasses { get; set; }
    [Export] public Color Coat { get; set; } = Colors.White;
    [Export] public Color Trousers { get; set; } = Colors.DarkSlateGray;
    [Export] public Color Accent { get; set; } = Colors.Gold;
    [Export] public Color Heart { get; set; } = Colors.Pink;
}
