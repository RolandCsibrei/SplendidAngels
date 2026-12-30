using Godot;

namespace SplendidAngels.Skills;

/// <summary>What a skill, animal or shot does to a shade.</summary>
public readonly record struct Hit(float Damage, float Calm, Vector2 From, string Skill, Color Colour)
{
    public float Push { get; init; }
    /// <summary>Seconds the shade is held in place.</summary>
    public float Hold { get; init; }
    public bool BreaksArmour { get; init; }
}
