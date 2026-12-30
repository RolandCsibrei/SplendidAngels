using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Art;
using SplendidAngels.Shades;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Pets;

/// <summary>An animal that joins for a while, either to fight or as a shield. It can tire but never die.</summary>
public abstract partial class Pet : Node2D, IShield
{
    private const int HitsBeforeTired = 14;
    private int _hits;
    private float _leaving;

    public bool AsShield { get; init; }
    public float Seconds { get; init; } = 12f;
    public AngelController Friend { get; init; } = null!;

    protected float Age { get; private set; }
    protected int Facing { get; set; } = 1;
    protected Mission Mission => Mission.Of(this);

    public static Pet Make(string id, AngelController owner, bool asShield, float seconds) => id switch
    {
        "kiwi" => new Kiwi { Friend = owner, AsShield = asShield, Seconds = seconds, Position = owner.GlobalPosition + new Vector2(owner.Facing * 70f, 0f), Facing = owner.Facing },
        "bruno" => new Bruno { Friend = owner, AsShield = asShield, Seconds = seconds, Position = owner.GlobalPosition + new Vector2(-owner.Facing * 260f, 0f), Facing = owner.Facing },
        _ => throw new System.ArgumentException($"Unknown animal: {id}"),
    };

    protected abstract void Act(float dt);
    protected abstract void DrawBody();
    protected abstract bool Covers(Vector2 at, float radius);

    public bool Stops(Vector2 at, float radius)
    {
        if (_leaving > 0f || !AsShield || !Covers(at, radius))
            return false;
        if (++_hits >= HitsBeforeTired)
            Leave();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        Age += dt;
        QueueRedraw();
        if (_leaving > 0f)
        {
            _leaving -= dt;
            Position += new Vector2(-Facing * 700f * dt, 0f);
            Modulate = new Color(1f, 1f, 1f, _leaving / 0.6f);
            if (_leaving <= 0f)
                QueueFree();
            return;
        }
        if (Age > Seconds)
            Leave();
        else if (Age > 0.45f)
            Act(dt);
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(Facing, 1f));
        DrawBody();
    }

    protected Shade? Strongest(float range) =>
        Mission.ShadesNear(Friend.Centre, range).OrderByDescending(s => s.Grip.Left).FirstOrDefault();

    private void Leave()
    {
        _leaving = 0.6f;
        Facing = -Facing;
        Mission.Effects.Hearts(Position + new Vector2(0f, -40f), new Color("ff8fb8"), 5);
    }
}

/// <summary>Kiwi: long white fur, a big ruff, grey-brown patches, dark ears and blue-grey eyes.</summary>
public partial class Kiwi : Pet
{
    private static readonly Color Fur = new("fbfaf6");
    private static readonly Color Patch = new("a8998a");
    private Shade? _prey;
    private float _leap;
    private Vector2 _from;

    public override void _Ready() => Sound.Play("meow");

    protected override bool Covers(Vector2 at, float radius) => at.DistanceTo(Position + new Vector2(0f, -80f)) < 120f + radius;

    protected override void Act(float dt)
    {
        if (AsShield)
        {
            Mission.PushShades(Position + new Vector2(0f, -80f), 120f, 380f);
            return;
        }
        if (_prey is null || !IsInstanceValid(_prey) || _prey.IsGone)
        {
            _prey = Strongest(900f);
            (_leap, _from) = (0f, Position);
            if (_prey is null)
                Position = Position.Lerp(Friend.GlobalPosition + new Vector2(-Friend.Facing * 80f, 0f), 1f - Mathf.Exp(-5f * dt));
            return;
        }
        Facing = _prey.Position.X > Position.X ? 1 : -1;
        _leap += dt / 0.55f;
        var goal = _prey.Position + new Vector2(0f, 20f);
        Position = _from.Lerp(goal, Mathf.Min(1f, _leap)) - new Vector2(0f, Mathf.Sin(Mathf.Min(1f, _leap) * Mathf.Pi) * 130f);
        if (_leap < 1f)
            return;
        Sound.Play("claw");
        Mission.Effects.Burst(goal, Fur, 8, 260f);
        var prey = _prey;
        _prey = null;
        (_leap, _from) = (0f, Position);
        prey.Take(new Hit(15f, 0f, Position, "kiwi", Fur) { Push = 160f });
    }

