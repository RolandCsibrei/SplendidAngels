using System;
using System.Collections.Generic;
using System.Linq;

namespace SplendidAngels.Rules;

/// <summary>The order of missions, and which are open. The maps themselves are in data/missions.</summary>
public static class MissionList
{
    public sealed record District(string Id, string Name, string Evil, string[] Missions);

    public static readonly District[] Districts =
    [
        new("station", "Station Street", "Bullying and rumours",
            ["station_1", "station_2", "station_3", "station_4", "station_boss"]),
        new("river", "River Works", "Pollution",
            ["river_1", "river_2", "river_3", "river_boss"]),
        new("tower", "Tower Blocks", "Loneliness",
            ["tower_1", "tower_2", "tower_3", "tower_boss"]),
    ];

    public static readonly string[] All = [.. Districts.SelectMany(d => d.Missions)];

    public static District DistrictOf(string mission) => Districts.First(d => d.Missions.Contains(mission));

    /// <summary>The first mission is always open; every other one opens when the one before it is finished.</summary>
    public static bool IsOpen(string mission, ICollection<string> finished)
    {
        var index = Array.IndexOf(All, mission);
        return index == 0 || (index > 0 && finished.Contains(All[index - 1]));
    }

    public static bool IsGameFinished(ICollection<string> finished) => All.All(finished.Contains);
}
