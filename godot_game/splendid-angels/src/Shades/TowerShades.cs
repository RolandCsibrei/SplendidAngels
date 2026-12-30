using Godot;
using SplendidAngels.Art;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Shades;

/// <summary>Loneliness: nearly invisible until you come close.</summary>
public partial class Fade : Shade
{
    private float _seen;
    private float _dash = 2f;
    private Vector2 _speed;

    public Fade() : base(60f, 34f, 13f) { }

    public override bool IsSmall => true;

    protected override void Act(float dt)
    {
        var offset = Angel.Centre - Position;
        _seen = Mathf.MoveToward(_seen, offset.Length() < 380f ? 1f : 0.12f, dt * 1.6f);
        _dash -= dt;
        if (_dash > 0f)
        {
            // Keeps a little distance, then rushes in.
            FlyTowards(Angel.Centre - offset.Normalized() * 300f + new Vector2(0f, Mathf.Sin(Age * 2f) * 60f), 190f, dt);
        }
        else if (_dash > -0.55f)
        {
            if (_speed == Vector2.Zero)
            {
                _speed = offset.Normalized() * 620f;
                Sound.Play("whoosh", 0.7f);
            }
            Position += _speed * dt;
        }
        else
        {
            _speed = Vector2.Zero;
            _dash = 2.8f;
        }
    }

    protected override void OnHit(Hit hit) => _seen = 1f;

    protected override void DrawBody()
    {
        var colour = new Color(0.55f, 0.6f, 0.78f, Mathf.Max(0.12f, _seen));
        var hem = new Vector2[15];
        for (var i = 0; i < 9; i++)
            hem[i] = new Vector2(30f - i * 7.5f, 34f + (i % 2 == 0 ? 10f : -4f) + Mathf.Sin(Age * 6f + i) * 4f);
        for (var i = 0; i < 6; i++)
            hem[9 + i] = new Vector2(-30f, 0f).Rotated(i * Mathf.Pi / 5f) + new Vector2(0f, -8f);
        this.Shape(hem, colour, 3f);
        DrawCircle(new Vector2(-10f, -10f), 6f, new Color(Pen.Ink, colour.A));
        DrawCircle(new Vector2(10f, -10f), 6f, new Color(Pen.Ink, colour.A));
        DrawArc(new Vector2(0f, 12f), 6f, Mathf.Pi, Mathf.Tau, 10, new Color(Pen.Ink, colour.A), 3f, true);
    }
}

/// <summary>Loneliness: a glowing screen that swallows music around it.</summary>
public partial class Hollow : Shade
{
    private const float QuietRange = 330f;
    private float _shoot = 2f;

    public Hollow() : base(90f, 46f, 8f) { }

    protected override bool OnFeet => true;

    public override bool SilencesAt(Vector2 at) => Position.DistanceTo(at) < QuietRange;

    protected override void Act(float dt)
    {
        _shoot -= dt;
        if (_shoot > 0f || Position.DistanceTo(Angel.Centre) > 820f)
            return;
        _shoot = 2.7f;
        Sound.Play("beam");
        Throw(Angel.Centre - Position, 430f, 11f, ShotStyle.Beam, new Color("8be9fd"));
    }

    protected override void DrawBody()
    {
        DrawCircle(Vector2.Zero, QuietRange, new Color(0.35f, 0.4f, 0.6f, 0.13f));
        DrawArc(Vector2.Zero, QuietRange, 0f, Mathf.Tau, 60, new Color(0.6f, 0.7f, 0.95f, 0.45f), 3f, true);
        Scribble(Vector2.Zero, 44f, new Color("2f3348"), 3, 0.15f);
        this.Shape(Pen.Box(-30f, -26f, 60f, 44f), new Color("0f172a"), 5f);
        var glow = 0.55f + 0.25f * Mathf.Sin(Age * 9f);
        DrawRect(new Rect2(-25f, -21f, 50f, 34f), new Color(0.4f, 0.85f, 0.95f, glow));
        DrawLine(new Vector2(-12f, -10f), new Vector2(-12f, -2f), Pen.Ink, 5f);
        DrawLine(new Vector2(12f, -10f), new Vector2(12f, -2f), Pen.Ink, 5f);
        DrawLine(new Vector2(-9f, 7f), new Vector2(9f, 7f), Pen.Ink, 4f);
    }
}
