using Godot;

namespace SplendidAngels.World;

/// <summary>Anything that stops the shades' shots.</summary>
public interface IShield
{
    bool Stops(Vector2 at, float radius);
}
