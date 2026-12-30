using Godot;
using SplendidAngels.Art;
using SplendidAngels.Rules;

namespace SplendidAngels.Ui;

/// <summary>The whole city, one block per mission: grey until it is free, then in ink or in colour.</summary>
public partial class CityView : Control
{
    private static readonly Color[] Walls = [new("e2725b"), new("5b9bd5"), new("f0b94a"), new("6cbf84"), new("b48ad6")];
    private float _time;

    public SaveData Save { get; set; } = new();
    /// <summary>Blocks light up one after another when this is below their number.</summary>
    [Export] public float Shown { get; set; } = MissionList.All.Length;

    public CityView()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>The middle of a mission's block at street level.</summary>
    public static Vector2 Place(int mission, Vector2 size)
    {
        var step = (size.X - 180f) / MissionList.All.Length;
        return new Vector2(90f + step * (mission + 0.5f), size.Y * 0.7f + Mathf.Sin(mission * 1.1f) * 26f);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawPolygon([Vector2.Zero, new(Size.X, 0f), Size, new(0f, Size.Y)], [new Color("6d8fd6"), new Color("6d8fd6"), new Color("ffd9c2"), new Color("ffd9c2")]);
        DrawCircle(new Vector2(Size.X * 0.82f, 190f), 84f, new Color("fff3c9"), true, -1f, true);
        for (var i = 0; i < 5; i++)
        {
            var x = Mathf.PosMod(i * 470f + _time * 12f, Size.X + 400f) - 200f;
            for (var k = 0; k < 4; k++)
                DrawCircle(new Vector2(x + k * 40f, 150f + 90f * Pen.Noise(i) - (k % 3) * 15f), 36f, new Color(1f, 1f, 1f, 0.7f));
        }
        var step = (Size.X - 180f) / MissionList.All.Length;
        for (var i = 0; i < MissionList.All.Length; i++)
            Block(i, Place(i, Size), step);
        DrawRect(new Rect2(0f, Size.Y * 0.74f, Size.X, Size.Y), new Color("4a4a5e"));
        for (var x = 20f; x < Size.X; x += 120f)
            DrawLine(new Vector2(x, Size.Y * 0.8f), new Vector2(x + 60f, Size.Y * 0.8f), new Color("d9d5cc"), 6f);
    }

    private void Block(int index, Vector2 at, float step)
    {
        var free = Save.Missions.TryGetValue(MissionList.All[index], out var result) && index < Shown;
        var ink = free && !result!.InColour;
        var tower = MissionList.DistrictOf(MissionList.All[index]).Id == "tower";
        var works = MissionList.DistrictOf(MissionList.All[index]).Id == "river";
        for (var b = 0; b < 3; b++)
        {
            var seed = index * 41 + b * 7;
            var wide = step * (0.42f + 0.1f * Pen.Noise(seed));
            var tall = (tower ? 330f : works ? 170f : 200f) + 130f * Pen.Noise(seed + 1);
            var left = at.X + (b - 1) * step * 0.3f - wide / 2f;
            var top = Size.Y * 0.74f - tall + (b == 1 ? 60f : 0f);
            var wall = !free ? new Color("6f7080").Lightened(0.1f * b) : ink ? Pen.Paper : Walls[(index + b) % Walls.Length];
            var window = !free ? new Color("555666") : ink ? Pen.Ink : new Color("fff2b0");
            this.Shape(Pen.Box(left, top, wide, Size.Y - top), wall, 4f);
            if (works && b != 1)
                this.Shape(Pen.Box(left + wide * 0.6f, top - 60f, wide * 0.22f, 60f), wall.Darkened(0.12f), 4f);
            else if (!tower)
                this.Shape([new(left - 6f, top), new(left + wide / 2f, top - 46f), new(left + wide + 6f, top)], ink ? Pen.Ink : wall.Darkened(0.25f), 4f);
            for (var y = top + 26f; y < Size.Y * 0.72f; y += 44f)
                for (var x = left + 12f; x < left + wide - 18f; x += 26f)
                    DrawRect(new Rect2(x, y, 13f, 22f), Pen.Noise(seed + (int)(x - left) + (int)(y - top)) > 0.3f ? window : wall.Darkened(0.2f));
            if (ink)
                for (var h = 0f; h < wide - 6f; h += 9f)
                    DrawLine(new Vector2(left + h, Size.Y * 0.74f), new Vector2(left + Mathf.Min(wide, h + 26f), Size.Y * 0.74f - 34f), Pen.Ink, 2f, true);
        }
    }
}
