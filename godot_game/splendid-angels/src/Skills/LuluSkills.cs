using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Shades;
using SplendidAngels.World;

namespace SplendidAngels.Skills;

public sealed class Sewing : Skill
{
    private const float TieSeconds = 2.5f;
    private Shade? _last;
    private ulong _lastAt;

    public override string Id => "sewing";
    public override string Title => "Sewing";
    public override string FightText => "Throws needles. Hit two shades in a row to tie them together.";
    public override string HelpText => "Stitches a wound or a torn bridge.";
    public override Color Colour => new("ff8fb8");
    protected override float FightSeconds => 0.24f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("needle");
        var aim = angel.Aim;
        mission.Add(new Shot
        {
            Position = angel.Centre + aim * 40f,
            Velocity = aim * 1300f,
            Style = ShotStyle.Needle,
            Colour = Colour,
            Radius = 12f,
            Life = 0.75f,
            Hit = new Hit(10f * Power, 0f, angel.Centre, Id, Colour) { Push = 60f },
            OnShade = shade => Tie(mission, shade),
        });
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        if (mission.MendBridgeNear(angel.GlobalPosition, 420f, Colour))
        {
            Sound.Play("stitch");
            return true;
        }
        var person = mission.PersonInNeed(angel.Centre, 260f);
        if (person is null)
            return false;
        Sound.Play("stitch");
        mission.Effects.Thread(angel.Centre, person.Centre, Colour);
        person.Comfort(40f * Power);
        return true;
    }

    private void Tie(Mission mission, Shade shade)
    {
        var now = Time.GetTicksMsec();
        if (_last is not null && _last != shade && GodotObject.IsInstanceValid(_last) && !_last.IsGone
            && now - _lastAt < 1500 && _last.Position.DistanceTo(shade.Position) < 600f)
        {
            shade.TieTo(_last, TieSeconds);
            mission.Effects.Thread(_last.Position, shade.Position, Colour, TieSeconds);
        }
        (_last, _lastAt) = (shade, now);
    }
}

public sealed class Violin : Skill
{
    public override string Id => "violin";
    public override string Title => "Violin";
    public override string FightText => "A sharp note in front of her. Breaks armour and cracked walls.";
    public override string HelpText => "A slow tune that wakes frightened people and soothes shades.";
    public override Color Colour => new("d98a3d");
    public override bool IsMusic => true;
    public override string Pose => "violin";
    protected override float FightSeconds => 0.9f;
    protected override float HelpSeconds => 1.5f;
    protected override float FightCost => 18f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("violin_attack");
        mission.Effects.Cone(angel.Centre, angel.Aim, 340f, Colour);
        mission.Shake(5f);
        var hit = new Hit(25f * Power, 0f, angel.Centre, Id, Colour) { BreaksArmour = true, Push = 260f };
        foreach (var shade in mission.ShadesNear(angel.Centre, 340f).Where(s => InFront(angel, s.Position)))
            shade.Take(hit);
        mission.HitObstacles(angel.Centre + angel.Aim * 150f, 170f, Id);
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        Sound.Play("violin_help");
        mission.Effects.Ring(angel.Centre, 330f, Colour);
        foreach (var person in mission.PeopleNear(angel.Centre, 330f))
            person.Comfort(55f * Power);
        foreach (var shade in mission.ShadesNear(angel.Centre, 330f))
            shade.Take(new Hit(0f, 16f * Power, angel.Centre, Id, Colour) { Hold = 0.6f });
        return true;
    }

    private static bool InFront(AngelController angel, Vector2 at)
    {
        var offset = at - angel.Centre;
        return offset.Length() < 90f || Mathf.Abs(angel.Aim.AngleTo(offset)) < 0.75f;
    }
}

public sealed class InkDrawing : Skill
{
    public override string Id => "ink";
    public override string Title => "Ink drawing";
    public override string FightText => "Draws a black wall that stops shots and shades.";
    public override string HelpText => "Draws a floating step to stand on.";
    public override Color Colour => new("3a3648");
    public override string Pose => "draw";
    protected override float FightSeconds => 1.4f;
    protected override float HelpSeconds => 0.7f;
    protected override float FightCost => 15f;
    protected override float HelpCost => 10f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("draw");
        var at = angel.GlobalPosition + new Vector2(angel.Facing * 120f, 0f);
        mission.AddDrawing(new Drawing(DrawingKind.Wall, 6f + 2f * Rank) { Position = at });
        // The wall appears with a splash, so it also hurts whatever it cuts through.
        foreach (var shade in mission.ShadesNear(at + new Vector2(0f, -80f), 110f))
            shade.Take(new Hit(14f * Power, 0f, angel.Centre, Id, Colour) { Push = 320f });
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        Sound.Play("draw");
        // On the ground it is a step up ahead; in the air it catches her.
        var offset = angel.IsOnFloor() ? new Vector2(angel.Facing * 150f, -120f) : new Vector2(angel.Facing * 60f, 26f);
        mission.AddDrawing(new Drawing(DrawingKind.Step, 6f + 2f * Rank) { Position = angel.GlobalPosition + offset });
        return true;
    }
}
