using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SplendidAngels.Angels;
using SplendidAngels.People;
using SplendidAngels.Rules;
using SplendidAngels.Shades;
using SplendidAngels.Skills;
using SplendidAngels.Ui;

namespace SplendidAngels.World;

/// <summary>
/// Builds a street from its map file and is the meeting point of everything in it:
/// skills ask it who is near, and shades and people tell it when something happens to them.
/// </summary>
public partial class Mission : Node2D
{
    private const float XpPerShade = 10f, XpPerBoss = 100f, XpPerPerson = 10f, XpPerRepair = 5f, XpPerSketch = 5f, XpForFinishing = 30f;
    private const int MostDrawings = 3;
    private const float PoolDamage = 14f;

    private static Mission? _current;

    private readonly CanvasLayer _actors = new() { Layer = 2, FollowViewportEnabled = true };
    private readonly WorldPaint _paint = new();
    private readonly GameCamera _camera = new();
    private readonly List<Obstacle> _obstacles = [];
    private readonly List<Drawing> _drawings = [];
    private readonly List<Person> _people = [];
    private readonly List<Shade> _shades = [];
    private readonly HashSet<Shade> _required = [];
    private readonly Dictionary<Shade, Person> _heldBy = [];
    private readonly List<(Vector2 At, string Text)> _signs = [];
    private readonly MissionResult _result = new();

    private MissionMap _map = null!;
    private MissionHud _hud = null!;
    private GameState _state = null!;
    private AngelProgress _progress = null!;
    private bool _over;
    private float _bossGone = -1f;
    private Ending _bossEnding;
    private int _peopleSeed;

    public AngelController Angel { get; private set; } = null!;
    public Effects Effects { get; } = new() { ZIndex = 20 };
    public IReadOnlyList<Shade> Shades => _shades;
    public List<Chimney> Chimneys { get; } = [];
    public Vector2 WakeAt { get; set; }
    public float GroundLevel { get; private set; }
    public int ShadesLeft => _required.Count;
    public int PeopleLeft => _people.Count(p => p.NeedsHelp);
    public bool IsBossFight { get; private set; }
    public bool IsClear => _required.Count == 0;
    public bool IsPaused => _over;
    public AngelProgress Progress => _progress;
    public MissionResult Result => _result;

    public static Mission Of(Node _) => _current ?? throw new InvalidOperationException("No mission is running.");

    public override void _EnterTree() => _current = this;

    public override void _ExitTree()
    {
        if (_current == this)
            _current = null;
    }

    public override void _Ready()
    {
        _state = GameState.Of(this);
        _progress = _state.ProgressOf(_state.Chosen);
        _map = new MissionMap(FileAccess.GetFileAsString($"res://data/missions/{_state.CurrentMission}.txt"));
        var district = MissionList.DistrictOf(_state.CurrentMission).Id;
        var size = new Vector2(_map.Width, _map.Height) * TileField.Tile;

        var backdrop = new Backdrop();
        backdrop.Setup(district);
        AddChild(backdrop);
        var scenery = new Scenery();
        scenery.Setup(_map, district);
        AddChild(scenery);
        var tiles = new TileField();
        tiles.Setup(_map, district);
        AddChild(tiles);
        _paint.Setup(size);
        AddChild(_paint);
        AddChild(_actors);

        Angel = GD.Load<PackedScene>("res://scenes/angels/angel.tscn").Instantiate<AngelController>();
        Angel.ZIndex = 5;
        BuildFromMap();
        _actors.AddChild(Angel);
        Angel.Mission = this;
        Angel.GlobalPosition = WakeAt;
        Angel.Become(_state.Chosen, _progress);
        _actors.AddChild(Effects);

        _camera.Target = Angel;
        AddChild(_camera);
        _camera.LimitTo(size);
        _camera.Jump();

        _hud = new MissionHud();
        AddChild(_hud);
        _hud.Setup(this);
        _hud.Announce(_map.Text("title"), _map.Text("intro"));
        Sound.Music(IsBossFight ? "boss" : district, Angel.Stats.Instrument);
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        _shades.RemoveAll(s => !IsInstanceValid(s) || s.IsGone);
        _drawings.RemoveAll(d => !IsInstanceValid(d) || d.IsQueuedForDeletion());
        _people.RemoveAll(p => !IsInstanceValid(p) || p.IsQueuedForDeletion());
        if (_over)
            return;

        if (Angel.GlobalPosition.Y > _map.Height * TileField.Tile + 200f)
        {
            Angel.ReturnToSafety();
            _camera.Jump();
            Angel.Hurt(10f, Angel.GlobalPosition, false);
        }
        if (TileAt(Angel.GlobalPosition - new Vector2(0f, 6f)) == '~')
            Angel.Soak(PoolDamage, dt);

        _hud.Hint = _signs.Where(s => s.At.DistanceTo(Angel.GlobalPosition) < 170f).Select(s => s.Text).FirstOrDefault("");

        if (_bossGone > 0f)
        {
            _bossGone -= dt;
            if (_bossGone <= 0f)
                Complete();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_over || !@event.IsActionPressed("pause"))
            return;
        GetViewport().SetInputAsHandled();
        AddChild(new PauseMenu());
    }

