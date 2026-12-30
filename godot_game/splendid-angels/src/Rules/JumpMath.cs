using System;

namespace SplendidAngels.Rules;

public static class JumpMath
{
    /// <summary>Upward speed needed to reach <paramref name="height"/> under <paramref name="gravity"/>.</summary>
    public static float SpeedForHeight(float height, float gravity) =>
        MathF.Sqrt(2f * gravity * height);
}
