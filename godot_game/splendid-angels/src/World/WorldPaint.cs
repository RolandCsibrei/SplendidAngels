using System.Collections.Generic;
using Godot;

namespace SplendidAngels.World;

/// <summary>
/// Remembers which parts of the street are free, and by whom. The screen shader reads the mask:
/// red brings back ink lines, green brings back colour, and black stays drained.
/// </summary>
public partial class WorldPaint : CanvasLayer
{
    private const int CellSize = 20;

    private sealed class Spot
    {
        public Vector2 Centre;
        public float Radius, Target;
        public bool InColour;
    }

    private readonly List<Spot> _growing = [];
    private Image _image = null!;
    private ImageTexture _texture = null!;
    private ShaderMaterial _material = null!;
    private Vector2 _mapSize;

    public void Setup(Vector2 mapSize)
    {
        Layer = 1;
        _mapSize = mapSize;
        _image = Image.CreateEmpty(Mathf.CeilToInt(mapSize.X / CellSize), Mathf.CeilToInt(mapSize.Y / CellSize), false, Image.Format.Rgb8);
        _texture = ImageTexture.CreateFromImage(_image);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/World/world_paint.gdshader") };
        _material.SetShaderParameter("mask", _texture);
        _material.SetShaderParameter("map_size", mapSize);
        var screen = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(screen);
    }

    public void Spread(Vector2 centre, float radius, bool inColour) =>
        _growing.Add(new Spot { Centre = centre, Target = radius, InColour = inColour });

    public override void _Process(double delta)
    {
        var view = GetViewport().GetVisibleRect().Size;
        var origin = GetViewport().CanvasTransform.AffineInverse() * Vector2.Zero;
        _material.SetShaderParameter("view_origin", origin);
        _material.SetShaderParameter("view_size", view);
        if (_growing.Count == 0)
            return;
        foreach (var spot in _growing)
        {
            var before = spot.Radius;
            spot.Radius = Mathf.Min(spot.Target, spot.Radius + Mathf.Max(500f, spot.Target * 0.8f) * (float)delta);
            Fill(spot, before);
        }
        _growing.RemoveAll(s => s.Radius >= s.Target);
        _texture.Update(_image);
    }

    private void Fill(Spot spot, float before)
    {
        var colour = spot.InColour ? new Color(0f, 1f, 0f) : new Color(1f, 0f, 0f);
        var size = _image.GetSize();
        var top = Mathf.Max(0, (int)((spot.Centre.Y - spot.Radius) / CellSize));
        var bottom = Mathf.Min(size.Y - 1, (int)((spot.Centre.Y + spot.Radius) / CellSize));
        for (var y = top; y <= bottom; y++)
        {
            var dy = (y + 0.5f) * CellSize - spot.Centre.Y;
            var outer = spot.Radius * spot.Radius - dy * dy;
            if (outer <= 0f)
                continue;
            var reach = Mathf.Sqrt(outer);
            var done = before * before - dy * dy;
            var skip = done > 0f ? Mathf.Sqrt(done) - CellSize : -1f;
            Row(y, spot.Centre.X - reach, spot.Centre.X - Mathf.Max(0f, skip), colour, size.X);
            Row(y, spot.Centre.X + Mathf.Max(0f, skip), spot.Centre.X + reach, colour, size.X);
        }
    }

    private void Row(int y, float from, float to, Color colour, int width)
    {
        var x0 = Mathf.Clamp((int)(from / CellSize), 0, width - 1);
        var x1 = Mathf.Clamp((int)(to / CellSize), 0, width - 1);
        _image.FillRect(new Rect2I(x0, y, x1 - x0 + 1, 1), colour);
    }
}
