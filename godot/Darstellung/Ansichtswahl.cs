using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Die Ansichten von Stufe 0.4 (UI-Konzept 6): Normal, Statik, Geld und Zustand (beide nur im Motel; Zustand: T-21).</summary>
internal enum Ansicht { Normal, Statik, Geld, Zustand }

/// <summary>
/// Waehlt die Ansicht (UI-Konzept 6, F-UI-05): T kurz antippen springt zwischen Normal und der zuletzt benutzten Ansicht,
/// T gedrueckt halten (ab 0,3 s) oder der Knopf „Ansicht ▾“ oeffnet die Auswahlliste. Schaltet die Ansichten nur um,
/// zeichnet nichts selbst.
/// </summary>
internal sealed class Ansichtswahl
{
    public const double HaltenAbSekunden = 0.3;

    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private readonly Action<bool> _statik;
    private readonly Action<bool> _geld;
    private readonly Action<bool> _zustand;
    private double? _gehalten;

    public Ansichtswahl(Spielwelt welt, Oberflaeche ui, Action<bool> statik, Action<bool> geld, Action<bool> zustand)
    {
        _zustand = zustand;
        _welt = welt;
        _ui = ui;
        _statik = statik;
        _geld = geld;
    }

    public Ansicht Aktuell { get; private set; } = Ansicht.Normal;

    /// <summary>Wohin T-Antippen springt; zu Beginn die Statik (wie „T = Statik“ im Sandkasten).</summary>
    public Ansicht Zuletzt { get; private set; } = Ansicht.Statik;

    public IEnumerable<Ansicht> Verfuegbar =>
        _welt.Art == Spielart.Motel ? new[] { Ansicht.Normal, Ansicht.Statik, Ansicht.Geld, Ansicht.Zustand } : new[] { Ansicht.Normal, Ansicht.Statik };

    public static string Name(Ansicht a) => a switch
    {
        Ansicht.Statik => T("Statik"),
        Ansicht.Geld => T("Geld"),
        Ansicht.Zustand => T("Zustand"),
        _ => T("Normal"),
    };

    public void Setzen(Ansicht a)
    {
        if (!Verfuegbar.Contains(a)) a = Ansicht.Normal;
        Aktuell = a;
        if (a != Ansicht.Normal) Zuletzt = a;
        _statik(a == Ansicht.Statik);
        _geld(a == Ansicht.Geld);
        _zustand(a == Ansicht.Zustand);
        _ui.SetzeAnsicht(Name(a));
    }

    public void Antippen() => Setzen(Aktuell == Ansicht.Normal ? Zuletzt : Ansicht.Normal);

    /// <summary>Auswahlliste an dieser Bildschirmstelle (gleiche Listenform wie das Rechtsklick-Menue).</summary>
    public void ListeZeigen(Vector2 bildschirm) =>
        _ui.Kontextmenue.Zeigen(bildschirm, T("Ansicht"), Verfuegbar.Select(a =>
            new Kontexteintrag(Name(a) + (a == Aktuell ? " ✓" : ""), () => Setzen(a))));

    // ---------- Taste T: antippen oder halten ----------

    public void TasteGedrueckt() => _gehalten ??= 0;

    /// <summary>Jedes Bild: ab 0,3 s Halten die Liste am Mauszeiger zeigen.</summary>
    public void Weiter(double delta, Vector2 maus)
    {
        if (_gehalten is not { } h || h < 0) return;
        _gehalten = h + delta;
        if (_gehalten < HaltenAbSekunden) return;
        _gehalten = -1; // Liste ist offen; Loslassen tut dann nichts mehr
        ListeZeigen(maus);
    }

    public void TasteLosgelassen()
    {
        if (_gehalten is >= 0) Antippen();
        _gehalten = null;
    }
}
