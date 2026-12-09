using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Raum bauen (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): Rahmen auf einem Stockwerk ziehen, Breite am Mauszeiger,
/// danach waehlt das Fenster „Raum einrichten“ die Raumart. Raumraster 1 m.
/// </summary>
internal sealed class Raumwerkzeug : IWerkzeug
{
    /// <summary>Tragwerk aus dem gewaehlten Material, wenn es Stuetzen und Decken kann und erforscht ist (z. B. Mauerwerk
    /// nach der Forschung), sonst aus Holz (Bauplan 0.4, 7.3; Annahme H-A6).</summary>
    public string Material =>
        _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Stuetze, _k.Material) && _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Decke, _k.Material)
        && _k.Welt.MaterialErforscht(_k.Material, Uprise.Core.BauteilArt.Stuetze) ? _k.Material : "holz";

    private readonly Werkzeugkontext _k;
    private readonly string? _nurArt;
    private (int X, int Stockwerk)? _start;

    /// <param name="nurArt">Nur diese Raumart anbieten (Werkzeug „Treppe“ in der Gruppe Wege).</param>
    public Raumwerkzeug(Werkzeugkontext kontext, string? nurArt = null)
    {
        _k = kontext;
        _nurArt = nurArt;
    }

    public Werkzeug Art => _nurArt == "treppe" ? Werkzeug.Treppe : Werkzeug.Raum;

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
            _k.Ui.CursorHinweis(_nurArt is null ? T("Rahmen ziehen: Raum bauen") : T("Rahmen ziehen: {0} bauen", Plan.Katalog[_nurArt].Name),
                p.Bildschirm, true);
            _k.Ansicht.QueueRedraw();
            return;
        }
        var (von, bis) = Strecke(s.X, p);
        string? grund = bis - von < 1 ? null : EinfachsterGrund(von, bis, s.Stockwerk);
        _k.Ansicht.RaumRahmen = (von, bis, s.Stockwerk, grund is null);
        _k.Ui.CursorHinweis(grund is null ? T("{0} m breit, {1}, Tragwerk aus {2}", bis - von, Infotexte.Stockwerk(s.Stockwerk), _k.Katalog[Material].Name)
            : grund, p.Bildschirm, grund is null);
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_start is not { } s) return;
        var (von, bis) = Strecke(s.X, p);
        Abbrechen();
        if (bis - von < 1) return;
        Anbieten(von, bis, s.Stockwerk, _nurArt);
    }

    /// <summary>Fenster „Raum einrichten“ fuer diese Stelle oeffnen (auch aus dem Rechtsklick-Menue); mit <paramref name="nurArt"/>
    /// nur diese Raumart.</summary>
    public void Anbieten(int von, int bis, int stockwerk, string? nurArt = null, Stuetzenplan? stuetzen = null)
    {
        _k.Ansicht.RaumRahmen = (von, bis, stockwerk, true);
        var angebote = Plan.Katalog.Alle.Where(a => nurArt is null || a.Id == nurArt)
            .Select(a => _k.Raumbau.Anbieten(a.Id, von, bis, stockwerk, Material, stuetzen)).ToList();
        _k.Ansicht.RaumAngebot = angebote.FirstOrDefault(a => a.Moeglich);
        _k.Ansicht.EngstellenZeigen = _k.Welt.StatikWarnzeichen;
        _k.Ui.RaumAnbieten(Plan, angebote, Bauen, () =>
        {
            _k.Ansicht.RaumRahmen = null;
            _k.Ansicht.RaumAngebot = null;
            _k.Ansicht.QueueRedraw();
        }, _k.Welt.StatikWarnzeichen, _k.Katalog[Material].Name,
            neu => Anbieten(von, bis, stockwerk, nurArt, neu)); // neu gerechnet nach jedem Klick (UI-Konzept 3.3, F-03)
    }

    public void Abbrechen()
    {
        _start = null;
        _k.Ansicht.RaumRahmen = null;
        _k.Ansicht.QueueRedraw();
    }

    private void Bauen(Raumangebot angebot)
    {
        _k.Ansicht.RaumRahmen = null;
        _k.Ansicht.RaumAngebot = null;
        var raum = _k.Raumbau.Bauen(angebot, out var grund);
        if (raum is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else if (raum.ImBau)
            _k.Ui.Meldung(T("Baufirma beauftragt: {0} ({1}, fertig in etwa {2}).", Plan.Katalog[angebot.ArtId].Name,
                Mass.Euro(angebot.GesamtEuro), Mass.Bauzeit(_k.Baufirma.Auftraege.Sum(a => a.RestStunden), 0)));
        else _k.Ui.Meldung(T("{0} gebaut ({1} m, {2}).", Plan.Katalog[angebot.ArtId].Name, raum.BreiteM, Mass.Euro(angebot.GesamtEuro)));
        _k.Aktualisieren();
    }

    /// <summary>Grund, warum hier gar kein Raum passt (Ueberlappung, kein Unterbau, Gelaende); die Breite prueft das Fenster je Art.</summary>
    private string? EinfachsterGrund(int von, int bis, int stockwerk)
    {
        var p = _k.Raumbau.Anbieten("abstellraum", von, bis, stockwerk, Material);
        return p.Moeglich || p.Grund is null || p.Grund.Contains(Plan.Katalog["abstellraum"].Name) ? null : p.Grund;
    }

    private static (int Von, int Bis) Strecke(int start, Mauspunkt p)
    {
        int x = (int)Math.Round(p.Meter.X);
        return (Math.Min(start, x), Math.Max(start, x));
    }
}
