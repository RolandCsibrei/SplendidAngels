using System.Linq;
using Godot;
using SplendidAngels.Art;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Shades;

/// <summary>Station Street's boss. It grows each time it reaches a frightened person.</summary>
public partial class Rumour : Shade
{
    private Vector2 _goal;
    private float _plan = 2f;
    private int _turn;
    private float _speed = 170f;

    public Rumour() : base(760f, 100f, 16f) { }

    public override bool IsBoss => true;
    public override string Title => "The Rumour";

    public override void _Ready() => _goal = Position;

    protected override void Act(float dt)
    {
        _plan -= dt;
        FlyTowards(_goal, _speed, dt);
        if (Mission.PersonInNeed(Position, Radius + 40f) is { } person && person.Spirit > 0f)
        {
            person.Frighten(100f);
            Radius = Mathf.Min(170f, Radius + 14f);
            Grip.Grow(45f);
            Sound.Play("grow");
            Mission.Effects.Say(Position - new Vector2(0f, Radius + 20f), "Did you hear...?", new Color("ffd35c"), 34f);
            Mission.Shake(12f);
        }
        if (_plan > 0f)
            return;
        _turn++;
        switch (_turn % 4)
        {
            case 0:
                _goal = Mission.PersonInNeed(Position, 2400f)?.Centre ?? Angel.Centre;
                (_speed, _plan) = (330f, 2.6f);
                Sound.Play("mutter", 0.6f);
                break;
            case 1:
                _goal = Angel.Centre + new Vector2(0f, -330f);
                (_speed, _plan) = (260f, 2f);
                break;
            case 2:
                var towards = Angel.Centre - Position;
                for (var i = -3; i <= 3; i++)
                    Throw(towards.Rotated(i * 0.2f), 400f, 10f, ShotStyle.Scrap, new Color("f4ead0"));
                Sound.Play("echo");
                _plan = 1.6f;
                break;
            default:
                if (Mission.Shades.Count(s => s is Murmur) < 4)
                    for (var i = -1; i <= 1; i += 2)
                        Mission.AddShade(new Murmur { Position = Position + new Vector2(i * 130f, 0f) }, false);
                _plan = 1.6f;
                break;
        }
    }

    protected override void DrawBody()
    {
        for (var i = 0; i < 10; i++)
        {
            var at = Vector2.FromAngle(i * 0.63f + Age * 0.8f) * Radius * (1.05f + 0.1f * Mathf.Sin(Age * 3f + i));
            DrawSetTransform(at, Age * 2f + i, Vector2.One);
            this.Shape(Pen.Box(-16f, -11f, 32f, 22f), new Color("efe6cf"));
            DrawLine(new Vector2(-9f, -2f), new Vector2(9f, -2f), Pen.Ink, 3f);
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        Scribble(Vector2.Zero, Radius * 0.9f, new Color("463a5e"), 5, 0.1f);
        Eyes(new Vector2(0f, -Radius * 0.25f), Radius * 0.32f, Radius * 0.13f, new Color("d6336c"));
        var open = Radius * (0.12f + 0.12f * Mathf.Abs(Mathf.Sin(Age * 9f)));
        this.Shape(Pen.Oval(new Vector2(0f, Radius * 0.3f), Radius * 0.42f, open), new Color("15101f"), 4f);
        for (var i = -2; i <= 2; i++)
            DrawLine(new Vector2(i * Radius * 0.14f, Radius * 0.3f - open * 0.8f), new Vector2(i * Radius * 0.14f, Radius * 0.3f - open * 0.3f), Colors.White, 6f);
    }
}

/// <summary>Part of the Smog fight: closing all of them makes the Smog show itself.</summary>
public partial class Chimney : Node2D
{
    private float _age;

    public bool IsOpen { get; private set; } = true;

    public void Close()
    {
        if (!IsOpen)
            return;
        IsOpen = false;
        Sound.Play("clang");
        Mission.Of(this).Effects.Burst(Position + new Vector2(0f, -170f), new Color("ffd35c"), 16, 300f);
    }

    public void Open() => IsOpen = true;

    public override void _Process(double delta)
    {
        _age += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (IsOpen)
            for (var i = 0; i < 5; i++)
            {
                var rise = Mathf.PosMod(_age * 0.5f + i * 0.2f, 1f);
                DrawCircle(new Vector2(Mathf.Sin(_age + i) * 16f * rise, -170f - rise * 170f), 18f + 34f * rise, new Color(0.38f, 0.36f, 0.42f, 0.8f * (1f - rise)));
            }
        this.Shape([new(-38f, 0f), new(-28f, -160f), new(28f, -160f), new(38f, 0f)], new Color("a4553f"), 5f);
        this.Shape(Pen.Box(-36f, -178f, 72f, 22f), IsOpen ? new Color("7c3f30") : new Color("cfd6df"), 5f);
        if (!IsOpen)
            this.Heart(new Vector2(0f, -100f), 14f, new Color("ff8fb8"));
    }
}

/// <summary>River Works' boss. It cannot be touched until its chimneys are closed.</summary>
public partial class Smog : Shade
{
    private const float OpenSeconds = 11f;
    private Vector2 _home;
    private float _shown;
    private float _attack = 2f;
    private int _turn;

    public Smog() : base(660f, 130f, 14f) { }

    public override bool IsBoss => true;
    public override string Title => _shown > 0f ? "The Smog" : "The Smog - close its chimneys!";
    protected override bool CanBeHit => _shown > 0f;

    public override void _Ready() => _home = Position;