    protected override void DrawBody()
    {
        if (Age < 0.45f)
        {
            // Bursts out of a paper bag.
            this.Shape([new(-34f, 0f), new(-38f, -56f), new(-20f, -64f), new(0f, -54f), new(22f, -66f), new(38f, -56f), new(34f, 0f)], new Color("c9a26b"));
            Face(new Vector2(0f, -58f - Age * 60f), 0.8f);
            return;
        }
        if (AsShield)
        {
            for (var i = 0; i < 22; i++)
            {
                var at = Vector2.FromAngle(i * Mathf.Tau / 22f) * (104f + 6f * Mathf.Sin(Age * 6f + i * 2f));
                this.Dot(at + new Vector2(0f, -84f), 24f, Fur, 3f);
            }
            DrawCircle(new Vector2(0f, -84f), 106f, Fur);
            for (var i = 0; i < 26; i++)
            {
                var at = new Vector2((Pen.Noise(i) - 0.5f) * 170f, -84f + (Pen.Noise(i + 50) - 0.5f) * 160f);
                DrawArc(at, 12f, 0.3f, 2.2f, 8, new Color("ddd8cc"), 3f, true);
            }
            Face(new Vector2(20f, -92f), 1.5f);
            return;
        }
        var stretch = Mathf.Sin(Age * 14f) * 8f;
        for (var i = 0; i < 6; i++)
            this.Dot(new Vector2(-38f - i * 9f, -38f - i * 9f + Mathf.Sin(Age * 5f + i * 0.6f) * 6f), 13f, Patch.Lerp(Fur, i / 6f), 2f);
        this.Limb(new Vector2(-22f, -18f), new Vector2(-26f - stretch, 0f), 10f, Fur);
        this.Limb(new Vector2(20f, -18f), new Vector2(26f + stretch, 0f), 10f, Fur);
        this.Shape(Pen.Oval(new Vector2(-4f, -32f), 38f, 24f), Fur);
        for (var i = 0; i < 7; i++)
            this.Dot(new Vector2(24f, -42f) + Vector2.FromAngle(i * Mathf.Tau / 7f) * 17f, 11f, Fur, 2f);
        Face(new Vector2(28f, -54f), 1f);
    }

    private void Face(Vector2 at, float size)
    {
        var ear = new Color("4a4038");
        this.Shape([at + new Vector2(-20f, -8f) * size, at + new Vector2(-17f, -32f) * size, at + new Vector2(-4f, -18f) * size], ear);
        this.Shape([at + new Vector2(20f, -8f) * size, at + new Vector2(17f, -32f) * size, at + new Vector2(4f, -18f) * size], ear);
        this.Dot(at, 21f * size, Fur);
        DrawColoredPolygon(Pen.Oval(at + new Vector2(0f, -14f) * size, 13f * size, 6f * size), Patch);
        foreach (var side in new[] { -1f, 1f })
        {
            DrawCircle(at + new Vector2(side * 9f, -3f) * size, 7.5f * size, Patch);
            DrawCircle(at + new Vector2(side * 9f, -3f) * size, 4.6f * size, new Color("8fa9bd"));
            DrawCircle(at + new Vector2(side * 9f, -3f) * size, 2.2f * size, Pen.Ink);
            for (var i = -1; i <= 1; i++)
                DrawLine(at + new Vector2(side * 8f, 8f) * size, at + new Vector2(side * 27f, 7f + i * 5f) * size, new Color("cfc9bd"), 1.5f, true);
        }
        DrawColoredPolygon([at + new Vector2(-3.5f, 5f) * size, at + new Vector2(3.5f, 5f) * size, at + new Vector2(0f, 9f) * size], new Color("f29ab0"));
    }
}

/// <summary>Bruno: a red-and-white corgi with a long feathery tail and a blue bandana.</summary>
public partial class Bruno : Pet
{
    private static readonly Color Coat = new("d9843b");
    private static readonly Color White = new("fdf8ef");
    private float _herd;
    private float _orbit;

    public override void _Ready() => Sound.Play("bark");

