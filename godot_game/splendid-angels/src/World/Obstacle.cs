using System.Collections.Generic;
using System.Linq;
using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.World;

public enum ObstacleKind { Cracked, Door, Bridge }

/// <summary>Part of the map that can change: a cracked icy wall, a shortcut door, or a torn bridge.</summary>
public partial class Obstacle(ObstacleKind kind, Rect2 area) : StaticBody2D
{
    private readonly List<CollisionShape2D> _shapes = [];
    private Color _mend = Colors.White;
    private float _change;

    public Obstacle() : this(ObstacleKind.Door, default) { }

    public ObstacleKind Kind => kind;
    public Rect2 Area => area;
    /// <summary>Walls and doors are done when open, bridges when mended.</summary>
    public bool IsDone { get; private set; }
    public bool Blocks => kind != ObstacleKind.Bridge && !IsDone;

    public override void _Ready()
    {
        var shape = new CollisionShape2D
        {
            Position = area.GetCenter(),
            Shape = new RectangleShape2D { Size = kind == ObstacleKind.Bridge ? new Vector2(area.Size.X, 20f) : area.Size },
            Disabled = kind == ObstacleKind.Bridge,
            OneWayCollision = kind == ObstacleKind.Bridge,
        };
        if (kind == ObstacleKind.Bridge)
            shape.Position = new Vector2(area.GetCenter().X, area.Position.Y + 10f);
        _shapes.Add(shape);
        AddChild(shape);
    }

    public void Finish(Color colour)
    {
        if (IsDone)
            return;
        IsDone = true;
        _mend = colour;
        foreach (var shape in _shapes)
            shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, kind != ObstacleKind.Bridge);
    }

    public override void _Process(double delta)
    {
        if (!IsDone || _change >= 1f)
            return;
        _change = Mathf.Min(1f, _change + (float)delta * 2.5f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        switch (kind)
        {
            case ObstacleKind.Cracked when !IsDone:
                this.Shape(Corners(), new Color("a9d8ea"), 5f);
                var at = area.GetCenter();
                for (var i = 0; i < 7; i++)
                    DrawLine(at, area.Position + area.Size * new Vector2(Pen.Noise(i), Pen.Noise(i + 9)), new Color("e9fbff"), 4f, true);
                break;
            case ObstacleKind.Door:
                var height = area.Size.Y * (1f - _change);
                if (height > 4f)
                {
                    this.Shape(Pen.Box(area.Position.X, area.Position.Y, area.Size.X, height), new Color("c98a4b"), 5f);
                    this.Heart(new Vector2(area.GetCenter().X, area.Position.Y + height / 2f - 8f), 14f, new Color("ffe2a8"));
                }
                break;
            case ObstacleKind.Bridge:
                DrawBridge();
                break;
        }
    }

    private void DrawBridge()
    {
        var (left, right, y) = (area.Position.X, area.End.X, area.Position.Y);
        var planks = Mathf.RoundToInt(area.Size.X / 40f);
        for (var i = 0; i < planks; i++)
        {
            var x = left + (i + 0.5f) * area.Size.X / planks;
            var missing = Pen.Noise(i * 7 + 3) > 0.25f;
            // Torn planks hang down until someone mends them.
            var drop = Mathf.Lerp(missing ? 70f + 60f * Pen.Noise(i) : 14f, 0f, _change);
            DrawSetTransform(new Vector2(x, y + 8f + drop), (1f - _change) * (Pen.Noise(i + 5) - 0.5f) * 1.6f, Vector2.One);
            this.Shape(Pen.Box(-17f, -8f, 34f, 16f), new Color("b98a5e"));
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        if (_change > 0f)
        {
            var stitches = planks * 2;
            for (var i = 0; i < stitches * _change; i++)
            {
                var x = left + (i + 0.5f) * area.Size.X / stitches;
                DrawLine(new Vector2(x - 7f, y + 3f), new Vector2(x + 7f, y + 13f), _mend, 4f, true);
            }
        }
        foreach (var x in new[] { left - 6f, right + 6f })
            this.Limb(new Vector2(x, y + 6f), new Vector2(x, y - 60f), 10f, new Color("8a6340"));
    }

    private Vector2[] Corners() => [area.Position, new(area.End.X, area.Position.Y), area.End, new(area.Position.X, area.End.Y)];
}
