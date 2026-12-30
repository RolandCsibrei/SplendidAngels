using System.Linq;
using Godot;
using SplendidAngels.Pets;
using SplendidAngels.Rules;
using SplendidAngels.Skills;
using SplendidAngels.World;

namespace SplendidAngels.Angels;

/// <summary>
/// Movement, health and skills shared by both angels. All differences come from <see cref="AngelStats"/>.
/// Without a mission, as in the test room, she can only move.
/// </summary>
public partial class AngelController : CharacterBody2D
{
    // Small grace periods that make jumps feel fair.
    private const float CoyoteSeconds = 0.1f;
    private const float JumpBufferSeconds = 0.12f;
    private const float ShortJumpFactor = 0.45f;

    private const float HurtSeconds = 0.9f;
    private const float HoldForShieldSeconds = 0.3f;

    [Export] public AngelStats Stats { get; set; } = null!;

    private AngelVisual _visual = null!;
    private float _coyoteLeft;
    private float _jumpBufferLeft;
    private float _dashLeft;
    private Vector2 _dashDirection;
    private bool _jumpRising;
    private float _hurtLeft;
    private float _callHeld = -1f;
    private AngelProgress _progress = new();

    public Stamina Stamina { get; private set; } = null!;
    public SplendourMeter Splendour { get; } = new();
    public Skill[] Skills { get; private set; } = [];
    public Mission? Mission { get; set; }
    public float Health { get; private set; }
    public float MaxHealth => Stats.MaxHealth + 25f * _progress.Rank("health");
    /// <summary>The middle of her body, where shots start and land.</summary>
    public Vector2 Centre => GlobalPosition + new Vector2(0f, -48f);
    public bool HasControl { get; set; } = true;
    public int Facing { get; private set; } = 1;
    public bool IsGliding { get; private set; }
    public bool IsDashing => _dashLeft > 0f;

    /// <summary>The last place she stood, used to put her back after a fall.</summary>
    public Vector2 LastSafePosition { get; private set; }

    public override void _Ready()
    {
        _visual = GetNode<AngelVisual>("Visual");
        LastSafePosition = GlobalPosition;
        Become(Stats);
    }

    /// <summary>
    /// Where she points: the held direction or the way she faces. A shade close to that line gets the aim,
    /// so that eight directions are enough to hit flying ones.
    /// </summary>
    public Vector2 Aim
    {
        get
        {
            var aim = HeldDirection() ?? new Vector2(Facing, 0f);
            var target = Mission?.ShadesNear(Centre, 720f)
                .Where(s => Mathf.Abs(aim.AngleTo(s.Position - Centre)) < 0.8f)
                .OrderBy(s => s.Position.DistanceTo(Centre) * (1f + Mathf.Abs(aim.AngleTo(s.Position - Centre))))
                .FirstOrDefault();
            return target is null ? aim : (target.Position - Centre).Normalized();
        }
    }

    /// <summary>Turns this body into the given angel, with full health and stamina.</summary>
    public void Become(AngelStats stats, AngelProgress? progress = null)
    {
        Stats = stats;
        _progress = progress ?? new AngelProgress();
        _visual.Stats = stats;
        _dashLeft = 0f;
        Skills = [.. stats.Skills.Select(SkillBook.Make)];
        ApplyUpgrades();
        Restore();
    }

    /// <summary>Called again when an upgrade is bought.</summary>
    public void ApplyUpgrades()
    {
        Stamina = new Stamina(Stats.MaxStamina + 20f * _progress.Rank("stamina"));
        foreach (var skill in Skills)
            skill.Rank = _progress.Rank(skill.Id);
    }

    public void Restore(float safeSeconds = 0f)
    {
        Health = MaxHealth;
        Stamina.Refill();
        _hurtLeft = safeSeconds;
    }

    public void Heal(float amount)
    {
        var before = Health;
        Health = Mathf.Min(MaxHealth, Health + amount);
        if (Health > before)
            Mission?.Effects.Say(Centre - new Vector2(0f, 70f), $"+{Health - before:0}", new Color("7fe39a"));
    }

    public void Hurt(float damage, Vector2 from, bool knockBack = true)
    {
        if (_hurtLeft > 0f || IsDashing || !HasControl || Mission is null || Health <= 0f)
            return;
        _hurtLeft = HurtSeconds;
        Health = Mathf.Max(0f, Health - damage);
        if (knockBack)
            Velocity = new Vector2(Mathf.Sign(Centre.X - from.X) * 380f, -280f);
        Sound.Play("hurt");
        Mission.Shake(9f);
        Mission.Effects.Burst(Centre, Stats.Heart, 10, 300f);
        if (Health <= 0f)
            Mission.Faint();
    }

    /// <summary>Health that drains while she stands in something nasty.</summary>
    public void Soak(float perSecond, float dt)
    {
        if (!HasControl || Health <= 0f)
            return;
        Health = Mathf.Max(0f, Health - perSecond * dt);
        if (Health <= 0f)
            Mission?.Faint();
    }

