using System.Collections.Generic;
using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.World;

/// <summary>Short-lived sparks, rings, threads and floating words. Nothing here affects play.</summary>
public partial class Effects : Node2D
{
    private enum Kind { Spark, Ring, Thread, Words, Cone, Heart }

    private sealed class Item
    {
        public Kind Kind;
        public Vector2 At, To, Speed;
        public float Age, Life, Size;
        public Color Colour;
        public string Text = "";
    }

    private readonly List<Item> _items = [];
    private readonly RandomNumberGenerator _random = new();

    public void Burst(Vector2 at, Color colour, int count, float speed)
    {
        for (var i = 0; i < count; i++)
            _items.Add(new Item
            {
                Kind = Kind.Spark, At = at, Colour = colour, Life = _random.RandfRange(0.25f, 0.6f), Size = _random.RandfRange(3f, 8f),
                Speed = Vector2.FromAngle(_random.RandfRange(0f, Mathf.Tau)) * speed * _random.RandfRange(0.3f, 1f),
            });
    }

    public void Hearts(Vector2 at, Color colour, int count)
    {
        for (var i = 0; i < count; i++)
            _items.Add(new Item
            {
                Kind = Kind.Heart, At = at + new Vector2(_random.RandfRange(-30f, 30f), _random.RandfRange(-20f, 20f)), Colour = colour,
                Life = _random.RandfRange(0.7f, 1.3f), Size = _random.RandfRange(6f, 11f), Speed = new Vector2(_random.RandfRange(-25f, 25f), -90f),
            });
    }

    public void Ring(Vector2 at, float radius, Color colour) =>
        _items.Add(new Item { Kind = Kind.Ring, At = at, Size = radius, Colour = colour, Life = 0.45f });

    public void Cone(Vector2 at, Vector2 aim, float length, Color colour) =>
        _items.Add(new Item { Kind = Kind.Cone, At = at, To = aim, Size = length, Colour = colour, Life = 0.35f });

    public void Thread(Vector2 from, Vector2 to, Color colour, float seconds = 0.6f) =>
        _items.Add(new Item { Kind = Kind.Thread, At = from, To = to, Colour = colour, Life = seconds });

    public void Say(Vector2 at, string text, Color colour, float size = 26f) =>
        _items.Add(new Item { Kind = Kind.Words, At = at, Text = text, Colour = colour, Life = 1.2f, Size = size, Speed = new Vector2(0f, -55f) });

    public override void _Process(double delta)
    {
        if (_items.Count == 0)
            return;
        var dt = (float)delta;
        foreach (var item in _items)
        {
            item.Age += dt;
            item.At += item.Speed * dt;
            if (item.Kind == Kind.Spark)
                item.Speed *= Mathf.Exp(-3f * dt);
        }
        _items.RemoveAll(i => i.Age >= i.Life);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        foreach (var i in _items)
        {
            var t = i.Age / i.Life;
            var colour = new Color(i.Colour, i.Colour.A * (1f - t * t));
            switch (i.Kind)
            {
                case Kind.Spark:
                    DrawCircle(i.At, i.Size * (1f - t), colour);
                    break;
                case Kind.Heart:
                    this.Heart(i.At, i.Size, colour);
                    break;
                case Kind.Ring:
                    DrawArc(i.At, i.Size * Mathf.Sqrt(t), 0f, Mathf.Tau, 48, colour, 8f * (1f - t) + 2f, true);
                    break;
                case Kind.Thread:
                    DrawLine(i.At, i.To, colour, 4f, true);
                    break;
                case Kind.Cone:
                    for (var k = 1; k <= 4; k++)
                        DrawArc(i.At, i.Size * k / 4f * (0.5f + 0.5f * t), i.To.Angle() - 0.65f, i.To.Angle() + 0.65f, 20, colour, 7f, true);
                    break;
                case Kind.Words:
                    var width = font.GetStringSize(i.Text, HorizontalAlignment.Left, -1f, (int)i.Size).X;
                    var at = i.At - new Vector2(width / 2f, 0f);
                    DrawStringOutline(font, at, i.Text, HorizontalAlignment.Left, -1f, (int)i.Size, 8, new Color(Pen.Ink, colour.A));
                    DrawString(font, at, i.Text, HorizontalAlignment.Left, -1f, (int)i.Size, colour);
                    break;
            }
        }
    }
}
