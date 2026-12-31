using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Stuetze, Traeger, Decke, Wand oder Fundament aufziehen (Bauplan 0.1; Vorschau mit Auslastung 0.2; Fundament 0.3).
/// Ein Fundament liegt immer auf der Bodenlinie.
/// </summary>
internal sealed class Bauwerkzeug : IWerkzeug
{
    /// <summary>Vorschau-Rechnung beim Ziehen nur, solange eine Rechnung schneller ist als das (sonst ruckelt es).</summary>
    private const double VorschauBudgetMs = 30;

    private readonly Werkzeugkontext _k;
    private readonly BauteilArt _art;
    private Punkt? _ziehStart;
    private (Bauteil Teil, Statikergebnis Grundlage, string? Text)? _vorschauStatik;

    public Bauwerkzeug(Werkzeugkontext kontext, Werkzeug art, BauteilArt bauteilart)
    {
        _k = kontext;
        Art = art;
        _art = bauteilart;
    }

    public Werkzeug Art { get; }

    public BauteilArt? Bauteilart => _art;

    private int Tiefe => _art == BauteilArt.Fundament ? _k.Tiefe : 0;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _ziehStart = AufBoden(Fangen.Start(_k.Bauwerk, _art, x, y, _k.FangRadius).Punkt);
        Bewegt(p);
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_ziehStart is not { } start) return;
        var ende = EndPunkt(start, p);
        Abbrechen();
        if (start == ende)
        {
            _k.Ansicht.QueueRedraw();
            return; // nur geklickt, nicht gezogen
        }
        var teil = _k.Baufirma.Teil(_art, _k.Material, start, ende, out var grund, Tiefe);
        if (teil is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else if (teil.Id < 0)
            _k.Ui.Meldung(T("Baufirma beauftragt: {0} ({1}, fertig in etwa {2}).", Bauteil.ArtName(teil.Art),
                Mass.Euro(_k.Katalog.Berechne(teil).PreisEuro), Mass.Bauzeit(_k.Baufirma.Auftraege.Sum(a => a.RestStunden), 0)));
        else _k.Meldungen.EinsturzMelden(_k.Verlauf.LetzterEinsturz, T("Das neue Teil war zu viel:"));
        Bewegt(p);
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        if (_ziehStart is { } start) Ziehen(start, p);
        else
        {
            var fang = Fangen.Start(_k.Bauwerk, _art, x, y, _k.FangRadius);
            _k.Ansicht.Fang = _art == BauteilArt.Fundament ? fang with { Punkt = fang.Punkt with { Y = 0 } } : fang;
            _k.Ansicht.Auflager = null;
            _k.Ui.CursorHinweis(_art == BauteilArt.Fundament ? T("Fundament {0} m tief: auf der Bodenlinie ziehen", _k.Tiefe) : null,
                p.Bildschirm, true);
        }
        _k.Ansicht.QueueRedraw();
    }

    public bool Beschaeftigt => _ziehStart is not null;

    public void Abbrechen()
    {
        _ziehStart = null;
        _k.Ansicht.Vorschau = null;
    }

    private void Ziehen(Punkt start, Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var ende = EndPunkt(start, p);
        _k.Ansicht.Fang = Fangen.Ende(_k.Bauwerk, _art, start, x, y, _k.FangRadius);
        _k.Ansicht.Auflager = null;
        if (start == ende)
        {
            _k.Ansicht.Vorschau = null;
            _k.Ui.CursorHinweis(T("Ziehen zum Bauen"), p.Bildschirm, true);
            return;
        }
        var (s, e) = Bauwerk.Ordnen(start, ende);
        var vorschau = new Bauteil(0, _art, _k.Material, s, e, Tiefe);
        var pruefung = _k.Bauwerk.Pruefe(_art, _k.Material, start, ende, tiefeMeter: Tiefe);
        if (pruefung.Erlaubt && _k.Baufirma.Kollision(new Bauteil(0, _art, _k.Material, s, e, Tiefe)) is { } kollision) pruefung = Pruefergebnis.Nein(kollision);
        _k.Ansicht.Vorschau = vorschau;
        _k.Ansicht.VorschauErlaubt = pruefung.Erlaubt;
        if (!vorschau.IstSenkrecht && !vorschau.IstFundament)
        {
            var liste = _k.Bauwerk.Bauteile.ToList();
            _k.Ansicht.Auflager = Tragpruefung.Auflager(vorschau, liste, Tragpruefung.StehendeBauteile(liste));
        }
        _k.Ui.CursorHinweis(pruefung.Erlaubt ? Hinweis(vorschau) : pruefung.Grund, p.Bildschirm, pruefung.Erlaubt);
    }

    private string Hinweis(Bauteil vorschau) =>
        Mass.Meter(vorschau.LaengeMeter) + (vorschau.IstFundament ? T(" breit, {0} m tief", vorschau.TiefeMeter) : "")
        + $" · {Mass.Kurz(_k.Katalog.Berechne(vorschau))}" + (vorschau.IstFundament ? "" : VorschauAuslastung(vorschau));

    private Punkt EndPunkt(Punkt start, Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var ende = AufBoden(Fangen.Ende(_k.Bauwerk, _art, start, x, y, _k.FangRadius).Punkt);
        return _art == BauteilArt.Stuetze ? Deckenanschluss.StuetzeHoch(_k.Bauwerk.Bauteile, start, ende) : ende;
    }

    private Punkt AufBoden(Punkt p) => _art == BauteilArt.Fundament ? p with { Y = 0 } : p;

    /// <summary>Voraussichtliche Auslastung des Teils, das gerade aufgezogen wird (Bauplan 0.2, Abschnitt 2, Punkt 4).</summary>
    private string VorschauAuslastung(Bauteil vorschau)
    {
        var grundlage = _k.Bauwerk.Planstatik; // im Hochhaus gleich mit Sturm
        if (_vorschauStatik is { } alt && alt.Teil == vorschau && ReferenceEquals(alt.Grundlage, grundlage)) return alt.Text ?? "";
        string? text = null;
        if (grundlage.RechenzeitMs <= VorschauBudgetMs)
        {
            var neu = vorschau with { Id = _k.Bauwerk.NaechsteId };
            var liste = _k.Bauwerk.Bauteile.Append(neu).ToList();
            var ergebnis = _k.Bauwerk.PlanstatikMit(liste);
            if (ergebnis.Fuer(neu.Id) is { AufDemBoden: false } e)
                text = _k.Welt.StatikWarnzeichen
                    ? T("\nAuslastung etwa {0}", Mass.Prozent(e.Auslastung)) + (e.Auslastung > 1 ? T(" ⚠ überlastet") : "")
                    : e.Auslastung > 1 ? T("\n⚠ Das wird knapp") : null; // Zahlen erst nach „Statik-Grundlagen“
        }
        _vorschauStatik = (vorschau, grundlage, text);
        return text ?? "";
    }
}
