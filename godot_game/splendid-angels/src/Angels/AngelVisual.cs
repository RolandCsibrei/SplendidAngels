using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.Angels;

/// <summary>
/// Draws an angel from shapes, coloured by <see cref="AngelStats"/>, and animates her in code.
/// The origin is between her feet.
/// </summary>
[Tool]
public partial class AngelVisual : Node2D
{
    private static readonly Color Skin = new("f3cfb6");
    private static readonly Color Plain = new("9a9aa2");

    private AngelStats? _stats;
    private bool _anonymous;
    private int _facing = 1;
    private Vector2 _speed;
    private bool _grounded = true;
    private bool _gliding;
    private bool _dashing;
    private float _stride;
    private float _time;
    private float _wing;
    private float _sway;
    private string _pose = "";
    private float _poseLeft;
    private Color _poseColour;

    [Export]
    public AngelStats? Stats
    {
        get => _stats;
        set { _stats = value; QueueRedraw(); }
    }

    /// <summary>Hides who she is, to check that the angels feel different by movement alone.</summary>
    public bool Anonymous
    {
        get => _anonymous;
        set { _anonymous = value; QueueRedraw(); }
    }

    public void Pose(int facing, Vector2 speed, bool grounded, bool gliding, bool dashing) =>
        (_facing, _speed, _grounded, _gliding, _dashing) = (facing, speed, grounded, gliding, dashing);