    // ---- Asked by skills, animals and shades ----

    public IEnumerable<Shade> ShadesNear(Vector2 at, float range) =>
        _shades.Where(s => !s.IsGone && s.Position.DistanceTo(at) < range + s.Radius).ToArray();

    public Shade? FirstShadeAt(Vector2 at, float radius) =>
        _shades.FirstOrDefault(s => !s.IsGone && s.Position.DistanceTo(at) < radius + s.Radius);

    public IEnumerable<Person> PeopleNear(Vector2 at, float range) =>
        _people.Where(p => p.NeedsHelp && p.Centre.DistanceTo(at) < range).ToArray();

    public Person? PersonInNeed(Vector2 at, float range) =>
        PeopleNear(at, range).OrderBy(p => p.Centre.DistanceTo(at)).FirstOrDefault();

    public bool IsSilenced(Vector2 at) => _shades.Any(s => !s.IsGone && s.SilencesAt(at));

    public bool HasGroundAt(Vector2 at) => TileAt(at) is '#' or '=' || _obstacles.Any(o => o.Blocks && o.Area.HasPoint(at));

    public bool StopsShots(Vector2 at) =>
        TileAt(at) == '#' || _drawings.Any(d => IsInstanceValid(d) && d.Barrier.HasPoint(at)) || _obstacles.Any(o => o.Blocks && o.Area.HasPoint(at));

    public bool BlocksShade(Vector2 at, float radius) =>
        _drawings.Any(d => IsInstanceValid(d) && d.Barrier.Size.X > 0f && d.Barrier.Grow(radius * 0.7f).HasPoint(at));

    public bool TryShield(Vector2 at, float radius)
    {
        if (!_actors.GetChildren().OfType<IShield>().Any(s => s.Stops(at, radius)))
            return false;
        Sound.Play("ting", 1.3f);
        return true;
    }

    /// <summary>A shade's shot at this place. Returns true if it reached someone.</summary>
    public bool HurtAt(Vector2 at, float radius, float damage)
    {
        if (Angel.Centre.DistanceTo(at) < radius + 28f || Angel.Centre.DistanceTo(at + new Vector2(0f, -24f)) < radius + 24f)
        {
            Angel.Hurt(damage, at);
            return true;
        }
        if (PersonInNeed(at, radius + 24f) is not { } person)
            return false;
        person.Frighten(damage);
        return true;
    }

    public void PushShades(Vector2 from, float radius, float speed)
    {
        foreach (var shade in ShadesNear(from, radius))
            shade.Shove(from, speed);
    }

    /// <summary>Opens cracked walls and closes chimneys. Returns true if there was one to act on.</summary>
    public bool HitObstacles(Vector2 at, float radius, string skill)
    {
        var reached = false;
        foreach (var chimney in Chimneys.Where(c => c.IsOpen && new Rect2(c.Position + new Vector2(-40f, -180f), new Vector2(80f, 180f)).Grow(radius).HasPoint(at)))
        {
            chimney.Close();
            reached = true;
        }
        if (skill is not ("violin" or "red"))
            return reached;
        foreach (var wall in _obstacles.Where(o => o.Kind == ObstacleKind.Cracked && !o.IsDone && o.Area.Grow(radius).HasPoint(at)))
        {
            wall.Finish(Colors.White);
            Sound.Play("shatter");
            Effects.Burst(wall.Area.GetCenter(), new Color("d9f4ff"), 24, 480f);
            Shake(8f);
            reached = true;
        }
        return reached;
    }

