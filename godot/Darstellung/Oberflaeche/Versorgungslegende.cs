using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Legende der Versorgungsansicht links oben (Norman 30.12.2026, T-219/T-220: „warum ändern sich die Farben?“): innen die Art der
/// Leitung, der Rand zeigt, wie voll sie ist, die Ringe zeigen die Sorte. Nur Anzeige, keine Regeln.
/// </summary>
public partial class Versorgungslegende : PanelContainer
{
    private bool _an, _verdeckt;

    public Versorgungslegende()
    {
        Gestalten(this);
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 1);
        AddChild(spalte);
        Beschriften(spalte, T("Versorgung: So liest du die Leitungen"), 14);
        Reihe(spalte, T("Innen:"), (BauAnsicht.Farbe(Uprise.Core.Versorgung.Medium.Strom), T("Strom")),
            (BauAnsicht.Farbe(Uprise.Core.Versorgung.Medium.Wasser), T("Wasser")), (BauAnsicht.Farbe(Uprise.Core.Versorgung.Medium.Waerme), T("Heizung")));
        Reihe(spalte, T("Rand:"), (BauAnsicht.Lastfarbe(0), T("bis 70 % voll")), (BauAnsicht.Lastfarbe(0.9), T("bis 100 %")), (BauAnsicht.Lastfarbe(2), T("zu dünn")));
        Reihe(spalte, T("Grau:"), (BauAnsicht.OhneNetz, T("keine Verbindung zum Netz")));
        Beschriften(spalte, T("Ringe = Sorte: je mehr Ringe, desto stärker (ohne Ring: Bleirohr, dünnes Kupferkabel)."), 12);
        Beschriften(spalte, T("Vorn ist eine Leitung voller als hinten: Hinter jedem Raum fließt weniger weiter."), 12);
        Beschriften(spalte, T("Stärker machen: Rechtsklick auf die Leitung oder Werkzeug „Aufwerten“ (Gruppe Versorgung)."), 12);
    }

    /// <summary>Mit der Versorgungsansicht ein- und ausblenden.</summary>
    public void Zeigen(bool an)
    {
        _an = an;
        Visible = _an && !_verdeckt;
    }

    /// <summary>Auf der Karte weg, danach wieder da.</summary>
    public void Verdecken(bool verdeckt)
    {
        _verdeckt = verdeckt;
        Visible = _an && !_verdeckt;
    }

    private static void Beschriften(Container ziel, string text, int groesse)
    {
        var l = new Label { Text = text };
        SchriftSetzen(l, groesse);
        ziel.AddChild(l);
    }

    private static void Reihe(Container ziel, string titel, params (Color Farbe, string Text)[] teile)
    {
        var zeile = Zeile(6);
        var kopf = new Label { Text = titel, CustomMinimumSize = new Vector2(46, 0) };
        SchriftSetzen(kopf, 13);
        zeile.AddChild(kopf);
        foreach (var (farbe, text) in teile)
        {
            zeile.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(22, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            Beschriften(zeile, text, 13);
        }
        ziel.AddChild(zeile);
    }
}
