using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Hinweis am Mauszeiger beim Aufziehen (Laenge, Preis, Auslastung oder Grund, warum es nicht geht).</summary>
public partial class Mauszeigerhinweis : Label
{
    public Mauszeigerhinweis()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 6);
    }

    public void Zeigen(string? text, Vector2 position, bool ok)
    {
        Visible = text is not null;
        if (text is null) return;
        Text = text;
        Position = position + new Vector2(18, 14);
        AddThemeColorOverride("font_color", ok ? Colors.White : Fehlerrot);
    }
}
