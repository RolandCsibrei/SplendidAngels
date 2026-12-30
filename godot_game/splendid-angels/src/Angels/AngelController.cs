using Godot;
using SplendidAngels.Rules;

namespace SplendidAngels.Angels;

/// <summary>Movement shared by both angels. All differences come from <see cref="AngelStats"/>.</summary>
public partial class AngelController : CharacterBody2D
{
    // Small grace periods that make jumps feel fair.
    private const float CoyoteSeconds = 0.1f;
    private const float JumpBufferSeconds = 0.12f;
    private const float ShortJumpFactor = 0.45f;

    [Export] public AngelStats Stats { get; set; } = null!;

    private AngelVisual _visual = null!;
    private float _coyoteLeft;
    private float _jumpBufferLeft;
    private float _dashLeft;
    private Vector2 _dashDirection;
    private bool _jumpRising;

    public Stamina Stamina { get; private set; } = null!;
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

    /// <summary>Turns this body into the given angel, with full stamina.</summary>
    public void Become(AngelStats stats)
    {
        Stats = stats;
        Stamina = new Stamina(stats.MaxStamina);
        _dashLeft = 0f;
        _visual.Stats = stats;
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
        var run = Input.GetAxis("move_left", "move_right");
        if (!Mathf.IsZeroApprox(run) && !IsDashing)
            Facing = run > 0f ? 1 : -1;

        UpdateGround(dt);

        if (Input.IsActionJustPressed("dash") && !IsDashing && Stamina.TrySpend(Stats.DashCost))
            StartDash();

        if (IsDashing)
            Dash(dt);
        else
            RunAndJump(run, dt);

        MoveAndSlide();
        _visual.Show(Facing, IsGliding, IsDashing);
    }

    private void UpdateGround(float dt)
    {
        _jumpBufferLeft = Input.IsActionJustPressed("jump") ? JumpBufferSeconds : _jumpBufferLeft - dt;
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
        var aim = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        // Snap to eight directions so a stick and a keyboard dash the same way.
        _dashDirection = aim.IsZeroApprox()
            ? new Vector2(Facing, 0f)
            : Vector2.FromAngle(Mathf.Snapped(aim.Angle(), Mathf.Pi / 4f));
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

        IsGliding = Input.IsActionPressed("jump") && velocity.Y > 0f && !IsOnFloor()
            && Stamina.Drain(Stats.GlideCostPerSecond, dt);
        if (IsGliding)
            velocity.Y = Mathf.Min(velocity.Y, Stats.GlideFallSpeed);

        Velocity = velocity;
    }
}