    protected override bool Covers(Vector2 at, float radius) =>
        at.DistanceTo(Position + new Vector2(0f, -30f)) < 62f + radius || at.DistanceTo(Friend.Centre) < 60f + radius;

    protected override void Act(float dt)
    {
        if (AsShield)
        {
            _orbit += dt * 6f;
            var goal = Friend.GlobalPosition + new Vector2(Mathf.Cos(_orbit) * 120f, Mathf.Sin(_orbit) * 36f);
            Facing = Mathf.Sin(_orbit) < 0f ? 1 : -1;
            Position = Position.Lerp(goal, 1f - Mathf.Exp(-14f * dt));
            Mission.PushShades(Friend.Centre, 135f, 340f);
            return;
        }
        var flock = Mission.ShadesNear(Friend.Centre, 900f).ToArray();
        if (flock.Length == 0)
        {
            Position = Position.Lerp(Friend.GlobalPosition + new Vector2(-Friend.Facing * 90f, 0f), 1f - Mathf.Exp(-6f * dt));
            Facing = Friend.Facing;
            return;
        }
        // Runs around the group and presses it together in front of Dominique.
        var middle = flock.Aggregate(Vector2.Zero, (sum, s) => sum + s.Position) / flock.Length;
        _orbit += dt * 5f;
        Facing = Mathf.Sin(_orbit) < 0f ? 1 : -1;
        Position = Position.Lerp(middle + new Vector2(Mathf.Cos(_orbit) * 190f, 50f + Mathf.Sin(_orbit) * 60f), 1f - Mathf.Exp(-9f * dt));
        foreach (var shade in flock.Where(s => s.IsSmall))
            shade.Position = shade.Position.MoveToward(middle, 170f * dt);
        _herd -= dt;
        if (_herd > 0f)
            return;
        _herd = 0.7f;
        Sound.Play("bark", 1.2f);
        Mission.Effects.Ring(middle, 230f, new Color("7fc8ff"));
        foreach (var shade in flock.Where(s => s.Position.DistanceTo(middle) < 260f))
            shade.Take(new Hit(0f, 9f, Position, "bruno", new Color("7fc8ff")) { Hold = 0.25f });
    }

    protected override void DrawBody()
    {
        var run = Mathf.Sin(Age * 22f) * 9f;
        var wag = Mathf.Sin(Age * 18f) * 14f;
        // The long feathery tail.
        for (var i = 0; i < 7; i++)
            this.Dot(new Vector2(-40f - i * 9f, -34f - i * 7f + wag * i / 7f), 10f - Mathf.Abs(i - 3f), i > 4 ? White : Coat, 2f);
        this.Limb(new Vector2(-24f, -14f), new Vector2(-28f - run, 0f), 9f, White);
        this.Limb(new Vector2(-14f, -14f), new Vector2(-12f + run, 0f), 9f, White);
        this.Limb(new Vector2(16f, -14f), new Vector2(18f + run, 0f), 9f, White);
        this.Limb(new Vector2(26f, -14f), new Vector2(28f - run, 0f), 9f, White);
        this.Shape(Pen.Oval(new Vector2(0f, -26f), 42f, 18f), Coat);
        DrawColoredPolygon(Pen.Oval(new Vector2(4f, -16f), 32f, 7f), White);
        this.Shape([new(24f, -40f), new(48f, -34f), new(30f, -14f)], new Color("4f8dff"));
        this.Shape([new(24f, -62f), new(26f, -86f), new(38f, -66f)], Coat);
        this.Shape([new(42f, -66f), new(52f, -86f), new(54f, -62f)], Coat);
        this.Dot(new Vector2(40f, -54f), 18f, Coat);
        DrawColoredPolygon([new(38f, -70f), new(44f, -70f), new(50f, -46f), new(40f, -42f)], White);
        this.Shape(Pen.Oval(new Vector2(54f, -48f), 11f, 8f), White);
        DrawCircle(new Vector2(63f, -50f), 4f, Pen.Ink);
        DrawCircle(new Vector2(42f, -58f), 3f, Pen.Ink);
        DrawColoredPolygon(Pen.Oval(new Vector2(54f, -38f), 4f, 7f), new Color("ff7f94"));
    }
}
