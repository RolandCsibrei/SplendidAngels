using Godot;
using SplendidAngels.Art;
using SplendidAngels.Rules;
using SplendidAngels.World;

namespace SplendidAngels.People;

public enum PersonMood
{
    /// <summary>Cowering, and needs help.</summary>
    Afraid,
    Helped,
    /// <summary>Held inside a shade.</summary>
    Held,
    /// <summary>Freed by a destroyed shade, and running home.</summary>
    Fleeing,
    /// <summary>Freed by a calmed shade, and staying to help.</summary>
    Helper,
}

/// <summary>Someone who lives in the city. The origin is between their feet.</summary>
public partial class Person(int seed, PersonMood mood) : Node2D
{
    private const float HelperRange = 90f;
    private static readonly Color[] Skins = [new("f3cfb3"), new("d9a47c"), new("a86f4c"), new("7a4c34"), new("f7dcc6")];
    private static readonly Color[] Clothes = [new("e2725b"), new("5b8def"), new("61b27c"), new("f0b94a"), new("a678d1"), new("ef8fb1")];
    private static readonly Color[] Hairs = [new("2d2320"), new("6b4226"), new("c98d3f"), new("8c8c94"), new("b5482e")];

    private float _time = Pen.Noise(seed) * 10f;
    private float _recharge;
    private float _shaken;

    public Person() : this(0, PersonMood.Afraid) { }

    public PersonMood Mood { get; private set; } = mood;
    /// <summary>How they feel, from 0 (faded with fear) to 100 (helped).</summary>
    public float Spirit { get; private set; } = 40f;
    public Vector2 Centre => GlobalPosition + new Vector2(0f, -42f);
    public bool NeedsHelp => Mood == PersonMood.Afraid;

    public void Comfort(float amount)
    {
        if (!NeedsHelp)
            return;
        Spirit = Mathf.Min(100f, Spirit + amount);
        var mission = Mission.Of(this);
        mission.Effects.Hearts(Centre, new Color("ff8fb8"), 4);
        if (Spirit < 100f)
            return;
        Mood = PersonMood.Helped;
        mission.PersonHelped(this);
    }

    /// <summary>Shades frighten people, but nobody is ever lost for good.</summary>
    public void Frighten(float amount)
    {
        if (!NeedsHelp || _shaken > 0f)
            return;
        _shaken = 0.8f;
        Spirit = Mathf.Max(0f, Spirit - amount);
        Mission.Of(this).Effects.Burst(Centre, new Color("6f6b86"), 6, 150f);
    }

