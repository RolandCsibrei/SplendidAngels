using Godot;
using SplendidAngels.Angels;
using SplendidAngels.World;

namespace SplendidAngels.Skills;

/// <summary>One button with two uses: a fight use, and a help use while the help button is held.</summary>
public abstract class Skill
{
    private float _wait;
    private float _lastWait = 1f;

    public abstract string Id { get; }
    public abstract string Title { get; }
    public abstract string FightText { get; }
    public abstract string HelpText { get; }
    public abstract Color Colour { get; }
    public virtual bool IsMusic => false;
    /// <summary>The pose she holds while using it.</summary>
    public virtual string Pose => "point";

    protected abstract float FightSeconds { get; }
    protected virtual float HelpSeconds => 1.2f;
    protected virtual float FightCost => 0f;
    protected virtual float HelpCost => 15f;

    public int Rank { get; set; }
    protected float Power => 1f + 0.3f * Rank;
    public float WaitFraction => Mathf.Clamp(_wait / _lastWait, 0f, 1f);

    public void Tick(float dt) => _wait = Mathf.Max(0f, _wait - dt);

    /// <summary>Returns true if the skill was used.</summary>
    public bool Use(AngelController angel, Mission mission, bool help)
    {
        if (_wait > 0f)
            return false;
        if (IsMusic && mission.IsSilenced(angel.Centre))
        {
            Refuse(angel, mission, "Silenced!");
            return false;
        }
        var cost = help ? HelpCost : FightCost;
        if (angel.Stamina.Current < cost)
        {
            Refuse(angel, mission, "Out of breath");
            return false;
        }
        if (help && !Help(angel, mission))
        {
            Refuse(angel, mission, "Nobody to help here");
            return false;
        }
        if (!help)
            Fight(angel, mission);
        angel.Stamina.TrySpend(cost);
        _lastWait = _wait = help ? HelpSeconds : FightSeconds;
        return true;
    }

    protected abstract void Fight(AngelController angel, Mission mission);

    /// <summary>Returns false when there is nothing to do, which costs nothing.</summary>
    protected abstract bool Help(AngelController angel, Mission mission);

    private void Refuse(AngelController angel, Mission mission, string why)
    {
        _lastWait = _wait = 0.4f;
        mission.Effects.Say(angel.Centre + new Vector2(0f, -90f), why, Colors.White);
        Sound.Play("refuse");
    }
}
