using Godot;
using SplendidAngels.Art;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Shades;

/// <summary>Pollution: a slow lump that lobs sticky globs.</summary>
public partial class Sludge : Shade
{
    private float _lob = 1f;
    private float _turn = -1f;

    public Sludge() : base(75f, 42f, 10f) { }

    protected override bool OnFeet => true;

    protected override void Act(float dt)
    {
        var ahead = Position + new Vector2(_turn * 50f, 0f);
        if (Mission.HasGroundAt(ahead + new Vector2(0f, Radius + 20f)) && !Mission.StopsShots(ahead))
            Position += new Vector2(_turn * 60f * dt, 0f);
        else
            _turn = -_turn;
        _lob -= dt;
        var offset = Angel.Centre - Position;
        if (_lob > 0f || offset.Length() > 760f)
            return;
        _lob = 2.6f;
        Sound.Play("glob");
        // Aimed so the arc lands about where she stands.
        const float seconds = 1.05f, gravity = 1100f;
        var speed = new Vector2(offset.X / seconds, offset.Y / seconds - gravity * seconds / 2f);
        Throw(speed, speed.Length(), 12f, ShotStyle.Glob, new Color("7a8f3c"), 18f, gravity);
    }

    protected override void DrawBody()
    {
        var squash = 1f + 0.08f * Mathf.Sin(Age * 5f);
        var skin = new Color("5f6f34");
        this.Shape(Pen.Oval(new Vector2(0f, 14f), 50f * squash, 32f / squash), skin);
        this.Dot(new Vector2(-6f, -8f), 26f, skin.Lightened(0.08f), 0f);
        for (var i = 0; i < 4; i++)
        {
            var rise = Mathf.PosMod(Age * 0.7f + i * 0.25f, 1f);
            DrawArc(new Vector2(-28f + i * 18f, 10f - rise * 40f), 5f + 4f * rise, 0f, Mathf.Tau, 12, new Color(0.75f, 0.85f, 0.4f, 1f - rise), 3f, true);
        }
        Eyes(new Vector2(0f, -8f), 13f, 6f, new Color("c2410c"));
    }
}

/// <summary>Pollution: a drifting cloud that lets out rings of smoke.</summary>
public partial class Fume : Shade
{
    private Vector2 _home;
    private float _puff = 1.5f;

    public Fume() : base(65f, 46f, 8f) { }

    public override void _Ready() => _home = Position;

    protected override void Act(float dt)
    {
        FlyTowards(_home + new Vector2(Mathf.Sin(Age * 0.7f) * 190f, Mathf.Sin(Age * 1.5f) * 40f), 130f, dt);
        _puff -= dt;
        if (_puff > 0f || Position.DistanceTo(Angel.Centre) > 850f)
            return;
        _puff = 3.4f;
        Sound.Play("puff");
        for (var i = 0; i < 7; i++)
            Throw(Vector2.FromAngle(i * Mathf.Tau / 7f + Age), 210f, 9f, ShotStyle.Smoke, new Color("8d8896"), 17f);
    }

    protected override void DrawBody()
    {
        var smoke = new Color("6d6878");
        for (var i = 0; i < 6; i++)
        {
            var angle = i * Mathf.Tau / 6f + Age * 0.4f;
            this.Dot(new Vector2(Mathf.Cos(angle) * 34f, Mathf.Sin(angle) * 20f), 24f + 3f * Mathf.Sin(Age * 3f + i), smoke, 3f);
        }
        DrawCircle(Vector2.Zero, 34f, smoke);
        Eyes(new Vector2(0f, -2f), 14f, 6f, new Color("f59e0b"));
        DrawArc(new Vector2(0f, 18f), 9f, Mathf.Pi, Mathf.Tau, 12, Pen.Ink, 4f, true);
    }
}
