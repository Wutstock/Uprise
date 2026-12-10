using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Versorgung;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Stromkabel oder Wasserrohr ziehen (Bauplan 0.5, 4.3): rastet auf 1 m bzw. auf die Zwischendecke ein, laeuft gerade.
/// Die Vorschau zeigt rot, wo kein Platz ist, mit dem Grund am Mauszeiger. Gebaut wird ueber die Baufirma.
/// </summary>
internal sealed class Leitungswerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;
    private readonly Medium _medium;
    private Punkt? _ziehStart;

    public Leitungswerkzeug(Werkzeugkontext kontext, Werkzeug art, Medium medium)
    {
        _k = kontext;
        Art = art;
        _medium = medium;
    }

    public Werkzeug Art { get; }

    private Leitungsplan Plan => _k.Welt.Leitungen;

    private string Material => _k.Leitungsmaterial[_medium];

    public bool Beschaeftigt => _ziehStart is not null;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _ziehStart = Plan.Platz.Fange(x, y);
        Bewegt(p);
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _k.OhneFang();
        if (_ziehStart is not { } start)
        {
            _k.Ansicht.LeitungsFang = Plan.Platz.Fange(x, y);
            _k.Ui.CursorHinweis(T("Ziehen zum Verlegen ({0})", Plan.Regeln[Material].Name), p.Bildschirm, true);
        }
        else
        {
            var ende = Plan.Platz.FangeEnde(start, x, y);
            _k.Ansicht.LeitungsFang = ende;
            if (ende == start)
            {
                _k.Ansicht.LeitungVorschau = null;
                _k.Ui.CursorHinweis(T("Ziehen zum Verlegen"), p.Bildschirm, true);
            }
            else
            {
                var neu = Plan.Pruefen(Material, start, ende, out var grund);
                _k.Ansicht.LeitungVorschau = neu ?? Leitung.Gerade(0, _medium, Material, start, ende, fertig: false);
                _k.Ansicht.LeitungVorschauErlaubt = neu is not null;
                _k.Ui.CursorHinweis(neu is null ? grund : Hinweis(neu), p.Bildschirm, neu is not null);
            }
        }
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_ziehStart is not { } start) return;
        var (x, y) = p.Meter;
        var ende = Plan.Platz.FangeEnde(start, x, y);
        Abbrechen();
        if (ende != start)
        {
            var l = _k.Baufirma.Leitung(Material, start, ende, out var grund);
            if (l is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
            else if (!l.Fertig)
                _k.Ui.Meldung(T("Baufirma beauftragt: {0} ({1}, fertig in etwa {2}).", Plan.Regeln[l.MaterialId].Name,
                    Mass.Euro(Plan.Preis(l)), Mass.Bauzeit(_k.Baufirma.Auftraege.Sum(a => a.RestStunden), 0)));
        }
        Bewegt(p);
    }

    public void Abbrechen()
    {
        _ziehStart = null;
        _k.Ansicht.LeitungVorschau = null;
        _k.Ansicht.LeitungsFang = null;
    }

    private string Hinweis(Leitung l)
    {
        var m = Plan.Regeln[l.MaterialId];
        string kap = m.Medium == Medium.Strom ? T("{0} kW", m.Kapazitaet) : T("{0} l/min", m.Kapazitaet);
        return $"{Mass.Meter(l.LaengeMeter)} · {Mass.Euro(Plan.Preis(l))} · {kap}";
    }
}
