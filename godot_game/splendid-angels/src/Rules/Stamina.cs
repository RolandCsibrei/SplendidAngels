using System;

namespace SplendidAngels.Rules;

/// <summary>Stamina pool. Plain C# so it can be tested without Godot.</summary>
public sealed class Stamina
{
    public Stamina(float max)
    {
        if (max <= 0f)
            throw new ArgumentOutOfRangeException(nameof(max), "Stamina must be positive.");
        Max = max;
        Current = max;
    }

    public float Max { get; }
    public float Current { get; private set; }
    public float Fraction => Current / Max;

    /// <summary>Pays the whole cost, or nothing if there is not enough.</summary>
    public bool TrySpend(float cost)
    {
        if (Current < cost)
            return false;
        Current -= cost;
        return true;
    }

    /// <summary>Drains continuously and returns false once the pool is empty.</summary>
    public bool Drain(float perSecond, float seconds)
    {
        Current = MathF.Max(0f, Current - perSecond * seconds);
        return Current > 0f;
    }

    public void Refill() => Current = Max;

    public void Recover(float perSecond, float seconds) =>
        Current = MathF.Min(Max, Current + perSecond * seconds);
}
