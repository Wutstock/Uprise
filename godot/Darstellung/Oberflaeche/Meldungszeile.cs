using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Kurze Rueckmeldung links unten ueber der Werkzeugleiste; verschwindet nach 4 Sekunden.</summary>
public partial class Meldungszeile : Label
{
    private const double AnzeigeSekunden = 4;
    private double _rest;

    public Meldungszeile()
    {
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = 12;
        OffsetBottom = -124;
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 6);
    }

    public void Zeigen(string text, bool fehler)
    {
        Text = text;
        AddThemeColorOverride("font_color", fehler ? Fehlerrot : Okgruen);
        Visible = true;
        _rest = AnzeigeSekunden;
    }

    public override void _Process(double delta)
    {
        if (_rest <= 0) return;
        _rest -= delta;
        if (_rest <= 0) Visible = false;
    }
}
