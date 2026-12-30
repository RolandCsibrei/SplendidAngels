using System;
using System.Collections.Generic;
using System.Linq;

namespace SplendidAngels.Rules;

/// <summary>
/// A mission file: "key: value" lines, then "map:" and one character per tile.
/// The characters are explained in data/missions/README.md.
/// </summary>
public sealed class MissionMap
{
    private readonly string[] _rows;

    public Dictionary<string, string> Texts { get; } = [];
    public int Width { get; }
    public int Height => _rows.Length;

    public MissionMap(string file)
    {
        var lines = file.Replace("\r", "").Split('\n');
        var mapLine = Array.FindIndex(lines, l => l.Trim() == "map:");
        if (mapLine < 0)
            throw new FormatException("The mission file has no 'map:' line.");
        foreach (var line in lines.Take(mapLine).Where(l => l.Contains(':')))
        {
            var colon = line.IndexOf(':');
            Texts[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }
        _rows = [.. lines.Skip(mapLine + 1).Where(l => l.Length > 0)];
        Width = _rows.Max(r => r.Length);
    }

    public string Text(string key) => Texts.GetValueOrDefault(key, "");

    /// <summary>Outside the map, the sides are walls and the top and bottom are open.</summary>
    public char At(int x, int y)
    {
        if (x < 0 || x >= Width)
            return '#';
        if (y < 0 || y >= Height || x >= _rows[y].Length)
            return '.';
        return _rows[y][x];
    }

    public bool IsSolid(int x, int y) => At(x, y) == '#';

    public IEnumerable<(int X, int Y, char Tile)> Cells()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                if (At(x, y) != '.')
                    yield return (x, y, At(x, y));
    }
}
