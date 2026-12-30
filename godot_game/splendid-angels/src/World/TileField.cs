using System.Collections.Generic;
using Godot;
using SplendidAngels.Art;
using SplendidAngels.Rules;

namespace SplendidAngels.World;

/// <summary>The solid ground, ledges and pools of a mission: their collision and their looks.</summary>
public partial class TileField : Node2D
{
    public const float Tile = 80f;

    private MissionMap _map = null!;
    private Palette _palette = null!;
    private readonly List<Rect2I> _solids = [];

    public sealed record Palette(Color Wall, Color Brick, Color Top, Color Ledge, Color Pool);

    public static readonly Dictionary<string, Palette> Palettes = new()
    {
        ["station"] = new(new("b5735a"), new("9c5f49"), new("e8c9a0"), new("d9a05b"), new("6b7d3a")),
        ["river"] = new(new("5d7f88"), new("4c6b74"), new("8fc08a"), new("b98a5e"), new("7d8f2e")),
        ["tower"] = new(new("7d78a8"), new("69648f"), new("cfc6ea"), new("e0a5c0"), new("5a5f8a")),
    };

    public void Setup(MissionMap map, string district)
    {
        _map = map;
        _palette = Palettes[district];
        FindSolids();
        var ground = new StaticBody2D();
        foreach (var solid in _solids)
            AddBox(ground, new Rect2((Vector2)solid.Position * Tile, (Vector2)solid.Size * Tile), false);
        // Side walls keep her inside the map, above it as well.
        AddBox(ground, new Rect2(-Tile, -2000f, Tile, 2000f + map.Height * Tile), false);
        AddBox(ground, new Rect2(map.Width * Tile, -2000f, Tile, 2000f + map.Height * Tile), false);
        for (var y = 0; y < map.Height; y++)
            foreach (var (from, length) in Runs(y, '='))
                AddBox(ground, new Rect2(from * Tile, y * Tile, length * Tile, 18f), true);
        AddChild(ground);
    }

    /// <summary>Joins tiles into large boxes, so she never catches on the seams between them.</summary>
    private void FindSolids()
    {
        var open = new List<Rect2I>();
        for (var y = 0; y < _map.Height; y++)
        {
            var next = new List<Rect2I>();
            foreach (var (from, length) in Runs(y, '#'))
            {
                var above = open.FindIndex(r => r.Position.X == from && r.Size.X == length);
                next.Add(above >= 0 ? open[above] with { Size = open[above].Size + new Vector2I(0, 1) } : new Rect2I(from, y, length, 1));
                if (above >= 0)
                    open.RemoveAt(above);
            }
            _solids.AddRange(open);
            open = next;
        }
        _solids.AddRange(open);
    }

    private IEnumerable<(int From, int Length)> Runs(int y, char tile)
    {
        var from = -1;
        for (var x = 0; x <= _map.Width; x++)
        {
            var match = x < _map.Width && _map.At(x, y) == tile;
            if (match && from < 0)
                from = x;
            if (match || from < 0)
                continue;
            yield return (from, x - from);
            from = -1;
        }
    }

    private static void AddBox(StaticBody2D body, Rect2 box, bool oneWay) => body.AddChild(new CollisionShape2D
    {
        Position = box.GetCenter(),
        Shape = new RectangleShape2D { Size = box.Size },
        OneWayCollision = oneWay,
    });

    public override void _Draw()
    {
        foreach (var solid in _solids)
        {
            var box = new Rect2((Vector2)solid.Position * Tile, (Vector2)solid.Size * Tile);
            DrawRect(box, _palette.Wall);
        }
        foreach (var (x, y, tile) in _map.Cells())
        {
            var at = new Vector2(x, y) * Tile;
            switch (tile)
            {
                case '#':
                    Brick(at, x, y);
                    break;
                case '=':
                    Ledge(at, x, y);
                    break;
                case '~':
                    var top = _map.At(x, y - 1) != '~';
                    DrawRect(new Rect2(at + new Vector2(0f, top ? 22f : 0f), new Vector2(Tile, top ? Tile - 22f : Tile)), _palette.Pool);
                    if (top)
                        for (var i = 0; i < 4; i++)
                            DrawCircle(at + new Vector2(10f + i * 20f, 24f), 13f, _palette.Pool.Lightened(0.12f));
                    break;
            }
        }
    }

    private void Brick(Vector2 at, int x, int y)
    {
        var seed = x * 31 + y * 57;
        for (var row = 0; row < 2; row++)
            for (var column = 0; column < 2; column++)
                if (Pen.Noise(seed + row * 3 + column * 7) > 0.45f)
                    DrawRect(new Rect2(at + new Vector2(column * 40f + (row == 0 ? 3f : 11f), row * 40f + 5f), new Vector2(28f, 28f)), _palette.Brick);
        var line = Pen.Ink;
        if (!_map.IsSolid(x - 1, y))
            DrawLine(at, at + new Vector2(0f, Tile), line, 5f);
        if (!_map.IsSolid(x + 1, y))
            DrawLine(at + new Vector2(Tile, 0f), at + new Vector2(Tile, Tile), line, 5f);
        if (!_map.IsSolid(x, y + 1))
            DrawLine(at + new Vector2(0f, Tile), at + new Vector2(Tile, Tile), line, 5f);
        if (_map.IsSolid(x, y - 1))
            return;
        DrawRect(new Rect2(at, new Vector2(Tile, 18f)), _palette.Top);
        DrawLine(at, at + new Vector2(Tile, 0f), line, 5f);
        DrawLine(at + new Vector2(0f, 18f), at + new Vector2(Tile, 18f), line, 3f);
        // Tufts, so the ground is not a ruler.
        if (Pen.Noise(seed + 11) > 0.6f)
            for (var i = -1; i <= 1; i++)
                DrawLine(at + new Vector2(40f, 0f), at + new Vector2(40f + i * 9f, -14f), _palette.Top.Darkened(0.35f), 4f, true);
    }

    private void Ledge(Vector2 at, int x, int y)
    {
        DrawRect(new Rect2(at, new Vector2(Tile, 18f)), _palette.Ledge);
        DrawLine(at, at + new Vector2(Tile, 0f), Pen.Ink, 4f);
        DrawLine(at + new Vector2(0f, 18f), at + new Vector2(Tile, 18f), Pen.Ink, 4f);
        if (_map.At(x - 1, y) != '=')
            DrawLine(at, at + new Vector2(0f, 18f), Pen.Ink, 4f);
        if (_map.At(x + 1, y) != '=')
            DrawLine(at + new Vector2(Tile, 0f), at + new Vector2(Tile, 18f), Pen.Ink, 4f);
        if ((x + y) % 2 == 0)
            DrawLine(at + new Vector2(40f, 20f), at + new Vector2(18f, 42f), Pen.Ink, 4f, true);
    }
}