    public bool MendBridgeNear(Vector2 at, float range, Color colour)
    {
        var bridge = _obstacles.Where(o => o.Kind == ObstacleKind.Bridge && !o.IsDone && Distance(o.Area, at) < range)
            .OrderBy(o => Distance(o.Area, at)).FirstOrDefault();
        if (bridge is null)
            return false;
        bridge.Finish(colour);
        Splendour(SplendourMeter.ForPerson);
        GainXp(XpPerRepair, bridge.Area.GetCenter());
        Effects.Say(bridge.Area.GetCenter() - new Vector2(0f, 60f), "Bridge mended", Colors.White);
        return true;
    }

    // ---- Things that appear ----

    public void Add(Node2D thing) => _actors.AddChild(thing);

    /// <summary>Shades that a boss calls do not have to be cleared.</summary>
    public void AddShade(Shade shade, bool required = true)
    {
        shade.ZIndex = 3;
        _shades.Add(shade);
        if (required)
            _required.Add(shade);
        _actors.AddChild(shade);
    }

    public void AddDrawing(Drawing drawing)
    {
        _drawings.RemoveAll(d => !IsInstanceValid(d) || d.IsQueuedForDeletion());
        while (_drawings.Count >= MostDrawings)
        {
            _drawings[0].QueueFree();
            _drawings.RemoveAt(0);
        }
        _drawings.Add(drawing);
        _actors.AddChild(drawing);
    }

    public void Shake(float strength) => _camera.Shake(strength);

    // ---- Things that happen ----

    public void Resolve(Shade shade)
    {
        var ending = shade.Grip.Ending;
        var calmed = ending == Ending.Calmed;
        _shades.Remove(shade);
        _required.Remove(shade);
        if (calmed)
            _result.Calmed++;
        else
            _result.Destroyed++;
        Sound.Play(calmed ? "freed_calm" : "freed_fight");
        Effects.Burst(shade.Position, calmed ? new Color("9fe0ff") : new Color("2b2638"), shade.IsBoss ? 70 : 20, shade.IsBoss ? 900f : 420f);
        if (calmed)
            Effects.Hearts(shade.Position, new Color("ff8fb8"), 7);
        Splendour(SplendourMeter.ForShade);
        GainXp(shade.IsBoss ? XpPerBoss : XpPerShade, shade.Position);
        _paint.Spread(shade.Position, shade.IsBoss ? 9000f : 620f, Angel.Stats.PaintsInColour);

        if (!_heldBy.Remove(shade, out var person))
        {
            person = new Person(NextSeed(), PersonMood.Held) { Position = GroundBelow(shade.Position) };
            AddPerson(person);
        }
        person.Free(ending);
        if (calmed)
            OpenShortcut(person);

        if (shade.IsBoss)
            EndBossFight(ending);
        else if (IsClear && !IsBossFight)
            _hud.Announce("The street is free", "Go to the shining gate.");
    }

    public void PersonHelped(Person person)
    {
        _result.PeopleHelped++;
        Sound.Play("helped");
        Splendour(SplendourMeter.ForPerson);
        GainXp(XpPerPerson, person.Centre);
        _paint.Spread(person.Centre, 460f, Angel.Stats.PaintsInColour);
    }

    /// <summary>What a freed person does while they wait for her.</summary>
    public void HelperTurn(Person person)
    {
        if (!person.TryHeal(Angel))
            return;
        Sound.Play("helped", 1.2f);
        Effects.Hearts(Angel.Centre, new Color("7fe39a"), 5);
    }

    public void FoundSketch(Sketch sketch)
    {
        _result.Sketches++;
        Sound.Play("sketch");
        Effects.Burst(sketch.Position, new Color("ffe08a"), 14, 260f);
        GainXp(XpPerSketch, sketch.Position);
    }

