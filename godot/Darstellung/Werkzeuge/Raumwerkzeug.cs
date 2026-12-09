using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Raum bauen (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): Raumart unten in der Leiste waehlen (Baumodus, Norman
/// 09.12.2026), dann Rahmen auf einem Stockwerk ziehen, Breite am Mauszeiger; das Fenster „Raum einrichten“ zeigt nur noch
/// Tragwerk, Stuetzen und Preis. Ohne gewaehlte Art (Rechtsklick „Raum hier bauen“) bietet es alle Arten an. Raumraster 1 m.
/// </summary>
internal sealed class Raumwerkzeug : IWerkzeug
{
    /// <summary>Tragwerk aus dem gewaehlten Material, wenn es Stuetzen und Decken kann und erforscht ist (z. B. Mauerwerk
    /// nach der Forschung), sonst aus Holz (Bauplan 0.4, 7.3; Annahme H-A6).</summary>
    public string Material =>
        _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Stuetze, _k.Material) && _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Decke, _k.Material)
        && _k.Welt.MaterialErforscht(_k.Material, Uprise.Core.BauteilArt.Stuetze) ? _k.Material : "holz";

    private readonly Werkzeugkontext _k;
    /// <summary>Fest eingestellte Raumart (Treppe, Flur unter „Wege“); null = Raumart aus der Leiste.</summary>
    private readonly Werkzeug _art;
    private readonly bool _fest;
    private string? _nurArt;
    /// <summary>Startpunkt des Rahmens: Meter waagrecht (gerundet) und Hoehe in Metern.</summary>
    private (int X, double Y)? _start;

    /// <param name="art">Werkzeug in der Leiste (Raum, Treppe, Flur).</param>
    /// <param name="nurArt">Nur diese Raumart anbieten (Treppe oder Flur in der Gruppe Wege).</param>
    public Raumwerkzeug(Werkzeugkontext kontext, Werkzeug art = Werkzeug.Raum, string? nurArt = null)
    {
        _k = kontext;
        _art = art;
        _nurArt = nurArt;
        _fest = nurArt is not null;
    }

    public Werkzeug Art => _art;

    /// <summary>Gewaehlte Raumart (aus der Leiste); null = im Fenster waehlen. Treppe und Flur bleiben, was sie sind.</summary>
    public string? Raumart
    {
        get => _nurArt;
        set
        {
            if (!_fest) _nurArt = value;
        }
    }

    public bool Beschaeftigt => _start is not null;

    private Raumplan Plan => _k.Raeume;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _start = ((int)Math.Round(x), y);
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
        int stockwerk = Stockwerk(s.Y, p);
        string? grund = bis - von < 1 ? null : Grund(von, bis, stockwerk);
        _k.Ansicht.RaumRahmen = (von, bis, stockwerk, grund is null);
        _k.Ansicht.ImWeg = bis - von < 1 ? Array.Empty<int>() : Plan.Ueberlappende(von, bis, stockwerk).Select(r => r.Id).ToList();
        _k.Ui.CursorHinweis(grund is null ? T("{0} m breit, {1}, Tragwerk aus {2}", bis - von, Infotexte.Stockwerk(stockwerk), _k.Katalog[Material].Name)
            : grund, p.Bildschirm, grund is null);
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_start is not { } s) return;
        var (von, bis) = Strecke(s.X, p);
        int stockwerk = Stockwerk(s.Y, p);
        Abbrechen();
        if (bis - von < 1) return;
        // War der Rahmen rot, gibt es nichts einzurichten: Grund melden statt eines Fensters ohne Bauen (T-03).
        if (Grund(von, bis, stockwerk) is { } grund)
        {
            _k.Ui.CursorHinweis(null, p.Bildschirm, true);
            _k.Ui.Meldung(grund, fehler: true);
            return;
        }
        Anbieten(von, bis, stockwerk, _nurArt);
    }

    /// <summary>Fenster „Raum einrichten“ fuer diese Stelle oeffnen (auch aus dem Rechtsklick-Menue); mit <paramref name="nurArt"/>
    /// nur diese Raumart.</summary>
    public void Anbieten(int von, int bis, int stockwerk, string? nurArt = null, Stuetzenplan? stuetzen = null)
    {
        // Ohne gewaehlte Art alle Raumarten ausser Treppe und Flur (die stehen unter „Wege“, Norman 09.12.2026).
        var angebote = Plan.Katalog.Alle.Where(a => nurArt is null ? !a.IstWeg : a.Id == nurArt)
            .Select(a => _k.Raumbau.Anbieten(a.Id, von, bis, stockwerk, Material, stuetzen)).ToList();
        // Gruen nur, wenn hier wirklich etwas gebaut werden kann (T-03).
        _k.Ansicht.RaumRahmen = (von, bis, stockwerk, angebote.Any(a => a.Moeglich));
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
        _k.Ansicht.ImWeg = Array.Empty<int>();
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

    /// <summary>Grund, warum die gewaehlte Raumart hier nicht geht (auch zu schmal); ohne Art wie <see cref="EinfachsterGrund"/>.</summary>
    private string? Grund(int von, int bis, int stockwerk)
    {
        if (_nurArt is null) return EinfachsterGrund(von, bis, stockwerk);
        var a = _k.Raumbau.Anbieten(_nurArt, von, bis, stockwerk, Material);
        return a.Moeglich ? null : a.Grund ?? T("Geht hier nicht.");
    }

    /// <summary>Grund, warum hier gar kein Raum passt (Ueberlappung, kein Unterbau, Gelaende); die Breite prueft das Fenster je Art.</summary>
    private string? EinfachsterGrund(int von, int bis, int stockwerk)
    {
        var p = _k.Raumbau.Anbieten("abstellraum", von, bis, stockwerk, Material);
        return p.Moeglich || p.Grund is null || p.Grund.Contains(Plan.Katalog["abstellraum"].Name) ? null : p.Grund;
    }

    /// <summary>Stockwerk nach der Mitte des gezogenen Rahmens: Wer von links oben nach rechts unten zieht, beginnt oft
    /// knapp ueber der Decke und meint trotzdem das Stockwerk darunter (T-04).</summary>
    private int Stockwerk(double startY, Mauspunkt p) =>
        Math.Max(0, (int)Math.Floor((startY + p.Meter.Y) / 2 / Plan.Katalog.RaumhoeheM));

    private static (int Von, int Bis) Strecke(int start, Mauspunkt p)
    {
        int x = (int)Math.Round(p.Meter.X);
        return (Math.Min(start, x), Math.Max(start, x));
    }
}
