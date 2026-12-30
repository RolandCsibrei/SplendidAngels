using Godot;
using SplendidAngels.Angels;
using SplendidAngels.Art;
using SplendidAngels.Rules;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Shades;

/// <summary>
/// One of the evils. It clings to someone and has a single Grip bar that damage and calm both lower.
/// Subclasses decide how it moves, attacks and looks.
/// </summary>
public abstract partial class Shade : Node2D
{
    protected const float WakeRange = 1150f;

    private float _tied;
    private Shade? _tiedTo;
    private float _flash;
    private float _barLeft;
    private Vector2 _knock;

    protected Shade(float grip, float radius, float touchDamage)
    {
        Grip = new GripMeter(grip);
        Radius = radius;
        TouchDamage = touchDamage;
    }

    public GripMeter Grip { get; }
    public float Radius { get; protected set; }
    public bool IsGone { get; private set; }
    public virtual bool IsBoss => false;
    /// <summary>Shown on the boss bar.</summary>
    public virtual string Title => "";
    /// <summary>Armour stops most damage, but not calm.</summary>
    public bool Armoured { get; protected set; }
    public virtual bool IsSmall => false;
    /// <summary>True for shades that walk instead of fly.</summary>
    protected virtual bool OnFeet => false;
    public virtual bool SilencesAt(Vector2 at) => false;

    protected float TouchDamage { get; init; }
    protected float Age { get; private set; }
    protected float Held { get; private set; }
    protected Mission Mission => Mission.Of(this);
    protected AngelController Angel => Mission.Angel;
    protected bool Awake { get; private set; }
    protected virtual bool CanBeHit => true;

    protected abstract void Act(float dt);
    protected abstract void DrawBody();

    /// <summary>Called for every hit that lands.</summary>
    protected virtual void OnHit(Hit hit) { }

    public void Take(Hit hit)
    {
        if (IsGone)
            return;
        if (!CanBeHit)
        {
            Sound.Play("ting", 0.9f);
            return;
        }
        var damage = hit.Damage;
        if (Armoured && hit.BreaksArmour)
        {
            Armoured = false;
            Sound.Play("shatter");
            Mission.Effects.Burst(Position, new Color("c9ccd6"), 18, 380f);
        }
        else if (Armoured && damage > 0f)
        {
            damage *= 0.3f;
            Sound.Play("ting");
        }
        Grip.Apply(damage, hit.Calm);
        _flash = 0.12f;
        _barLeft = 4f;
        Awake = true;
        if (!IsBoss)
        {
            Held = Mathf.Max(Held, hit.Hold);
            _knock += (Position - hit.From).Normalized() * hit.Push;
        }
        if (_tied > 0f && _tiedTo is { } other && IsInstanceValid(other) && !other.IsGone)
        {
            _tied = 0f; // Cleared first, so the shared hit does not bounce back.
            other._tied = 0f;
            other.Take(hit with { Damage = hit.Damage * 0.5f, Calm = hit.Calm * 0.5f, Push = 0f });
        }
        if (damage + hit.Calm >= 1f)
            Sound.Play(hit.Calm > damage ? "soothe" : "hit");
        OnHit(hit);
        if (!Grip.IsBroken)
            return;
        IsGone = true;
        Mission.Resolve(this);
        QueueFree();
    }

    /// <summary>Tied shades are slowed, and the next hit on one also reaches the other.</summary>
    public void TieTo(Shade other, float seconds)
    {
        (_tied, _tiedTo) = (seconds, other);
        (other._tied, other._tiedTo) = (seconds, this);
        Held = Mathf.Max(Held, 0.5f);
    }

