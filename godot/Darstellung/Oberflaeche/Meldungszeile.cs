using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Kurze Rueckmeldung links unten ueber der Werkzeugleiste; verschwindet nach 4 Sekunden. OF-071 (P2-05): Sie fängt keine
/// Klicks ab und wird fast durchsichtig, solange die Maus darüber ist, damit sie nichts im Bild verdeckt (z. B. Pfeil-Beschriftungen).
/// </summary>
public partial class Meldungszeile : Label
{
    private const double AnzeigeSekunden = 4;
    private double _rest;

    /// <summary>Deckkraft, solange die Maus über der Zeile steht (OF-071).</summary>
    internal const float DurchsichtigBeiMaus = 0.15f;

    public Meldungszeile()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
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
        bool mausDarueber = GetGlobalRect().HasPoint(GetGlobalMousePosition());
        Modulate = new Color(1, 1, 1, mausDarueber ? DurchsichtigBeiMaus : Mathf.Min(1, (float)_rest * 2)); // am Ende sanft ausblenden
    }
}