    public void ReturnToSafety()
    {
        GlobalPosition = LastSafePosition;
        Velocity = Vector2.Zero;
        _dashLeft = 0f;
        ResetPhysicsInterpolation();
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _hurtLeft = Mathf.Max(0f, _hurtLeft - dt);
        foreach (var skill in Skills)
            skill.Tick(dt);
        var run = HasControl ? Input.GetAxis("move_left", "move_right") : 0f;
        if (!Mathf.IsZeroApprox(run) && !IsDashing)
            Facing = run > 0f ? 1 : -1;

        UpdateGround(dt);

        if (HasControl && Input.IsActionJustPressed("dash") && !IsDashing && Stamina.TrySpend(Stats.DashCost))
            StartDash();

        if (IsDashing)
            Dash(dt);
        else
            RunAndJump(run, dt);

        if (HasControl && Mission is not null)
        {
            UseSkills(Mission);
            CallAnimal(Mission, dt);
        }

        MoveAndSlide();
        _visual.Pose(Facing, Velocity, IsOnFloor(), IsGliding, IsDashing);
        _visual.Modulate = _hurtLeft > 0f && Mathf.PosMod(_hurtLeft, 0.16f) < 0.08f ? new Color(1f, 1f, 1f, 0.45f) : Colors.White;
    }

    private void UseSkills(Mission mission)
    {
        var help = Input.IsActionPressed("help");
        for (var i = 0; i < Skills.Length; i++)
        {
            var action = $"skill_{i + 1}";
            // Quick skills repeat while the button is held.
            var wanted = Input.IsActionJustPressed(action) || (i == 0 && !help && Input.IsActionPressed(action));
            if (wanted && Skills[i].Use(this, mission, help))
                _visual.Act(Skills[i].Pose, Skills[i].Colour);
        }
    }

    /// <summary>A tap sends the animal out, and holding the button keeps it as a shield.</summary>
    private void CallAnimal(Mission mission, float dt)
    {
        if (Input.IsActionJustPressed("call_animal"))
        {
            if (Splendour.IsFull)
                _callHeld = 0f;
            else
                mission.Effects.Say(Centre - new Vector2(0f, 90f), "Not enough Splendour", new Color("ffe08a"));
        }
        if (_callHeld < 0f)
            return;
        _callHeld += dt;
        var asShield = _callHeld >= HoldForShieldSeconds;
        if (!asShield && Input.IsActionPressed("call_animal"))
            return;
        _callHeld = -1f;
        if (Splendour.TrySpendAll())
            mission.Add(Pet.Make(Stats.Animal, this, asShield, 12f + 3f * _progress.Rank("animal")));
    }

    /// <summary>The held direction, snapped to eight ways so a stick and a keyboard behave the same.</summary>
    private static Vector2? HeldDirection()
    {
        var aim = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        return aim.IsZeroApprox() ? null : Vector2.FromAngle(Mathf.Snapped(aim.Angle(), Mathf.Pi / 4f));
    }

    private void UpdateGround(float dt)
    {
        _jumpBufferLeft = HasControl && Input.IsActionJustPressed("jump") ? JumpBufferSeconds : _jumpBufferLeft - dt;
        if (!IsOnFloor())
        {
            _coyoteLeft -= dt;
            return;
        }
        _coyoteLeft = CoyoteSeconds;
        LastSafePosition = GlobalPosition;
        if (!IsDashing)
            Stamina.Recover(Stats.StaminaPerSecond, dt);
    }

    private void StartDash()
    {
        _dashDirection = HeldDirection() ?? new Vector2(Facing, 0f);
        Sound.Play("whoosh");
        _dashLeft = Stats.DashSeconds;
        _jumpRising = false;
        IsGliding = false;
    }

    private void Dash(float dt)
    {
        _dashLeft -= dt;
        Velocity = _dashDirection * (IsDashing ? Stats.DashSpeed : Stats.RunSpeed);
    }

    private void RunAndJump(float run, float dt)
    {
        var velocity = Velocity;
        var rate = Mathf.IsZeroApprox(run) ? Stats.Braking : Stats.Acceleration;
        velocity.X = Mathf.MoveToward(velocity.X, run * Stats.RunSpeed, rate * dt);

        if (_jumpBufferLeft > 0f && _coyoteLeft > 0f)
        {
            velocity.Y = -JumpMath.SpeedForHeight(Stats.JumpHeight, Stats.Gravity);
            _jumpBufferLeft = 0f;
            _coyoteLeft = 0f;
            _jumpRising = true;
            Sound.Play("jump");
        }
        else
        {
            velocity.Y = Mathf.Min(velocity.Y + Stats.Gravity * dt, Stats.MaxFallSpeed);
        }

        if (velocity.Y >= 0f)
            _jumpRising = false;
        if (_jumpRising && Input.IsActionJustReleased("jump"))
        {
            velocity.Y *= ShortJumpFactor;
            _jumpRising = false;
        }

        IsGliding = HasControl && Input.IsActionPressed("jump") && velocity.Y > 0f && !IsOnFloor()
            && Stamina.Drain(Stats.GlideCostPerSecond, dt);
        if (IsGliding)
            velocity.Y = Mathf.Min(velocity.Y, Stats.GlideFallSpeed);

        Velocity = velocity;
    }
}
