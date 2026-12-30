using Godot;

namespace SplendidAngels.World;

/// <summary>A solid grey box. Change Size in the inspector; the collision and the drawing follow. The origin is the top left corner.</summary>
[Tool, GlobalClass]
public partial class Block : StaticBody2D
{
    private readonly CollisionShape2D _collision = new();
    private Vector2 _size = new(200f, 40f);
    private Color _colour = new("5b5d66");
    private bool _oneWay;

    [Export]
    public Vector2 Size
    {
        get => _size;
        set { _size = value; Refresh(); }
    }

    [Export]
    public Color Colour
    {
        get => _colour;
        set { _colour = value; QueueRedraw(); }
    }

    /// <summary>Lets the angel jump up through it and land on top.</summary>
    [Export]
    public bool OneWay
    {
        get => _oneWay;
        set { _oneWay = value; Refresh(); }
    }

    public override void _Ready()
    {
        AddChild(_collision);
        Refresh();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, _size), _colour);
        DrawRect(new Rect2(Vector2.Zero, new Vector2(_size.X, Mathf.Min(6f, _size.Y))), _colour.Lightened(0.35f));
    }

    private void Refresh()
    {
        _collision.Shape = new RectangleShape2D { Size = _size };
        _collision.Position = _size / 2f;
        _collision.OneWayCollision = _oneWay;
        QueueRedraw();
    }
}
