using System.Collections.Generic;
using Godot;
using SplendidAngels.Art;
using SplendidAngels.Rules;

namespace SplendidAngels.World;

/// <summary>Trees, lamps, benches and signs that stand on the ground. Decoration only.</summary>
public partial class Scenery : Node2D
{
    private readonly List<(Vector2 At, int Seed)> _spots = [];
    private string _district = "";

    public void Setup(MissionMap map, string district)
    {
        _district = district;
        for (var x = 1; x < map.Width - 1; x++)
            for (var y = 3; y < map.Height; y++)
                if (map.IsSolid(x, y) && map.At(x, y - 1) == '.' && map.At(x, y - 2) == '.' && Pen.Noise(x * 17 + y) > 0.72f)
                {
                    _spots.Add((new Vector2(x + 0.5f, y) * TileField.Tile, x * 17 + y));
                    break;
                }
    }

    public override void _Draw()
    {
        foreach (var (at, seed) in _spots)
        {
            DrawSetTransform(at, 0f, Vector2.One);
            switch ((int)(Pen.Noise(seed + 3) * 4f))
            {
                case 0:
                    Tree(seed);
                    break;
                case 1:
                    this.Limb(Vector2.Zero, new Vector2(0f, -190f), 8f, new Color("3d4a5c"));
                    this.Limb(new Vector2(0f, -190f), new Vector2(34f, -200f), 6f, new Color("3d4a5c"));
                    this.Dot(new Vector2(38f, -190f), 14f, new Color("ffe9a8"));
                    break;
                case 2 when _district == "river":
                    this.Shape(Pen.Box(-26f, -60f, 52f, 60f), new Color("c65b46"));
                    DrawLine(new Vector2(-26f, -40f), new Vector2(26f, -40f), Pen.Ink, 4f);
                    DrawLine(new Vector2(-26f, -20f), new Vector2(26f, -20f), Pen.Ink, 4f);
                    break;
                case 2:
                    this.Limb(new Vector2(-34f, 0f), new Vector2(-34f, -26f), 6f, new Color("4b4038"));
                    this.Limb(new Vector2(34f, 0f), new Vector2(34f, -26f), 6f, new Color("4b4038"));
                    this.Shape(Pen.Box(-48f, -36f, 96f, 11f), new Color("c98a4b"));
                    this.Shape(Pen.Box(-48f, -62f, 96f, 11f), new Color("c98a4b"));
                    break;
                default:
                    for (var i = -1; i <= 1; i++)
                    {
                        this.Limb(new Vector2(i * 12f, 0f), new Vector2(i * 17f, -30f - 8f * Pen.Noise(seed + i)), 4f, new Color("4d8b4f"), 2f);
                        this.Dot(new Vector2(i * 17f, -34f - 8f * Pen.Noise(seed + i)), 8f, i == 0 ? new Color("ffd35c") : new Color("ff8fa3"), 2f);
                    }
                    break;
            }
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void Tree(int seed)
    {
        this.Limb(Vector2.Zero, new Vector2(0f, -90f), 14f, new Color("80583d"));
        var leaves = _district == "tower" ? new Color("e58fb0") : new Color("63a860");
        for (var i = 0; i < 6; i++)
            this.Dot(new Vector2(Mathf.Cos(i * 1.05f) * 38f, -130f + Mathf.Sin(i * 1.05f) * 30f), 32f + 6f * Pen.Noise(seed + i), leaves, 4f);
        DrawCircle(new Vector2(0f, -130f), 44f, leaves);
        DrawArc(new Vector2(-12f, -140f), 16f, 3f, 4.6f, 8, leaves.Lightened(0.35f), 5f, true);
    }
}