    public async void Faint()
    {
        Angel.HasControl = false;
        Sound.Play("faint");
        await _hud.FadeOut("She gets up again...");
        if (!IsInsideTree())
            return;
        Angel.GlobalPosition = WakeAt;
        Angel.Velocity = Vector2.Zero;
        Angel.Restore(1.5f);
        Angel.HasControl = true;
        _camera.Jump();
        foreach (var shot in _actors.GetChildren().OfType<Shot>())
            shot.QueueFree();
        await _hud.FadeIn();
    }

    public void Complete()
    {
        if (_over)
            return;
        _over = true;
        Angel.HasControl = false;
        Sound.Play("mission_done");
        _paint.Spread(Angel.Centre, 12000f, Angel.Stats.PaintsInColour);
        GainXp(XpForFinishing, Angel.Centre);
        _result.Angel = Angel.Stats.Id;
        _result.InColour = Angel.Stats.PaintsInColour;
        _state.Finish(_state.CurrentMission, _result);
        var closing = _bossEnding switch
        {
            Ending.Calmed => _map.Text("calmed"),
            Ending.Destroyed => _map.Text("destroyed"),
            _ => _map.Text("outro"),
        };
        AddChild(new ResultsPanel(_result, _progress, Angel.Stats, closing));
    }

    private void EndBossFight(Ending ending)
    {
        _bossEnding = ending;
        _bossGone = 3.2f;
        Shake(24f);
        foreach (var minion in _shades.Where(s => !s.IsGone && !s.IsBoss))
        {
            Effects.Burst(minion.Position, new Color("2b2638"), 14, 300f);
            minion.QueueFree();
        }
        _shades.Clear();
        _required.Clear();
        foreach (var shot in _actors.GetChildren().OfType<Shot>())
            shot.QueueFree();
    }

    private void OpenShortcut(Person person)
    {
        var door = _obstacles.Where(o => o.Kind == ObstacleKind.Door && !o.IsDone && Distance(o.Area, person.Position) < 2200f)
            .OrderBy(o => Distance(o.Area, person.Position)).FirstOrDefault();
        if (door is null)
        {
            Effects.Say(person.Centre - new Vector2(0f, 70f), "Thank you!", Colors.White);
            return;
        }
        door.Finish(Colors.White);
        Sound.Play("door");
        Effects.Say(person.Centre - new Vector2(0f, 70f), "I'll open the door for you!", Colors.White);
    }

    private void Splendour(float amount)
    {
        var wasFull = Angel.Splendour.IsFull;
        Angel.Splendour.Add(amount);
        if (wasFull || !Angel.Splendour.IsFull)
            return;
        Sound.Play("splendour");
        Effects.Say(Angel.Centre - new Vector2(0f, 110f), $"{Angel.Stats.AnimalName} is ready!", new Color("ffe08a"), 30f);
    }

    private void GainXp(float amount, Vector2 at)
    {
        var level = _progress.Level;
        var gained = amount * Angel.Stats.XpRate;
        _progress.Xp += gained;
        Effects.Say(at - new Vector2(0f, 40f), $"+{gained:0} XP", new Color("ffe08a"), 22f);
        if (_progress.Level == level)
            return;
        Sound.Play("level_up");
        Effects.Say(Angel.Centre - new Vector2(0f, 140f), $"Level {_progress.Level}!", new Color("ffe08a"), 40f);
        Effects.Ring(Angel.Centre, 260f, new Color("ffe08a"));
    }

    // ---- Building the street ----

    private char TileAt(Vector2 at) => _map.At(Mathf.FloorToInt(at.X / TileField.Tile), Mathf.FloorToInt(at.Y / TileField.Tile));

    private int NextSeed() => Math.Abs(_state.CurrentMission.Aggregate(17, (h, c) => h * 31 + c) % 10000) + 13 * ++_peopleSeed;

    private void AddPerson(Person person)
    {
        _people.Add(person);
        _actors.AddChild(person);
    }