    public void Shove(Vector2 from, float speed)
    {
        if (!IsBoss)
            _knock = (Position - from).Normalized() * speed;
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        Age += dt;
        _flash -= dt;
        _barLeft -= dt;
        _tied -= dt;
        Held = Mathf.Max(0f, Held - dt);
        Awake |= Position.DistanceTo(Angel.Centre) < WakeRange;
        var before = Position;
        if (Awake && Held <= 0f && !Mission.IsPaused)
            Act(_tied > 0f ? dt * 0.4f : dt);
        if (OnFeet)
            _knock.Y = 0f;
        Position += _knock * dt;
        // Shades on the ground are not pushed into walls or off the edge.
        if (OnFeet && (Mission.StopsShots(Position) || !Mission.HasGroundAt(Position + new Vector2(0f, Radius + 20f))))
            Position = before;
        _knock *= Mathf.Exp(-6f * dt);
        if (!IsBoss && Mission.BlocksShade(Position, Radius) && !Mission.BlocksShade(before, Radius))
            Position = before;
        // Flying ones float back out if they were pushed into the ground.
        if (!OnFeet && !IsBoss && Mission.StopsShots(Position))
            Position -= new Vector2(0f, 420f * dt);
        if (Held <= 0f && TouchDamage > 0f && Position.DistanceTo(Angel.Centre) < Radius + 30f)
            Touch();
        QueueRedraw();
    }

    protected virtual void Touch() => Angel.Hurt(TouchDamage, Position);

    protected void FlyTowards(Vector2 goal, float speed, float dt) =>
        Position += (goal - Position).LimitLength(1f) * speed * dt;

    protected void Throw(Vector2 aim, float speed, float damage, ShotStyle style, Color colour, float radius = 16f, float gravity = 0f) =>
        Mission.Add(new Shot
        {
            Position = Position + aim.Normalized() * Radius * 0.6f,
            Velocity = aim.Normalized() * speed,
            Damage = damage,
            Style = style,
            Colour = colour,
            Radius = radius,
            Gravity = gravity,
            Life = 6f,
        });

    public override void _Draw()
    {
        if (_flash > 0f)
            DrawCircle(Vector2.Zero, Radius * 1.25f, new Color(1f, 1f, 1f, 0.7f));
        DrawBody();
        if (Held > 0f)
            DrawArc(Vector2.Zero, Radius * 1.1f, Age * 3f, Age * 3f + 4.5f, 24, new Color("6fd487"), 5f, true);
        if (_barLeft > 0f && !IsBoss)
            DrawBar(new Vector2(-34f, -Radius - 26f), 68f, 9f);
    }

    /// <summary>What is left in the middle, damage from the left and calm from the right.</summary>
    private void DrawBar(Vector2 at, float width, float height)
    {
        DrawRect(new Rect2(at - new Vector2(2f, 2f), new Vector2(width + 4f, height + 4f)), Pen.Ink);
        DrawRect(new Rect2(at, new Vector2(width, height)), new Color("f2efe6"));
        DrawRect(new Rect2(at, new Vector2(width * Grip.Damage / Grip.Max, height)), new Color("ff5a6e"));
        var calm = width * Grip.Calm / Grip.Max;
        DrawRect(new Rect2(at + new Vector2(width - calm, 0f), new Vector2(calm, height)), new Color("5fb4ff"));
    }

    /// <summary>A living scribble: the look all shades share.</summary>
    protected void Scribble(Vector2 centre, float radius, Color colour, int loops = 4, float wildness = 0.22f)
    {
        DrawCircle(centre, radius * 0.86f, colour);
        for (var loop = 0; loop < loops; loop++)
        {
            var points = new Vector2[22];
            for (var i = 0; i < points.Length; i++)
            {
                var angle = i * Mathf.Tau / (points.Length - 1);
                var wobble = 1f + wildness * Mathf.Sin(angle * (3 + loop) + Age * (4f + loop) + loop * 2f);
                points[i] = centre + Vector2.FromAngle(angle + loop) * radius * wobble;
            }
            DrawPolyline(points, colour.Darkened(0.15f * loop), 4f, true);
        }
    }

    protected void Eyes(Vector2 centre, float spread, float size, Color colour)
    {
        var look = (Angel.Centre - Position).Normalized() * size * 0.5f;
        foreach (var side in new[] { -1f, 1f })
        {
            DrawCircle(centre + new Vector2(side * spread, 0f), size * 1.5f, Colors.White, true, -1f, true);
            DrawCircle(centre + new Vector2(side * spread, 0f) + look, size * 0.75f, colour, true, -1f, true);
        }
    }
}