    /// <summary>Called when the shade holding this person lets go.</summary>
    public void Free(Ending ending) => Mood = ending == Ending.Calmed ? PersonMood.Helper : PersonMood.Fleeing;

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _time += dt;
        _shaken = Mathf.Max(0f, _shaken - dt);
        _recharge = Mathf.Max(0f, _recharge - dt);
        if (Mood == PersonMood.Fleeing)
        {
            Position += new Vector2(Seed % 2 == 0 ? 240f : -240f, 0f) * dt;
            Modulate = new Color(Modulate, Modulate.A - dt * 0.6f);
            if (Modulate.A <= 0f)
                QueueFree();
        }
        else if (Mood == PersonMood.Helper && _recharge <= 0f)
        {
            Mission.Of(this).HelperTurn(this);
        }
        QueueRedraw();
    }

    /// <summary>Tries to do something kind for the angel. Returns false if she is too far away or does not need it.</summary>
    public bool TryHeal(Angels.AngelController angel)
    {
        if (angel.Centre.DistanceTo(Centre) > HelperRange || angel.Health >= angel.MaxHealth)
            return false;
        angel.Heal(25f);
        _recharge = 14f;
        return true;
    }

    private int Seed => seed;

    public override void _Draw()
    {
        var pick = Mathf.Abs(seed);
        var afraid = Mood is PersonMood.Afraid or PersonMood.Held;
        var fade = afraid ? 0.75f - 0.35f * (1f - Spirit / 100f) : 0f;
        Color Tint(Color c) => c.Lerp(new Color("83838f"), fade);
        var skin = Tint(Skins[pick % Skins.Length]);
        var clothes = Tint(Clothes[pick / 3 % Clothes.Length]);
        var hair = Tint(Hairs[pick / 7 % Hairs.Length]);
        var small = 0.82f + 0.25f * Pen.Noise(seed + 77);
        var shake = Mood == PersonMood.Afraid ? Mathf.Sin(_time * 34f) * 1.2f + (_shaken > 0f ? Mathf.Sin(_time * 60f) * 4f : 0f) : 0f;
        DrawSetTransform(new Vector2(shake, 0f), 0f, new Vector2(small, small));

        if (afraid)
        {
            // Sitting, knees up, arms around them.
            this.Limb(new Vector2(6f, -4f), new Vector2(24f, -24f), 9f, Tint(new Color("4a5068")));
            this.Limb(new Vector2(24f, -24f), new Vector2(30f, -4f), 9f, Tint(new Color("4a5068")));
            this.Shape([new(-14f, -2f), new(-10f, -38f), new(10f, -38f), new(14f, -2f)], clothes);
            this.Limb(new Vector2(4f, -30f), new Vector2(26f, -20f), 7f, clothes);
            Head(new Vector2(4f, -50f), skin, hair, false);
        }
        else
        {
            var run = Mood == PersonMood.Fleeing ? Mathf.Sin(_time * 16f) * 12f : 0f;
            var hop = Mood == PersonMood.Fleeing ? 0f : Mathf.Abs(Mathf.Sin(_time * 3f)) * 3f;
            this.Limb(new Vector2(-5f, -28f), new Vector2(-6f + run, 0f), 9f, new Color("4a5068"));
            this.Limb(new Vector2(5f, -28f), new Vector2(6f - run, 0f), 9f, new Color("4a5068"));
            this.Shape([new(-13f, -24f - hop), new(-10f, -60f - hop), new(10f, -60f - hop), new(13f, -24f - hop)], clothes);
            var wave = Mathf.Sin(_time * 8f) * 8f;
            this.Limb(new Vector2(10f, -54f - hop), new Vector2(24f, -76f - hop + wave * 0.4f), 7f, clothes);
            this.Limb(new Vector2(-10f, -54f - hop), new Vector2(-18f, -34f - hop), 7f, clothes);
            Head(new Vector2(0f, -74f - hop), skin, hair, true);
            if (Mood == PersonMood.Helper)
            {
                this.Heart(new Vector2(0f, -112f + Mathf.Sin(_time * 3f) * 4f), 9f, _recharge > 0f ? new Color("9a9aa8") : new Color("ff6f9f"));
            }
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        if (Mood == PersonMood.Afraid)
        {
            DrawRect(new Rect2(-26f, -92f, 52f, 9f), Pen.Ink);
            DrawRect(new Rect2(-24f, -90f, 48f * Spirit / 100f, 5f), new Color("ff8fb8"));
        }
    }

    private void Head(Vector2 at, Color skin, Color hair, bool happy)
    {
        this.Dot(at, 14f, skin);
        DrawArc(at + new Vector2(0f, -2f), 12f, Mathf.Pi, Mathf.Tau, 14, hair, 9f, true);
        DrawCircle(at + new Vector2(2f, 0f), 1.8f, Pen.Ink);
        DrawCircle(at + new Vector2(9f, 0f), 1.8f, Pen.Ink);
        if (happy)
            DrawArc(at + new Vector2(5f, 3f), 4f, 0.2f, Mathf.Pi - 0.2f, 8, Pen.Ink, 2f, true);
        else
            DrawArc(at + new Vector2(5f, 9f), 4f, Mathf.Pi + 0.3f, Mathf.Tau - 0.3f, 8, Pen.Ink, 2f, true);
    }
}
