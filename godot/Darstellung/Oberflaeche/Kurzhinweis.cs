using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Kleiner Text am Mauszeiger, der nach kurzer Zeit verblasst (Norman 10.12.2026, T-70: Zoomstufe nicht dauernd oben,
/// sondern kurz beim Zoomen).
/// </summary>
public partial class Kurzhinweis : Label
{
    private const double Dauer = 1.2;
    private double _rest;

    public Kurzhinweis()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 4);
    }

    public void Zeigen(string text)
    {
        // Beim ersten Bild (Start, Laden) noch nicht zeigen: nur, wenn wirklich gezoomt wird.
        if (!IsInsideTree() || Engine.GetProcessFrames() < 10) return;
        Text = text;
        Position = GetViewport().GetMousePosition() + new Vector2(18, 18);
        _rest = Dauer;
        Modulate = Colors.White;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _rest -= delta;
        if (_rest <= 0) Visible = false;
        else if (_rest < 0.4) Modulate = new Color(1, 1, 1, (float)(_rest / 0.4));
    }
}
