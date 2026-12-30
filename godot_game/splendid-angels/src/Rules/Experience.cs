using System;

namespace SplendidAngels.Rules;

/// <summary>Turns total XP into a level. Level 1 is the start and level 10 the top.</summary>
public static class Experience
{
    public const int TopLevel = 10;

    /// <summary>XP needed to go from <paramref name="level"/> to the next one.</summary>
    public static int ToNext(int level) => 130 + 45 * (level - 1);

    public static int TotalFor(int level)
    {
        var total = 0;
        for (var i = 1; i < level; i++)
            total += ToNext(i);
        return total;
    }

    public static int LevelFor(float xp)
    {
        var level = 1;
        while (level < TopLevel && xp >= TotalFor(level + 1))
            level++;
        return level;
    }

    /// <summary>How far the current level is filled, from 0 to 1.</summary>
    public static float Progress(float xp)
    {
        var level = LevelFor(xp);
        return level == TopLevel ? 1f : Math.Clamp((xp - TotalFor(level)) / ToNext(level), 0f, 1f);
    }
}
