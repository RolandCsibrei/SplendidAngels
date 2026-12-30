using System;

namespace SplendidAngels.Rules;

/// <summary>Filled by freeing shades and helping people, and spent on calling an animal.</summary>
public sealed class SplendourMeter
{
    public const float Full = 100f;
    public const float ForShade = 15f;
    public const float ForPerson = 25f;

    public float Current { get; private set; }
    public float Fraction => Current / Full;
    public bool IsFull => Current >= Full;

    public void Add(float amount) => Current = MathF.Min(Full, Current + amount);

    public bool TrySpendAll()
    {
        if (!IsFull)
            return false;
        Current = 0f;
        return true;
    }
}
