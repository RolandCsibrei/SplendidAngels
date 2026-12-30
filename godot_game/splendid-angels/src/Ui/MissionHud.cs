using System.Linq;
using System.Threading.Tasks;
using Godot;
using SplendidAngels.Art;
using SplendidAngels.Shades;
using SplendidAngels.World;

namespace SplendidAngels.Ui;

/// <summary>Bars, skills, hints and announcements during a mission.</summary>
public partial class MissionHud : CanvasLayer
{
    private readonly HudCanvas _canvas = new();
    private readonly ColorRect _fade = Kit.Dim(0f);
    private readonly Label _fadeText = Kit.Heading("", 40);
    private readonly PanelContainer _hintBox = new() { Theme = Kit.Theme };
    private readonly Label _hintText = Kit.Text("", 26, null, true);
    private readonly VBoxContainer _news = Kit.Column(6);
    private readonly Label _newsTitle = Kit.Heading("", 54);
    private readonly Label _newsText = Kit.Heading("", 30);
    private float _newsLeft;

    public string Hint { get; set; } = "";

    public void Setup(Mission mission)
    {
        Layer = 10;
        _canvas.Mission = mission;
        _canvas.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_canvas);

        _hintBox.AddThemeStyleboxOverride("panel", Kit.Box(Pen.Paper, Pen.Ink, 4, 16, 20));
        _hintText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hintText.CustomMinimumSize = new Vector2(900f, 0f);
        _hintBox.AddChild(_hintText);
        var hintPlace = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore };
        hintPlace.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hintPlace.OffsetBottom = -170f;
        _hintBox.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        hintPlace.AddChild(_hintBox);
        AddChild(hintPlace);

        _newsText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _newsText.CustomMinimumSize = new Vector2(1200f, 0f);
        _news.AddChild(_newsTitle);
        _news.AddChild(_newsText);
        _news.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _news.OffsetTop = 190f;
        _newsText.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _news.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_news);

        _fade.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_fade);
        _fadeText.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _fadeText.VerticalAlignment = VerticalAlignment.Center;
        AddChild(_fadeText);
    }

    public void Announce(string title, string text)
    {
        (_newsTitle.Text, _newsText.Text) = (title, text);
        _newsLeft = 5.5f;
    }

    public Task FadeOut(string text)
    {
        _fadeText.Text = text;
        return Fade(1f, 1.4f);
    }

    public Task FadeIn()
    {
        _fadeText.Text = "";
        return Fade(0f, 0.4f);
    }

    public override void _Process(double delta)
    {
        _newsLeft -= (float)delta;
        _news.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(_newsLeft, 0f, 1f));
        _hintBox.Visible = Hint.Length > 0;
        if (_hintText.Text != Hint)
            _hintText.Text = Keys.Fill(Hint);
        _canvas.QueueRedraw();
    }

    private async Task Fade(float alpha, float seconds)
    {
        var tween = CreateTween();
        tween.TweenProperty(_fade, "color:a", alpha, seconds);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    private sealed partial class HudCanvas : Control
    {
        private float _shownHealth = 1f;

        public Mission Mission { get; set; } = null!;

        public HudCanvas() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Process(double delta) =>
            _shownHealth = Mathf.MoveToward(_shownHealth, Mission.Angel.Health / Mission.Angel.MaxHealth, (float)delta * 0.6f);

        public override void _Draw()
        {
            var angel = Mission.Angel;
            var progress = Mission.Progress;
            Write(new Vector2(48f, 66f), $"{angel.Stats.DisplayName}   level {progress.Level}", 32);
            Bar(new Vector2(48f, 82f), 420f, 28f, angel.Health / angel.MaxHealth, _shownHealth, new Color("ff6f86"));
            Bar(new Vector2(48f, 118f), 420f * angel.Stamina.Max / 130f * 0.9f, 18f, angel.Stamina.Fraction, 0f, new Color("7fe39a"));
            Bar(new Vector2(48f, 144f), 300f, 18f, angel.Splendour.Fraction, 0f, Kit.Gold);
            if (angel.Splendour.IsFull)
                Write(new Vector2(362f, 162f), $"{Keys.Of("call_animal")}: call {angel.Stats.AnimalName}, hold for a shield", 22, Kit.Gold);

            Skills();
            var goal = Mission.IsBossFight ? "" : Mission.IsClear ? "Go to the gate" : $"Shades left: {Mission.ShadesLeft}";
            WriteRight(new Vector2(Size.X - 48f, 66f), goal, 32);
            if (Mission.PeopleLeft > 0)
                WriteRight(new Vector2(Size.X - 48f, 104f), $"People to help: {Mission.PeopleLeft}", 26, new Color("ffc2d8"));

            if (Mission.Shades.FirstOrDefault(s => s.IsBoss && !s.IsGone) is { } boss)
                BossBar(boss);
            else if (!Mission.IsPaused)
                Pointer();
        }

        private void Skills()
        {
            var help = Input.IsActionPressed("help");
            var skills = Mission.Angel.Skills;
            var at = new Vector2(48f, Size.Y - 116f);
            var silenced = Mission.IsSilenced(Mission.Angel.Centre);
            for (var i = 0; i < skills.Length; i++)
            {
                var skill = skills[i];
                var box = new Rect2(at + new Vector2(i * 178f, 0f), new Vector2(166f, 72f));
                var off = skill.IsMusic && silenced;
                DrawStyleBox(Kit.Box(off ? new Color("6d6a78") : Pen.Paper, help ? new Color("ff6f9f") : Pen.Ink, 4, 14, 0), box);
                DrawCircle(box.Position + new Vector2(24f, 36f), 13f, skill.Colour, true, -1f, true);
                DrawString(ThemeDB.FallbackFont, box.Position + new Vector2(44f, 32f), skill.Title.Replace(" drawing", "").Replace(" pencil", ""), HorizontalAlignment.Left, -1f, 22, Pen.Ink);
                DrawString(ThemeDB.FallbackFont, box.Position + new Vector2(44f, 58f), Keys.Of($"skill_{i + 1}"), HorizontalAlignment.Left, -1f, 20, new Color("7a7488"));
                if (skill.WaitFraction > 0f)
                    DrawRect(new Rect2(box.Position + new Vector2(4f, 4f), new Vector2((box.Size.X - 8f) * skill.WaitFraction, box.Size.Y - 8f)), new Color(0.1f, 0.09f, 0.15f, 0.4f));
            }
            Write(at + new Vector2(0f, -14f), help ? "Helping" : $"Hold {Keys.Of("help")} to help", 22, help ? new Color("ffb3cc") : Colors.White);
        }

        private void BossBar(Shade boss)
        {
            var width = Size.X * 0.42f;
            var at = new Vector2((Size.X - width) / 2f, 60f);
            var font = ThemeDB.FallbackFont;
            var text = font.GetStringSize(boss.Title, HorizontalAlignment.Left, -1f, 32).X;
            Write(new Vector2((Size.X - text) / 2f, 48f), boss.Title, 32);
            DrawRect(new Rect2(at - new Vector2(5f, 5f), new Vector2(width + 10f, 34f)), Pen.Ink);
            DrawRect(new Rect2(at, new Vector2(width, 24f)), new Color("f2efe6"));
            DrawRect(new Rect2(at, new Vector2(width * boss.Grip.Damage / boss.Grip.Max, 24f)), new Color("ff5a6e"));
            var calm = width * boss.Grip.Calm / boss.Grip.Max;
            DrawRect(new Rect2(at + new Vector2(width - calm, 0f), new Vector2(calm, 24f)), new Color("5fb4ff"));
        }

        /// <summary>An arrow at the edge of the screen towards the nearest shade.</summary>
        private void Pointer()
        {
            var from = Mission.Angel.Centre;
            if (Mission.Shades.OrderBy(s => s.Position.DistanceSquaredTo(from)).FirstOrDefault() is not { } shade)
                return;
            var onScreen = GetViewport().CanvasTransform * shade.Position;
            if (new Rect2(Vector2.Zero, Size).Grow(-20f).HasPoint(onScreen))
                return;
            var edge = onScreen.Clamp(new Vector2(70f, 220f), Size - new Vector2(70f, 200f));
            var aim = (onScreen - edge).Normalized();
            var side = aim.Orthogonal() * 18f;
            this.Shape([edge + aim * 30f, edge + side, edge - side], new Color("c9a7ff"), 4f);
        }

        private void Bar(Vector2 at, float width, float height, float fill, float ghost, Color colour)
        {
            DrawRect(new Rect2(at - new Vector2(4f, 4f), new Vector2(width + 8f, height + 8f)), Pen.Ink);
            DrawRect(new Rect2(at, new Vector2(width, height)), new Color("4a4658"));
            if (ghost > fill)
                DrawRect(new Rect2(at, new Vector2(width * ghost, height)), Colors.White);
            DrawRect(new Rect2(at, new Vector2(width * fill, height)), colour);
            DrawRect(new Rect2(at, new Vector2(width * fill, height * 0.3f)), new Color(1f, 1f, 1f, 0.35f));
        }

        private void Write(Vector2 at, string text, int size, Color? colour = null)
        {
            DrawStringOutline(ThemeDB.FallbackFont, at, text, HorizontalAlignment.Left, -1f, size, 12, Pen.Ink);
            DrawString(ThemeDB.FallbackFont, at, text, HorizontalAlignment.Left, -1f, size, colour ?? Colors.White);
        }

        private void WriteRight(Vector2 at, string text, int size, Color? colour = null) =>
            Write(at - new Vector2(ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1f, size).X, 0f), text, size, colour);
    }
}