    protected override void Act(float dt)
    {
        if (_shown > 0f)
        {
            _shown -= dt;
            if (_shown <= 0f)
                foreach (var chimney in Mission.Chimneys)
                    chimney.Open();
        }
        else if (Mission.Chimneys.All(c => !c.IsOpen))
        {
            _shown = OpenSeconds;
            Mission.Shake(14f);
            Sound.Play("grow", 0.7f);
            Mission.Effects.Say(Position, "The air is clearing!", Colors.White, 36f);
        }

        // Comes down within reach while it can be hit.
        var goal = _shown > 0f
            ? new Vector2(Mathf.Lerp(_home.X, Angel.Centre.X, 0.6f), Mission.GroundLevel - 230f)
            : _home + new Vector2(Mathf.Sin(Age * 0.6f) * 520f, 0f);
        FlyTowards(goal, 240f, dt);

        _attack -= dt;
        if (_attack > 0f)
            return;
        _turn++;
        _attack = _shown > 0f ? 2.1f : 2.7f;
        Sound.Play("puff", 0.7f);
        if (_turn % 2 == 0)
            for (var i = -2; i <= 2; i++)
                Throw(new Vector2(i * 0.45f, 1f), 300f, 10f, ShotStyle.Glob, new Color("7a8f3c"), 18f, 260f);
        else
            for (var i = 0; i < 8; i++)
                Throw(Vector2.FromAngle(i * Mathf.Tau / 8f + _turn), 230f, 9f, ShotStyle.Smoke, new Color("8d8896"), 18f);
    }

    protected override void DrawBody()
    {
        var alpha = _shown > 0f ? 1f : 0.55f;
        for (var i = 0; i < 9; i++)
        {
            var angle = i * Mathf.Tau / 9f + Age * 0.25f;
            this.Dot(new Vector2(Mathf.Cos(angle) * 108f, Mathf.Sin(angle) * 58f), 58f + 6f * Mathf.Sin(Age * 2f + i), new Color(0.4f, 0.38f, 0.45f, alpha), 4f);
        }
        DrawCircle(Vector2.Zero, 88f, new Color(0.4f, 0.38f, 0.45f, alpha));
        Eyes(new Vector2(0f, -18f), 40f, 14f, _shown > 0f ? new Color("ef4444") : new Color("f59e0b"));
        this.Shape(Pen.Oval(new Vector2(0f, 42f), 36f, 10f + 8f * Mathf.Abs(Mathf.Sin(Age * 3f))), new Color(0.12f, 0.1f, 0.15f, alpha), 4f);
    }
}

/// <summary>Tower Blocks' boss. It takes the music away and gives it back in turns.</summary>
public partial class Hush : Shade
{
    private float _phase;
    private float _attack = 2f;
    private int _turn;
    private Vector2 _goal;

    public Hush() : base(840f, 105f, 16f) { }

    public override bool IsBoss => true;
    public bool IsQuiet => _phase % 12f > 6.5f;
    public override string Title => IsQuiet ? "The Hush - music is silenced" : "The Hush";
    public override bool SilencesAt(Vector2 at) => Awake && IsQuiet;

    public override void _Ready() => _goal = Position;

    protected override void Act(float dt)
    {
        var wasQuiet = IsQuiet;
        _phase += dt;
        if (IsQuiet && !wasQuiet)
        {
            Sound.Play("hush");
            Mission.Effects.Ring(Position, 900f, new Color("8be9fd"));
            Mission.Effects.Say(Angel.Centre - new Vector2(0f, 120f), "Shhh.", new Color("8be9fd"), 38f);
        }
        FlyTowards(_goal, 230f, dt);
        _attack -= dt;
        if (_attack > 0f)
            return;
        _turn++;
        _goal = Angel.Centre + new Vector2(_turn % 2 == 0 ? 380f : -380f, -210f);
        _attack = 2f;
        switch (_turn % 3)
        {
            case 0:
                Sound.Play("beam", 0.8f);
                for (var i = 0; i < 12; i++)
                    Throw(Vector2.FromAngle(i * Mathf.Tau / 12f), 270f, 10f, ShotStyle.Beam, new Color("8be9fd"), 15f);
                break;
            case 1:
                Sound.Play("beam");
                for (var i = -1; i <= 1; i++)
                    Throw((Angel.Centre - Position).Rotated(i * 0.16f), 470f, 11f, ShotStyle.Beam, new Color("c4b5fd"));
                break;
            default:
                if (Mission.Shades.Count(s => s is Fade) < 2)
                    Mission.AddShade(new Fade { Position = Position + new Vector2(0f, 120f) }, false);
                break;
        }
    }

    protected override void DrawBody()
    {
        var cloak = new Vector2[24];
        for (var i = 0; i < 13; i++)
            cloak[i] = new Vector2(105f - i * 17.5f, 110f + (i % 2 == 0 ? 22f : -8f) + Mathf.Sin(Age * 4f + i) * 8f);
        for (var i = 0; i < 11; i++)
            cloak[13 + i] = new Vector2(-88f, 0f).Rotated(i * Mathf.Pi / 10f) + new Vector2(0f, -20f);
        this.Shape(cloak, IsQuiet ? new Color("1e2340") : new Color("39406b"), 6f);
        this.Shape(Pen.Oval(new Vector2(0f, -28f), 54f, 58f), new Color("e6ebf7"), 5f);
        DrawCircle(new Vector2(-20f, -36f), 11f, Pen.Ink);
        DrawCircle(new Vector2(20f, -36f), 11f, Pen.Ink);
        // A finger to its lips while the music is gone.
        DrawLine(new Vector2(-10f, 2f), new Vector2(10f, 2f), Pen.Ink, 4f, true);
        if (IsQuiet)
            this.Limb(new Vector2(18f, 60f), new Vector2(0f, -6f), 12f, new Color("e6ebf7"));
    }
}
