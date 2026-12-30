using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using SplendidAngels.Rules;
using Xunit;

namespace SplendidAngels.Tests;

/// <summary>Checks every mission file, so that a typing mistake in a map shows up here first.</summary>
public class MissionMapTests
{
    private const string Known = ".#=~PECpmersfvhXcIDbo123456789";

    public static TheoryData<string> Missions => [.. MissionList.All];

    [Theory]
    [MemberData(nameof(Missions))]
    public void Map_is_complete(string mission)
    {
        var map = Load(mission);
        var tiles = map.Cells().Select(c => c.Tile).ToList();
        Assert.NotEmpty(map.Text("title"));
        Assert.NotEmpty(map.Text("intro"));
        Assert.Empty(tiles.Where(t => !Known.Contains(t)).Distinct());
        Assert.Single(tiles, 'P');
        foreach (var sign in tiles.Where(char.IsDigit))
            Assert.True(map.Text($"sign {sign}").Length > 0 || (map.Text($"sign {sign} lulu").Length > 0 && map.Text($"sign {sign} dominique").Length > 0), $"Sign {sign} has no text.");
        if (mission.EndsWith("boss", StringComparison.Ordinal))
        {
            Assert.Single(tiles, 'X');
            Assert.Contains(map.Text("boss"), new[] { "rumour", "smog", "hush" });
            Assert.NotEmpty(map.Text("calmed"));
            Assert.NotEmpty(map.Text("destroyed"));
        }
        else
        {
            Assert.Single(tiles, 'E');
            Assert.Contains(tiles, t => "mersfvh".Contains(t));
        }
    }

    [Theory]
    [MemberData(nameof(Missions))]
    public void Things_on_the_ground_stand_on_something(string mission)
    {
        var map = Load(mission);
        foreach (var (x, y, tile) in map.Cells().Where(c => "PECperscsh123456789".Contains(c.Tile)))
            Assert.True(map.At(x, y + 1) is '#' or '=', $"'{tile}' at column {x + 1}, row {y + 1} floats in the air.");
    }

    [Fact]
    public void Texts_and_tiles_are_read()
    {
        var map = new MissionMap("title: A: b\nmap:\n.P\n##\n");
        Assert.Equal("A: b", map.Text("title"));
        Assert.Equal("", map.Text("outro"));
        Assert.Equal('P', map.At(1, 0));
        Assert.True(map.IsSolid(-1, 0));
        Assert.Equal('.', map.At(0, 9));
    }

    private static MissionMap Load(string mission, [CallerFilePath] string here = "") =>
        new(File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "../../godot_game/splendid-angels/data/missions", $"{mission}.txt")));
}
