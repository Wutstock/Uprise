using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Versagen;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Warnung, Einsturz oder Schraeglage oben rechts neben der Turmübersicht (26.12.2026: mehrzeilig und schmal, damit sie weder „PAUSE“ noch die Übersicht verdeckt), mit „Zur Stelle“ (Designreferenz 5.5). Bleibt 15 Sekunden.
/// Nicht unten: dort verdeckte sie die Bodenlinie, auf der man Fundamente zieht.
/// </summary>
public partial class Warnkarte : PanelContainer
{
    private const double AnzeigeSekunden = 15;
    private const float TextBreite = 270;
    private readonly Label _text = new();
    private (double X, double Y)? _ort;
    private double _rest;

    public event Action<double, double>? ZurStelle;

    public Warnkarte()
    {
        Gestalten(this);
        ObenRechts(this, Turmuebersicht.Oben);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        _text.AddThemeColorOverride("font_color", Warnung);
        _text.CustomMinimumSize = new Vector2(TextBreite, 0);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        SchriftSetzen(_text, 14);
        spalte.AddChild(_text);
        var zeile = Zeile(10);
        zeile.Alignment = BoxContainer.AlignmentMode.End;
        spalte.AddChild(zeile);
        zeile.AddChild(Knopf(T("Zur Stelle"), T("Ansicht zur Stelle bewegen (Leertaste)"), () =>
        {
            if (_ort is { } o) ZurStelle?.Invoke(o.X, o.Y);
        }));
        zeile.AddChild(Knopf("×", T("Meldung schließen"), () => Visible = false));
    }

    /// <summary>Oberkante und Abstand vom rechten Rand.</summary>
    public void Platz(float oben, float rechts)
    {
        OffsetTop = OffsetBottom = oben;
        OffsetLeft = OffsetRight = -rechts;
    }

    internal string Text => Visible ? _text.Text : "";

    public void Zeigen(Meldung m, bool gebremst)
    {
        _text.Text = m.Text + (gebremst ? T("  (Zeit auf 1× gebremst)") : "");
        _text.AddThemeColorOverride("font_color", m.Art == Meldungsart.Einsturz ? Gefahr : Warnung);
        _ort = m.XM is { } x && m.YM is { } y ? (x, y) : null;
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
