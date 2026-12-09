using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Raum bauen (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): Rahmen auf einem Stockwerk ziehen, Breite am Mauszeiger,
/// danach waehlt das Fenster „Raum einrichten“ die Raumart. Raumraster 1 m.
/// </summary>
internal sealed class Raumwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;
    private (int X, int Stockwerk)? _start;

    public Raumwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Raum;

    public bool Beschaeftigt => _start is not null;

    private Raumplan Plan => _k.Raeume;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _start = ((int)Math.Round(x), Math.Max(0, (int)Math.Floor(y / Plan.Katalog.RaumhoeheM)));
        Bewegt(p);
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        if (_start is not { } s)
        {
            _k.Ui.CursorHinweis(T("Rahmen ziehen: Raum bauen"), p.Bildschirm, true);
            _k.Ansicht.QueueRedraw();
            return;
        }
        var (von, bis) = Strecke(s.X, p);
        string? grund = bis - von < 1 ? null : EinfachsterGrund(von, bis, s.Stockwerk);
        _k.Ansicht.RaumRahmen = (von, bis, s.Stockwerk, grund is null);
        _k.Ui.CursorHinweis(grund is null ? T("{0} m breit, Stockwerk {1}", bis - von, s.Stockwerk) : grund, p.Bildschirm, grund is null);
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_start is not { } s) return;
        var (von, bis) = Strecke(s.X, p);
        Abbrechen();
        if (bis - von < 1) return;
        _k.Ansicht.RaumRahmen = (von, bis, s.Stockwerk, true);
        _k.Ui.RaumAnbieten(Plan, von, bis, s.Stockwerk, artId => Einrichten(artId, von, bis, s.Stockwerk),
            () => { _k.Ansicht.RaumRahmen = null; _k.Ansicht.QueueRedraw(); });
    }

    public void Abbrechen()
    {
        _start = null;
        _k.Ansicht.RaumRahmen = null;
        _k.Ansicht.QueueRedraw();
    }

    private void Einrichten(string artId, int von, int bis, int stockwerk)
    {
        _k.Ansicht.RaumRahmen = null;
        var raum = Plan.Einrichten(artId, von, bis, stockwerk, out var grund);
        if (raum is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else _k.Ui.Meldung(T("{0} eingerichtet ({1} m).", Plan.Katalog[artId].Name, raum.BreiteM));
        _k.Aktualisieren();
    }

    /// <summary>Grund, warum hier gar kein Raum passt (Ueberlappung, keine Decke, Gelaende); die Breite prueft das Fenster je Art.</summary>
    private string? EinfachsterGrund(int von, int bis, int stockwerk)
    {
        var p = Plan.Pruefe("abstellraum", von, bis, stockwerk);
        return p.Erlaubt || p.Grund is null || p.Grund.Contains(Plan.Katalog["abstellraum"].Name) ? null : p.Grund;
    }

    private static (int Von, int Bis) Strecke(int start, Mauspunkt p)
    {
        int x = (int)Math.Round(p.Meter.X);
        return (Math.Min(start, x), Math.Max(start, x));
    }
}
