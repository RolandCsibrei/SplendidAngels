using System;
using Godot;
using SplendidAngels.Art;
using SplendidAngels.Shades;
using SplendidAngels.World;

namespace SplendidAngels.Skills;

public enum ShotStyle { Needle, Note, Scrap, Glob, Smoke, Beam }

/// <summary>Anything thrown. With a <see cref="Hit"/> it comes from an angel, otherwise from a shade.</summary>
public partial class Shot : Node2D
{
    private float _age;

    public Vector2 Velocity { get; set; }
    public float Gravity { get; init; }
    public ShotStyle Style { get; init; }
    public Color Colour { get; init; }
    public float Radius { get; init; } = 14f;
    public float Life { get; init; } = 4f;
    public Hit? Hit { get; init; }
    public float Damage { get; init; }
    public Action<Shade>? OnShade { get; init; }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _age += dt;
        Velocity += new Vector2(0f, Gravity * dt);
        Position += Velocity * dt;
        QueueRedraw();
        var mission = Mission.Of(this);
        if (_age > Life || mission.StopsShots(Position))
        {
            Pop(mission);
            return;
        }
        if (Hit is { } hit)
        {
            if (mission.FirstShadeAt(Position, Radius) is { } shade)
            {
                shade.Take(hit);
                OnShade?.Invoke(shade);
                Pop(mission);
            }
            else if (mission.HitObstacles(Position, Radius + 10f, hit.Skill))
            {
                Pop(mission);
            }
        }
        else if (mission.TryShield(Position, Radius) || mission.HurtAt(Position, Radius, Damage))
        {
            Pop(mission);
        }
    }

    public override void _Draw()
    {
        switch (Style)
        {
            case ShotStyle.Needle:
                var along = Velocity.Normalized();
                DrawLine(-along * 70f, -along * 16f, new Color(Colour, 0.8f), 3f, true);
                this.Limb(-along * 16f, along * 16f, 3f, Colors.White, 2f);
                break;
            case ShotStyle.Note:
                var bob = new Vector2(0f, Mathf.Sin(_age * 20f) * 4f);
                DrawLine(bob + new Vector2(8f, 0f), bob + new Vector2(8f, -30f), Pen.Ink, 4f, true);
                DrawLine(bob + new Vector2(8f, -30f), bob + new Vector2(20f, -20f), Pen.Ink, 5f, true);
                this.Dot(bob, 11f, Colour);
                break;
            case ShotStyle.Scrap:
                DrawSetTransform(Vector2.Zero, _age * 7f, Vector2.One);
                this.Shape(Pen.Box(-12f, -9f, 24f, 18f), Colour);
                DrawLine(new Vector2(-7f, -2f), new Vector2(7f, -2f), Pen.Ink, 2f);
                DrawLine(new Vector2(-7f, 3f), new Vector2(3f, 3f), Pen.Ink, 2f);
                break;
            case ShotStyle.Beam:
                DrawCircle(Vector2.Zero, Radius * 1.7f, new Color(Colour, 0.25f));
                this.Dot(Vector2.Zero, Radius * 0.8f, Colour);
                break;
            default:
                this.Dot(Vector2.Zero, Radius * (1f + 0.1f * Mathf.Sin(_age * 15f)), Colour);
                DrawCircle(new Vector2(-4f, -5f), 3f, new Color(1f, 1f, 1f, 0.5f));
                break;
        }
    }

    private void Pop(Mission mission)
    {
        mission.Effects.Burst(Position, Colour, 5, 160f);
        QueueFree();
    }
}