    private Vector2 GroundBelow(Vector2 at)
    {
        for (var y = Mathf.Max(0, Mathf.FloorToInt(at.Y / TileField.Tile)); y < _map.Height; y++)
            if (_map.At(Mathf.FloorToInt(at.X / TileField.Tile), y) is '#' or '=')
                return new Vector2(at.X, y * TileField.Tile);
        return Angel.LastSafePosition;
    }

    private void BuildFromMap()
    {
        foreach (var kind in new[] { ('I', ObstacleKind.Cracked), ('D', ObstacleKind.Door), ('b', ObstacleKind.Bridge) })
            foreach (var area in Areas(kind.Item1))
            {
                var obstacle = new Obstacle(kind.Item2, area);
                _obstacles.Add(obstacle);
                _actors.AddChild(obstacle);
            }

        foreach (var (x, y, tile) in _map.Cells())
        {
            var feet = new Vector2(x + 0.5f, y + 1f) * TileField.Tile;
            var middle = new Vector2(x + 0.5f, y + 0.5f) * TileField.Tile;
            switch (tile)
            {
                case 'P':
                    WakeAt = feet;
                    break;
                case 'E':
                    _actors.AddChild(new ExitGate { Position = feet });
                    break;
                case 'C':
                    _actors.AddChild(new Checkpoint { Position = feet });
                    break;
                case 'o':
                    _actors.AddChild(new Sketch { Position = middle });
                    break;
                case 'c':
                    var chimney = new Chimney { Position = feet };
                    Chimneys.Add(chimney);
                    _actors.AddChild(chimney);
                    break;
                case 'p':
                    AddPerson(new Person(NextSeed(), PersonMood.Afraid) { Position = feet });
                    break;
                case 'm':
                    AddShade(new Murmur { Position = middle });
                    break;
                case 'e':
                    AddShade(new Echo { Position = feet - new Vector2(0f, 44f) });
                    break;
                case 'r':
                    var crowd = new Crowd { Position = feet - new Vector2(0f, 60f) };
                    var held = new Person(NextSeed(), PersonMood.Held) { Position = feet };
                    AddPerson(held);
                    _heldBy[crowd] = held;
                    AddShade(crowd);
                    break;
                case 's':
                    AddShade(new Sludge { Position = feet - new Vector2(0f, 42f) });
                    break;
                case 'f':
                    AddShade(new Fume { Position = middle });
                    break;
                case 'v':
                    AddShade(new Fade { Position = middle });
                    break;
                case 'h':
                    AddShade(new Hollow { Position = feet - new Vector2(0f, 60f) });
                    break;
                case 'X':
                    IsBossFight = true;
                    GroundLevel = GroundBelow(middle).Y;
                    AddShade(MakeBoss(middle));
                    break;
                case >= '1' and <= '9':
                    var own = _map.Text($"sign {tile} {_state.Chosen.Id}");
                    _signs.Add((feet, own.Length > 0 ? own : _map.Text($"sign {tile}")));
                    break;
            }
        }
    }

    private Shade MakeBoss(Vector2 at) => _map.Text("boss") switch
    {
        "rumour" => new Rumour { Position = at },
        "smog" => new Smog { Position = at },
        "hush" => new Hush { Position = at },
        var other => throw new FormatException($"Unknown boss: '{other}'"),
    };

    /// <summary>Joins neighbouring tiles of one kind into rectangles.</summary>
    private IEnumerable<Rect2> Areas(char tile)
    {
        var cells = _map.Cells().Where(c => c.Tile == tile).Select(c => new Vector2I(c.X, c.Y)).ToHashSet();
        while (cells.Count > 0)
        {
            var start = cells.OrderBy(c => c.X).ThenBy(c => c.Y).First();
            var size = Vector2I.One;
            while (cells.Contains(start + new Vector2I(size.X, 0)))
                size.X++;
            while (cells.Contains(start + new Vector2I(0, size.Y)))
                size.Y++;
            for (var x = 0; x < size.X; x++)
                for (var y = 0; y < size.Y; y++)
                    cells.Remove(start + new Vector2I(x, y));
            yield return new Rect2((Vector2)start * TileField.Tile, (Vector2)size * TileField.Tile);
        }
    }

    private static float Distance(Rect2 area, Vector2 at) => at.Clamp(area.Position, area.End).DistanceTo(at);
}
