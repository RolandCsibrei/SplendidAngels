using System;

namespace SplendidAngels.Rules;

public enum Ending { None, Destroyed, Calmed }

/// <summary>
/// The central rule: damage and calm both loosen a shade's grip, and whichever did more decides the ending.
/// </summary>
public sealed class GripMeter(float max)
{
    public float Max { get; private set; } = max;
    public float Damage { get; private set; }
    public float Calm { get; private set; }
    public float Left => MathF.Max(0f, Max - Damage - Calm);
    public bool IsBroken => Left <= 0f;

    public Ending Ending => !IsBroken ? Ending.None : Damage >= Calm ? Ending.Destroyed : Ending.Calmed;

    public void Apply(float damage, float calm)
    {
        if (IsBroken)
            return;
        var total = damage + calm;
        if (total <= 0f)
            return;
        // Never count more than was left, so one huge last hit cannot flip the ending unfairly.
        var share = MathF.Min(1f, Left / total);
        Damage += damage * share;
        Calm += calm * share;
        if (Left < 0.01f)
            Max = Damage + Calm;
    }

    /// <summary>A stronger grip, for bosses that feed on people.</summary>
    public void Grow(float amount) => Max += amount;
}
