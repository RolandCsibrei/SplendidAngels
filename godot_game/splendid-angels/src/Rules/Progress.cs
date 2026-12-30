using System.Collections.Generic;
using System.Linq;

namespace SplendidAngels.Rules;

/// <summary>One angel's growth. Everything here is written to the save file.</summary>
public sealed class AngelProgress
{
    public const int TopRank = 2;

    public float Xp { get; set; }
    /// <summary>Upgrade id (a skill, "animal", "health" or "stamina") to rank.</summary>
    public Dictionary<string, int> Upgrades { get; set; } = [];

    public int Level => Experience.LevelFor(Xp);
    public int PointsLeft => Level - 1 - Upgrades.Values.Sum();
    public int Rank(string id) => Upgrades.GetValueOrDefault(id);

    public bool TryUpgrade(string id)
    {
        if (PointsLeft <= 0 || Rank(id) >= TopRank)
            return false;
        Upgrades[id] = Rank(id) + 1;
        return true;
    }
}

/// <summary>How a mission ended the last time it was finished.</summary>
public sealed class MissionResult
{
    public string Angel { get; set; } = "";
    /// <summary>True if the street came back in full colour, false for black-and-white ink.</summary>
    public bool InColour { get; set; }
    public int Destroyed { get; set; }
    public int Calmed { get; set; }
    public int PeopleHelped { get; set; }
    public int Sketches { get; set; }
}

public sealed class SaveData
{
    public Dictionary<string, AngelProgress> Angels { get; set; } = [];
    public Dictionary<string, MissionResult> Missions { get; set; } = [];
    public string LastAngel { get; set; } = "";
    public bool SeenEnding { get; set; }

    public AngelProgress For(string angelId)
    {
        if (!Angels.TryGetValue(angelId, out var progress))
            Angels[angelId] = progress = new AngelProgress();
        return progress;
    }
}
