using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.World;

namespace SplendidAngels.Skills;

public sealed class Piano : Skill
{
    public override string Id => "piano";
    public override string Title => "Piano";
    public override string FightText => "A run of three notes that calms shades and pushes them back.";
    public override string HelpText => "A warm chord that heals her and the people around her.";
    public override Color Colour => new("7fc8ff");
    public override bool IsMusic => true;
    public override string Pose => "piano";
    protected override float FightSeconds => 0.5f;
    protected override float HelpSeconds => 2f;
    protected override float HelpCost => 25f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("piano_attack");
        for (var i = -1; i <= 1; i++)
        {
            var aim = angel.Aim.Rotated(i * 0.09f);
            mission.Add(new Shot
            {
                Position = angel.Centre + aim * (44f + 26f * (i + 1)),
                Velocity = aim * 900f,
                Style = ShotStyle.Note,
                Colour = Colour,
                Radius = 18f,
                Life = 0.7f,
                Hit = new Hit(0f, 8f * Power, angel.Centre, Id, Colour) { Push = 110f },
            });
        }
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        Sound.Play("piano_help");
        mission.Effects.Ring(angel.Centre, 320f, Colour);
        angel.Heal(20f * Power);
        foreach (var person in mission.PeopleNear(angel.Centre, 320f))
            person.Comfort(45f * Power);
        return true;
    }
}

/// <summary>Shared by the three pencils.</summary>
public abstract class Pencil : Skill
{
    public override string Pose => "draw";
}

public sealed class RedPencil : Pencil
{
    public override string Id => "red";
    public override string Title => "Red pencil";
    public override string FightText => "A burst of heat that damages shades. Melts ice.";
    public override string HelpText => "Warms people who are cold with fear. Melts ice.";
    public override Color Colour => new("ff5a4f");
    protected override float FightSeconds => 0.7f;
    protected override float FightCost => 12f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("fire");
        var at = angel.Centre + angel.Aim * 120f;
        mission.Effects.Burst(at, Colour, 26, 420f);
        mission.Effects.Ring(at, 150f, Colour);
        foreach (var shade in mission.ShadesNear(at, 150f))
            shade.Take(new Hit(20f * Power, 0f, angel.Centre, Id, Colour) { Push = 200f });
        mission.HitObstacles(at, 170f, Id);
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        var melted = mission.HitObstacles(angel.Centre + angel.Aim * 120f, 190f, Id);
        var people = mission.PeopleNear(angel.Centre, 260f).ToArray();
        if (!melted && people.Length == 0)
            return false;
        Sound.Play("warm");
        mission.Effects.Ring(angel.Centre, 260f, Colour);
        foreach (var person in people)
            person.Comfort(35f * Power);
        return true;
    }
}

public sealed class BluePencil : Pencil
{
    public override string Id => "blue";
    public override string Title => "Blue pencil";
    public override string FightText => "A bubble around her that stops shots.";
    public override string HelpText => "Puts the bubble around someone else and cheers them up.";
    public override Color Colour => new("4f8dff");
    protected override float FightSeconds => 6f;
    protected override float HelpSeconds => 3f;
    protected override float FightCost => 15f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("bubble");
        mission.Add(new Bubble(angel, 4f + 1.5f * Rank, 86f));
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        var person = mission.PersonInNeed(angel.Centre, 420f);
        if (person is null)
            return false;
        Sound.Play("bubble");
        mission.Add(new Bubble(person, 8f + 2f * Rank, 86f));
        person.Comfort(30f * Power);
        return true;
    }
}

public sealed class GreenPencil : Pencil
{
    public override string Id => "green";
    public override string Title => "Green pencil";
    public override string FightText => "Vines that hold shades still and soothe them.";
    public override string HelpText => "Grows a plant to climb, or a new bridge from the old one.";
    public override Color Colour => new("4fbf6a");
    protected override float FightSeconds => 2.2f;
    protected override float FightCost => 18f;

    protected override void Fight(AngelController angel, Mission mission)
    {
        Sound.Play("vines");
        mission.Effects.Ring(angel.Centre, 260f, Colour);
        foreach (var shade in mission.ShadesNear(angel.Centre, 260f))
        {
            shade.Take(new Hit(0f, 12f * Power, angel.Centre, Id, Colour) { Hold = 3f });
            mission.Effects.Thread(shade.Position + new Vector2(0f, 60f), shade.Position, Colour, 1f);
        }
    }

    protected override bool Help(AngelController angel, Mission mission)
    {
        Sound.Play("vines");
        if (!mission.MendBridgeNear(angel.GlobalPosition, 420f, Colour))
            mission.AddDrawing(new Drawing(DrawingKind.Plant, 8f + 2f * Rank) { Position = angel.GlobalPosition + new Vector2(angel.Facing * 90f, 0f) });
        return true;
    }
}
