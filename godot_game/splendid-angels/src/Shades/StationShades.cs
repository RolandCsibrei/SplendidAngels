using Godot;
using SplendidAngels.Art;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Shades;

/// <summary>Bullying: a scrap of a torn message. Fast and small, and prefers frightened people to angels.</summary>
public partial class Murmur : Shade
{
    private Vector2 _home;
    private float _rest;

    public Murmur() : base(40f, 24f, 8f) { }

    public override bool IsSmall => true;

    public override void _Ready() => _home = Position;

    protected override void Act(float dt)
    {
        _rest -= dt;
        var bob = new Vector2(Mathf.Sin(Age * 2.3f + _home.X), Mathf.Cos(Age * 3.1f + _home.X)) * 70f;
        if (_rest > 0f)
        {
            FlyTowards(_home + bob + new Vector2(0f, -120f), 210f, dt);
            return;
        }
        var person = Mission.PersonInNeed(Position, 620f);
        var goal = person?.Centre ?? (Position.DistanceTo(Angel.Centre) < 780f ? Angel.Centre : _home + bob);
        FlyTowards(goal + bob * 0.35f, 285f, dt);
        if (person is not null && Position.DistanceTo(person.Centre) < 46f)
        {
            person.Frighten(12f);
            _rest = 1.8f;
        }
    }

    protected override void Touch()
    {
        base.Touch();
        _rest = 1.4f;
    }

    protected override void DrawBody()
    {
        var flap = Mathf.Sin(Age * 16f) * 14f;
        var paper = new Color("4b4660");
        this.Shape([new(-6f, 0f), new(-34f, -18f + flap), new(-22f, 8f)], paper.Lightened(0.15f));
        this.Shape([new(6f, 0f), new(34f, -18f + flap), new(22f, 8f)], paper.Lightened(0.15f));
        Scribble(Vector2.Zero, 17f, paper, 2);
        Eyes(new Vector2(0f, -2f), 7f, 4f, new Color("d6336c"));
    }
}

/// <summary>Bullying: armoured, and throws back whatever was last used on it.</summary>
public partial class Echo : Shade
{
    private Hit? _heard;
    private float _answer;
    private float _pace;
    private float _turn = 1f;

    public Echo() : base(85f, 44f, 12f) => Armoured = true;

    protected override bool OnFeet => true;

    protected override void Act(float dt)
    {
        _pace += dt;
        var offset = Angel.Centre.X - Position.X;
        if (Mathf.Abs(offset) < 700f)
            _turn = Mathf.Sign(offset);
        var step = new Vector2(_turn * 95f * dt, 0f);
        if (Mission.HasGroundAt(Position + new Vector2(_turn * 46f, Radius + 20f)) && !Mission.StopsShots(Position + new Vector2(_turn * 50f, 0f)))
            Position += step;
        else if (Mathf.Abs(offset) >= 700f)
            _turn = -_turn;

        if (_heard is not { } heard)
            return;
        _answer -= dt;
        if (_answer > 0f)
            return;
        _heard = null;
        Sound.Play("echo");
        Throw(Angel.Centre - Position, 520f, 12f, heard.Skill is "piano" or "violin" ? ShotStyle.Note : ShotStyle.Beam, heard.Colour);
    }

    protected override void OnHit(Hit hit)
    {
        if (_heard is not null)
            return;
        _heard = hit;
        _answer = 0.8f;
    }

    protected override void DrawBody()
    {
        var sway = Mathf.Sin(_pace * 7f) * 5f;
        this.Limb(new Vector2(-14f, 24f), new Vector2(-16f + sway, 44f), 12f, new Color("3f3b55"));
        this.Limb(new Vector2(14f, 24f), new Vector2(16f - sway, 44f), 12f, new Color("3f3b55"));
        Scribble(Vector2.Zero, 34f, new Color("54506e"), 3, 0.12f);
        if (Armoured)
        {
            DrawArc(Vector2.Zero, 41f, 0f, Mathf.Tau, 32, new Color("c9ccd6"), 9f, true);
            for (var i = 0; i < 8; i++)
                this.Dot(Vector2.FromAngle(i * Mathf.Tau / 8f) * 41f, 4f, new Color("eef0f5"), 2f);
        }
        // A mouth that opens before it answers.
        var open = _heard is null ? 3f : 14f;
        this.Shape(Pen.Oval(new Vector2(0f, 12f), 13f, open), _heard?.Colour ?? Pen.Ink);
        Eyes(new Vector2(0f, -10f), 12f, 5f, new Color("8a5cf6"));
    }
}

/// <summary>Bullying: a ring closing around one person. It has to be broken from outside.</summary>
public partial class Crowd : Shade
{
    private float _bite;

    public Crowd() : base(120f, 90f, 10f) { }

    protected override bool OnFeet => true;

    protected override void Act(float dt)
    {
        Radius = 96f + 26f * Mathf.Sin(Age * 1.4f);
        _bite -= dt;
        if (_bite > 0f || Position.DistanceTo(Angel.Centre) > 620f)
            return;
        _bite = 2.6f;
        Sound.Play("mutter");
        Throw(Angel.Centre - Position, 380f, 9f, ShotStyle.Scrap, new Color("e8e4d8"));
    }

    protected override void DrawBody()
    {
        for (var i = 0; i < 9; i++)
        {
            var at = Vector2.FromAngle(i * Mathf.Tau / 9f + Age * 0.5f) * Radius * 0.85f;
            Scribble(at, 24f, new Color("4d4763").Lightened(0.05f * (i % 3)), 2, 0.15f);
            // They all look inwards.
            var inward = -at.Normalized() * 9f;
            DrawCircle(at + inward + inward.Orthogonal() * 0.6f, 4f, new Color("ffd35c"));
            DrawCircle(at + inward - inward.Orthogonal() * 0.6f, 4f, new Color("ffd35c"));
        }
    }
}