    /// <summary>Shows a skill: "point", "violin", "piano" or "draw".</summary>
    public void Act(string pose, Color colour) => (_pose, _poseLeft, _poseColour) = (pose, 0.4f, colour);

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
            return;
        var dt = (float)delta;
        _time += dt;
        _poseLeft -= dt;
        _stride += Mathf.Abs(_speed.X) * dt * 0.026f;
        _wing = Mathf.MoveToward(_wing, _gliding ? 1f : _dashing ? 0.6f : 0f, dt * 7f);
        _sway = Mathf.Lerp(_sway, Mathf.Clamp(Mathf.Abs(_speed.X) / 600f, 0f, 1.6f), 1f - Mathf.Exp(-8f * dt));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_stats is null)
            return;
        var running = _grounded && Mathf.Abs(_speed.X) > 40f;
        var bob = running ? Mathf.Abs(Mathf.Sin(_stride)) * 4f : Mathf.Sin(_time * 2.4f) * 1.5f;
        var lean = _dashing ? 0.45f : running ? 0.1f : 0f;

        DrawSetTransform(Vector2.Zero, 0f, new Vector2(_facing, 1f));
        if (_dashing)
            for (var i = 0; i < 4; i++)
                DrawLine(new Vector2(-34f, -22f - i * 16f), new Vector2(-100f - 20f * (i % 2), -22f - i * 16f), new Color(1f, 1f, 1f, 0.55f), 4f, true);

        if (_anonymous)
        {
            DrawCircle(new Vector2(0f, -74f), 22f, Plain);
            DrawRect(new Rect2(-22f, -74f, 44f, 74f), Plain);
            return;
        }

        Legs(running);
        DrawSetTransform(new Vector2(0f, -bob), lean * _facing, new Vector2(_facing, 1f));
        Wing(-1f);
        LongHair();
        Arm(new Vector2(-7f, -56f), RestingHand(-1f, running), 0.12f);
        Coat();
        Head();
        Wing(1f);
        FrontArm(running);
        DrawArc(new Vector2(-1f, -109f + Mathf.Sin(_time * 3f) * 2f), 13f, 0f, Mathf.Tau, 28, new Color("ffd65c"), 4f, true);
    }

    private void Legs(bool running)
    {
        var trousers = _stats!.Trousers;
        for (var side = -1; side <= 1; side += 2)
        {
            var hip = new Vector2(side * 5f, -30f);
            Vector2 foot;
            if (!_grounded)
                foot = new Vector2(side * 7f - 6f, side < 0 ? -8f : -2f);
            else if (running)
                foot = new Vector2(Mathf.Sin(_stride + side * Mathf.Pi / 2f) * 20f, -4f - Mathf.Max(0f, Mathf.Cos(_stride + side * Mathf.Pi / 2f)) * 13f);
            else
                foot = new Vector2(side * 7f, -4f);
            var knee = (hip + foot) / 2f + new Vector2(running || !_grounded ? 6f : 1f, 0f);
            this.Limb(hip, knee, 9f, trousers);
            this.Limb(knee, foot, 8f, trousers);
            this.Shape([foot + new Vector2(-7f, -6f), foot + new Vector2(6f, -6f), foot + new Vector2(13f, 4f), foot + new Vector2(-7f, 4f)], _stats.Accent.Darkened(0.15f));
        }
    }

    private void Coat()
    {
        var coat = _stats!.Coat;
        var flare = 4f * _sway;
        this.Shape([new(-11f, -64f), new(11f, -64f), new(15f, -40f), new(19f, -22f), new(-20f - flare, -20f), new(-15f, -40f)], coat);
        // Stitched hem, belt and lapel.
        for (var i = 0; i < 6; i++)
            DrawLine(new Vector2(-15f + i * 6f, -25f), new Vector2(-12f + i * 6f, -25f), _stats.Accent, 2.5f, true);
        DrawLine(new Vector2(-14f, -40f), new Vector2(15f, -40f), _stats.Accent, 5f, true);
        DrawLine(new Vector2(3f, -63f), new Vector2(7f, -42f), coat.Darkened(0.18f), 2.5f, true);
        this.Heart(new Vector2(-3f, -54f), 5.5f, _stats.Heart);
    }

    private void LongHair()
    {
        var length = _stats!.HairLength;
        // Two layers, so the underside shows when it swings.
        Lock(new Vector2(-10f, -92f), length + 12f, 15f, _stats.HairUnderside, 1.25f);
        Lock(new Vector2(-8f, -94f), length + 4f, 17f, _stats.Hair, 1f);
    }

    private void Lock(Vector2 root, float length, float width, Color colour, float lag)
    {
        const int parts = 7;
        var points = new Vector2[parts * 2];
        for (var i = 0; i < parts; i++)
        {
            var t = i / (parts - 1f);
            var swing = (-_sway * 34f - 4f * Mathf.Sin(_time * 3f + t * 3f)) * t * lag * length / 70f;
            var lift = Mathf.Clamp(_speed.Y / 900f, -0.3f, 0.7f) * t * length * 0.6f;
            var at = root + new Vector2(swing - 4f * t, t * length - lift);
            var half = width * (0.62f + 0.38f * Mathf.Sin(t * Mathf.Pi)) * (t > 0.95f ? 0.35f : 1f);
            points[i] = at + new Vector2(-half, 0f);
            points[parts * 2 - 1 - i] = at + new Vector2(half * 0.8f, 0f);
        }
        if (Geometry2D.TriangulatePolygon(points).Length > 0)
            this.Shape(points, colour);
    }

    private void Head()
    {
        var hair = _stats!.Hair;
        this.Dot(new Vector2(2f, -80f), 16f, Skin);
        // Fringe and crown.
        this.Shape([new(-15f, -76f), new(-16f, -90f), new(-6f, -99f), new(8f, -98f), new(18f, -88f), new(18f, -81f), new(9f, -87f), new(1f, -83f), new(-7f, -86f), new(-10f, -74f)], hair);
        var blink = Mathf.PosMod(_time, 3.7f) < 0.12f;
        foreach (var x in new[] { 4f, 13f })
        {
            if (blink)
                DrawLine(new Vector2(x - 2.5f, -78f), new Vector2(x + 2.5f, -78f), Pen.Ink, 2f, true);
            else
                DrawColoredPolygon(Pen.Oval(new Vector2(x, -78f), 2.1f, 3.4f, 10), Pen.Ink);
        }
        DrawCircle(new Vector2(1f, -72f), 2.6f, new Color(1f, 0.55f, 0.6f, 0.55f));
        DrawArc(new Vector2(9f, -72.5f), 3.2f, 0.3f, Mathf.Pi - 0.3f, 8, new Color("a24b52"), 2f, true);
        if (_stats.Glasses)
        {
            DrawArc(new Vector2(4f, -78f), 5.4f, 0f, Mathf.Tau, 18, _stats.Accent.Darkened(0.2f), 1.8f, true);
            DrawArc(new Vector2(14f, -78f), 5f, 0f, Mathf.Tau, 18, _stats.Accent.Darkened(0.2f), 1.8f, true);
            DrawLine(new Vector2(-1f, -79f), new Vector2(-9f, -81f), _stats.Accent.Darkened(0.2f), 1.8f, true);
        }
        else
        {
            // A pencil tucked behind the ear.
            this.Limb(new Vector2(-14f, -88f), new Vector2(-1f, -92f), 3f, _stats.Accent, 1.5f);
        }
    }

    private void Wing(float side)
    {
        // The far wing is behind her and the near one in front, small when folded.
        var open = _wing;
        var root = new Vector2(-9f, -58f);
        var beat = open > 0.1f ? Mathf.Sin(_time * 11f) * 7f * open : 0f;
        for (var i = 0; i < 4; i++)
        {
            var folded = new Vector2(-14f - i * 3f, 8f + i * 7f);
            var spread = new Vector2((side < 0f ? -1f : -0.45f) * (62f - i * 9f), -44f + i * 17f + beat);
            var tip = root + folded.Lerp(spread, open);
            if (side > 0f && open < 0.05f)
                return;
            this.Limb(root, tip, 9f - i, side < 0f ? new Color("e9e6f2") : Colors.White, 2f);
        }
    }

    private Vector2 RestingHand(float side, bool running) => _gliding
        ? new Vector2(side * 24f, -66f)
        : new Vector2(running ? Mathf.Sin(_stride - side * Mathf.Pi / 2f) * 17f : side * 13f, -36f);

    private void Arm(Vector2 shoulder, Vector2 hand, float darker = 0f)
    {
        this.Limb(shoulder, hand, 8f, _stats!.Coat.Darkened(darker));
        this.Dot(hand, 4.5f, Skin, 2f);
    }

    private void FrontArm(bool running)
    {
        var shoulder = new Vector2(6f, -57f);
        if (_poseLeft <= 0f)
        {
            Arm(shoulder, RestingHand(1f, running));
            return;
        }
        var t = 1f - _poseLeft / 0.4f;
        switch (_pose)
        {
            case "violin":
                this.Shape(Pen.Oval(new Vector2(17f, -66f), 13f, 7f), new Color("b5652b"));
                this.Limb(new Vector2(28f, -67f), new Vector2(46f, -71f), 3f, new Color("4a2c17"), 1.5f);
                var bow = Mathf.Sin(t * Mathf.Pi * 2f) * 14f;
                DrawLine(new Vector2(14f + bow, -88f), new Vector2(26f + bow, -50f), Colors.White, 3f, true);
                Arm(shoulder, new Vector2(24f + bow, -56f));
                break;
            case "piano":
                for (var i = 0; i < 6; i++)
                    this.Shape(Pen.Box(18f + i * 9f, -56f + (i == (int)(t * 6f) ? 4f : 0f), 9f, 20f), Colors.White, 2f);
                DrawRect(new Rect2(24f, -56f, 5f, 11f), Pen.Ink);
                DrawRect(new Rect2(42f, -56f, 5f, 11f), Pen.Ink);
                Arm(shoulder, new Vector2(24f + t * 34f, -60f + 5f * Mathf.Sin(t * 20f)));
                break;
            case "draw":
                var stroke = new Vector2(34f, -58f) + Vector2.FromAngle(-2f + t * 4f) * 16f;
                this.Limb(stroke, stroke + new Vector2(16f, 10f), 5f, _poseColour, 2f);
                DrawArc(new Vector2(38f, -56f), 24f, -2f, -2f + t * 4f, 14, _poseColour, 5f, true);
                Arm(shoulder, stroke);
                break;
            default:
                Arm(shoulder, new Vector2(34f - t * 10f, -58f));
                break;
        }
    }
}
