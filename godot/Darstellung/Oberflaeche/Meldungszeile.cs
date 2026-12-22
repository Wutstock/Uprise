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

    /// <summary>Leiste, über der die Zeile steht; sie wandert mit, wenn die Leiste unten höher wird (Norman 22.12.2026).</summary>
    public Control? Ueber { get; set; }

    public override void _Process(double delta)
    {
        if (_rest <= 0) return;
        if (Ueber is { } leiste)
            OffsetBottom = Mathf.Min(-124, leiste.GetGlobalRect().Position.Y - GetViewportRect().End.Y - 8);
        _rest -= delta;
        if (_rest <= 0) Visible = false;
    }
}
