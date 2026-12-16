using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Versorgung;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Stromkabel oder Wasserrohr ziehen (Bauplan 0.5, 4.3): rastet auf 1 m bzw. auf die Zwischendecke ein. Geht es nicht
/// gerade, laeuft die Leitung um Ecken durch Decken, Waende und Installationswaende (Normans Test 0.8, T-177).
/// Die Vorschau zeigt rot, wo kein Platz ist, mit dem Grund am Mauszeiger. Gebaut wird ueber die Baufirma.
/// </summary>
internal sealed class Leitungswerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;
    private readonly Medium _medium;
    private Punkt? _ziehStart;
    private Punkt? _letztesEnde;
    private IReadOnlyList<Leitung>? _weg;
    private string? _grund;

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
            var ende = Ende(start, x, y);
            _k.Ansicht.LeitungsFang = ende;
            if (ende == start)
            {
                _k.Ansicht.LeitungVorschau = null;
                _k.Ui.CursorHinweis(T("Ziehen zum Verlegen"), p.Bildschirm, true);
            }
            else
            {
                if (ende != _letztesEnde)
                {
                    _letztesEnde = ende;
                    _weg = Plan.Weg(Material, start, ende, out _grund);
                }
                var gerade = Plan.Platz.FangeEnde(start, x, y);
                _k.Ansicht.LeitungVorschau = _weg ?? new[] { Leitung.Gerade(0, _medium, Material, start, gerade == start ? ende : gerade, fertig: false) };
                _k.Ansicht.LeitungVorschauErlaubt = _weg is not null;
                _k.Ui.CursorHinweis(_weg is null ? _grund : Hinweis(_weg), p.Bildschirm, _weg is not null);
            }
        }
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_ziehStart is not { } start) return;
        var (x, y) = p.Meter;
        var ende = Ende(start, x, y);
        Abbrechen();
        if (ende != start)
        {
            var stuecke = _k.Baufirma.LeitungsWeg(Material, start, ende, out var grund);
            if (stuecke is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
            else if (!stuecke[0].Fertig)
                _k.Ui.Meldung(T("Baufirma beauftragt: {0} ({1}, fertig in etwa {2}).", Plan.Regeln[stuecke[0].MaterialId].Name,
                    Mass.Euro(stuecke.Sum(Plan.Preis)), Mass.Bauzeit(_k.Baufirma.Auftraege.Sum(a => a.RestStunden), 0)));
        }
        Bewegt(p);
    }

    /// <summary>
    /// Endpunkt: Liegt die Maus fast auf einer Linie mit dem Start (unter 1 m daneben), bleibt es gerade wie bisher;
    /// sonst darf das Ende frei liegen, und die Leitung sucht sich einen Weg um Ecken.
    /// </summary>
    private Punkt Ende(Punkt start, double x, double y)
    {
        var gerade = Plan.Platz.FangeEnde(start, x, y);
        var frei = Plan.Platz.Fange(x, y);
        double quer = gerade.Y == start.Y ? Math.Abs(y - start.YMeter) : Math.Abs(x - start.XMeter);
        return quer < 1.0 ? gerade : frei;
    }

    public void Abbrechen()
    {
        _letztesEnde = null;
        _weg = null;
        _ziehStart = null;
        _k.Ansicht.LeitungVorschau = null;
        _k.Ansicht.LeitungsFang = null;
    }

    private string Hinweis(IReadOnlyList<Leitung> stuecke)
    {
        var m = Plan.Regeln[stuecke[0].MaterialId];
        string kap = m.Medium == Medium.Strom ? T("{0} kW", m.Kapazitaet) : T("{0} l/min", m.Kapazitaet);
        string knicke = stuecke.Count switch { 1 => "", 2 => " · " + T("1 Knick"), _ => " · " + T("{0} Knicke", stuecke.Count - 1) };
        return $"{Mass.Meter(stuecke.Sum(l => l.LaengeMeter))} · {Mass.Euro(stuecke.Sum(Plan.Preis))} · {kap}{knicke}";
    }
}
