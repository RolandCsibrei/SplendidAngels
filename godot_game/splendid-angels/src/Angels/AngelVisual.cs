using Godot;

namespace SplendidAngels.Angels;

/// <summary>Placeholder drawn from simple shapes, coloured by <see cref="AngelStats"/>. The origin is between her feet.</summary>
[Tool]
public partial class AngelVisual : Node2D
{
    private static readonly Color Skin = new("f0c9ae");
    private static readonly Color Cloth = new("f7f4ee");
    private static readonly Color Plain = new("9a9aa2");

    private AngelStats? _stats;
    private bool _anonymous;
    private int _facing = 1;
    private bool _gliding;
    private bool _dashing;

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

    public void Show(int facing, bool gliding, bool dashing)
    {
        if (facing == _facing && gliding == _gliding && dashing == _dashing)
            return;
        (_facing, _gliding, _dashing) = (facing, gliding, dashing);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_stats is null)
            return;
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(_facing, 1f));

        if (_dashing)
            DrawRect(new Rect2(-90f, -62f, 70f, 26f), new Color(1f, 1f, 1f, 0.35f));
        DrawWings();

        if (_anonymous)
        {
            DrawCircle(new Vector2(0f, -74f), 22f, Plain);
            DrawRect(new Rect2(-22f, -74f, 44f, 74f), Plain);
            return;
        }

        // Hair behind the body: underside first, then the top colour.
        DrawRect(new Rect2(-23f, -78f, 24f, _stats.HairLength + 6f), _stats.HairUnderside);
        DrawRect(new Rect2(-20f, -78f, 26f, _stats.HairLength), _stats.Hair);

        DrawRect(new Rect2(-11f, -20f, 8f, 20f), _stats.Accent);
        DrawRect(new Rect2(3f, -20f, 8f, 20f), _stats.Accent);
        DrawColoredPolygon([new(-10f, -58f), new(10f, -58f), new(22f, -18f), new(-22f, -18f)], Cloth);
        DrawRect(new Rect2(-18f, -28f, 36f, 5f), _stats.Accent);
        DrawHeart(new Vector2(2f, -47f), _stats.Heart);

        DrawCircle(new Vector2(2f, -74f), 15f, Skin);
        DrawColoredPolygon([new(-16f, -72f), new(-14f, -88f), new(2f, -94f), new(16f, -86f), new(17f, -78f)], _stats.Hair);
        DrawCircle(new Vector2(9f, -73f), 2f, Colors.Black);
        DrawArc(new Vector2(0f, -102f), 11f, 0f, Mathf.Tau, 24, Colors.Gold, 3f);
    }

    private void DrawWings()
    {
        var colour = _anonymous ? Plain.Lightened(0.3f) : Colors.White;
        var tip = _gliding ? new Vector2(-62f, -82f) : new Vector2(-34f, -26f);
        DrawColoredPolygon([new(-6f, -58f), tip, new(-8f, -36f)], colour);
        if (_gliding)
            DrawColoredPolygon([new(6f, -58f), new(62f, -82f), new(8f, -36f)], colour);
    }

    private void DrawHeart(Vector2 at, Color colour)
    {
        DrawCircle(at + new Vector2(-3f, 0f), 3.6f, colour);
        DrawCircle(at + new Vector2(3f, 0f), 3.6f, colour);
        DrawColoredPolygon([at + new Vector2(-6.4f, 1.4f), at + new Vector2(6.4f, 1.4f), at + new Vector2(0f, 8f)], colour);
    }
}
