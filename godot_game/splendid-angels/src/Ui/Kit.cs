using System;
using Godot;
using SplendidAngels.Art;

namespace SplendidAngels.Ui;

/// <summary>The paper-and-ink look of every menu, and short ways to make its parts.</summary>
public static class Kit
{
    public static readonly Color Gold = new("ffd65c");
    private static Theme? _theme;

    public static Theme Theme => _theme ??= MakeTheme();

    public static Label Text(string text, int size = 28, Color? colour = null, bool centred = false)
    {
        var label = new Label { Text = text, HorizontalAlignment = centred ? HorizontalAlignment.Center : HorizontalAlignment.Left };
        label.AddThemeFontSizeOverride("font_size", size);
        if (colour is { } c)
            label.AddThemeColorOverride("font_color", c);
        return label;
    }

    /// <summary>White words with a dark outline, for use on top of the city.</summary>
    public static Label Heading(string text, int size)
    {
        var label = Text(text, size, Colors.White, true);
        label.AddThemeColorOverride("font_outline_color", Pen.Ink);
        label.AddThemeConstantOverride("outline_size", size / 4);
        return label;
    }

    public static Button Button(string text, Action pressed, float width = 380f)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 64f) };
        button.Pressed += () =>
        {
            World.Sound.Play("click");
            pressed();
        };
        return button;
    }

    public static VBoxContainer Column(int gap = 16)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    public static HBoxContainer Line(int gap = 16)
    {
        var box = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    /// <summary>A paper sheet in the middle of the screen around the given content.</summary>
    public static Control Sheet(Control content)
    {
        var centre = new CenterContainer { Theme = Theme };
        centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer();
        panel.AddChild(content);
        centre.AddChild(panel);
        return centre;
    }

    public static ColorRect Dim(float alpha)
    {
        var dim = new ColorRect { Color = new Color(0.08f, 0.07f, 0.12f, alpha) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return dim;
    }

    public static StyleBoxFlat Box(Color fill, Color border, int width, int radius = 14, int margin = 18)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(width);
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(margin);
        return box;
    }

    private static Theme MakeTheme()
    {
        var theme = new Theme { DefaultFontSize = 28 };
        theme.SetStylebox("panel", "PanelContainer", Box(Pen.Paper, Pen.Ink, 5, 22, 44));
        theme.SetStylebox("normal", "Button", Box(new Color("fffdf7"), Pen.Ink, 4));
        theme.SetStylebox("hover", "Button", Box(new Color("fff0c2"), Pen.Ink, 4));
        theme.SetStylebox("pressed", "Button", Box(Gold, Pen.Ink, 4));
        theme.SetStylebox("disabled", "Button", Box(new Color("d9d5cc"), new Color("8f8b94"), 4));
        var focus = Box(new Color(1f, 1f, 1f, 0f), new Color("ff6f9f"), 7);
        focus.SetExpandMarginAll(5f);
        theme.SetStylebox("focus", "Button", focus);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" })
            theme.SetColor(state, "Button", Pen.Ink);
        theme.SetColor("font_disabled_color", "Button", new Color("8f8b94"));
        theme.SetColor("font_color", "Label", Pen.Ink);
        theme.SetStylebox("background", "ProgressBar", Box(new Color("d9d5cc"), Pen.Ink, 3, 8, 0));
        theme.SetStylebox("fill", "ProgressBar", Box(Gold, Pen.Ink, 3, 8, 0));
        return theme;
    }
}
