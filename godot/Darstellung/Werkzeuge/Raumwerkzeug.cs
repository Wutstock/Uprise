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
    /// nach der Forschung; starke Stahlstützen bekommen Stahldecken), sonst aus Holz (Bauplan 0.4, 7.3; Annahme H-A6).</summary>
    public string Material =>
        _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Stuetze, _k.Material) && _k.Katalog.Erlaubt(Uprise.Core.BauteilArt.Decke, _k.Katalog.DeckenmaterialZu(_k.Material))
        && _k.Welt.MaterialErforscht(_k.Material, Uprise.Core.BauteilArt.Stuetze) ? _k.Material : "holz";

    private readonly Werkzeugkontext _k;
    /// <summary>Fest eingestellte Raumart (Treppe, Flur unter „Wege“); null = Raumart aus der Leiste.</summary>
    private readonly Werkzeug _art;
    private readonly bool _fest;
    private string? _nurArt;
    /// <summary>Startpunkt des Rahmens: Meter waagrecht (gerundet) und Hoehe in Metern.</summary>
    private (int X, double Y)? _start;
    /// <summary>Rahmen, fuer den „Raum einrichten“ gerade offen ist: seine Raender lassen sich noch ziehen (T-14).</summary>
    private (int Von, int Bis, int Stockwerk, string? NurArt)? _offen;
    /// <summary>Offener Rahmen, der beim Ziehen eines neuen verworfen wird (T-32a: nicht mehr still verlieren).</summary>
    private (int Von, int Bis, int Stockwerk, string? NurArt)? _verworfen;
    /// <summary>Beim Ziehen an einem Rand bleibt das Stockwerk fest.</summary>
    private int? _festesStockwerk;

    /// <summary>Wie nah (in Metern) die Maus am Rand sein muss, um ihn zu greifen.</summary>
    private const double Greifweite = 0.45;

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
        // Rand des offenen Rahmens gegriffen: der andere Rand bleibt stehen (Norman 09.12.2026, T-14).
        if (Griff(p) is { } fest && _offen is { } o)
        {
            _start = (fest, (o.Stockwerk + 0.5) * Plan.Katalog.RaumhoeheM);
            _festesStockwerk = o.Stockwerk;
        }
        else
        {
            _verworfen = _offen;
            _start = ((int)Math.Round(x), y);
            _festesStockwerk = null;
        }
        Bewegt(p);
    }

    /// <summary>Liegt die Maus auf dem linken oder rechten Rand des offenen Rahmens? Dann der Rand, der stehen bleibt.</summary>
    private int? Griff(Mauspunkt p)
    {
        if (_offen is not { } o || _start is not null) return null;
        var (x, y) = p.Meter;
        double h = Plan.Katalog.RaumhoeheM;
        if (y < o.Stockwerk * h || y > (o.Stockwerk + 1) * h) return null;
        if (Math.Abs(x - o.Von) <= Greifweite) return o.Bis;
        if (Math.Abs(x - o.Bis) <= Greifweite) return o.Von;
        return null;
    }

    /// <summary>Fuer die Eingabeprobe: ist gerade ein Rahmen mit Griffen offen?</summary>
    internal bool GriffeOffen => _offen is not null;

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        bool amRand = Griff(p) is not null;
        Godot.Input.SetDefaultCursorShape(amRand || _festesStockwerk is not null ? Godot.Input.CursorShape.Hsize : Godot.Input.CursorShape.Arrow);
        if (amRand)
        {
            _k.Ui.CursorHinweis(T("Rand ziehen: Breite ändern"), p.Bildschirm, true);
            return;
        }
        if (_start is not { } s)
        {
            _k.Ui.CursorHinweis(_nurArt is null ? T("Rahmen ziehen: Raum bauen") : T("Rahmen ziehen: {0} bauen", Plan.Katalog.AuswahlName(_nurArt)),
                p.Bildschirm, true);
            _k.Ansicht.QueueRedraw();
            return;
        }
        var (von, bis) = Strecke(s.X, p);
        int stockwerk = _festesStockwerk ?? Stockwerk(s.Y, p);
        _k.Ansicht.Sonnen = default;
        string? grund = bis - von < 1 ? null : Grund(von, bis, stockwerk);
        _k.Ansicht.RaumRahmen = (von, bis, stockwerk, grund is null);
        _k.Ansicht.ImWeg = bis - von < 1 ? Array.Empty<int>() : Plan.Ueberlappende(von, bis, stockwerk).Select(r => r.Id).ToList();
        string gewinn = grund is null ? Gewinn(_nurArt, von, bis, stockwerk) : "";
        _k.Ui.CursorHinweis(grund is null ? T("{0} m breit, {1}, Tragwerk aus {2}", bis - von, Infotexte.Stockwerk(stockwerk), _k.Katalog[Material].Name)
                + (gewinn == "" ? "" : "\n" + gewinn)
            : grund, p.Bildschirm, grund is null);
        _k.Ansicht.QueueRedraw();
    }

    public void Losgelassen(Mauspunkt p)
    {
        if (_start is not { } s) return;
        var (von, bis) = Strecke(s.X, p);
        int stockwerk = _festesStockwerk ?? Stockwerk(s.Y, p);
        var vorher = _offen;
        var verworfen = _verworfen;
        _verworfen = null;
        Abbrechen();
        if (bis - von < 1)
        {
            if (vorher is { } v) Anbieten(v.Von, v.Bis, v.Stockwerk, v.NurArt); // Rand zu weit gezogen oder nur geklickt: alter Rahmen bleibt
            return;
        }
        // War der Rahmen rot, gibt es nichts einzurichten: Grund melden statt eines Fensters ohne Bauen (T-03).
        // Ein offener alter Rahmen bleibt dann stehen (T-32a).
        if (Grund(von, bis, stockwerk) is { } grund)
        {
            _k.Ui.CursorHinweis(null, p.Bildschirm, true);
            if (verworfen is { } bleibt) Anbieten(bleibt.Von, bleibt.Bis, bleibt.Stockwerk, bleibt.NurArt);
            _k.Ui.Meldung(verworfen is null ? grund : grund + " " + T("Der vorige Rahmen bleibt offen."), fehler: true);
            return;
        }
        // Ein neuer Rahmen ersetzt den alten, nicht gebauten: sagen statt still verlieren (Norman 10.12.2026, T-32a).
        if (verworfen is { } alt)
            _k.Ui.Meldung(T("Voriger Rahmen ({0} m, {1}) nicht gebaut, verworfen.", alt.Bis - alt.Von, Infotexte.Stockwerk(alt.Stockwerk)));
        Anbieten(von, bis, stockwerk, _nurArt);
    }

    /// <summary>Fenster „Raum einrichten“ fuer diese Stelle oeffnen (auch aus dem Rechtsklick-Menue); mit <paramref name="nurArt"/>
    /// nur diese Raumart.</summary>
    public void Anbieten(int von, int bis, int stockwerk, string? nurArt = null, Stuetzenplan? stuetzen = null)
    {
        // Ohne gewaehlte Art alle Raumarten ausser Treppe und Flur (die stehen unter „Wege“, Norman 09.12.2026);
        // „Gästezimmer“ bietet alle drei Stufen an, was nicht passt, ist grau mit Grund (T-38).
        var angebote = _k.Raumbau.Angebote(Plan.Katalog.Auswahl(nurArt), von, bis, stockwerk, Material, stuetzen);
        // Gruen nur, wenn hier wirklich etwas gebaut werden kann (T-03).
        _k.Ansicht.RaumRahmen = (von, bis, stockwerk, angebote.Any(a => a.Moeglich));
        _k.Ansicht.RaumAngebot = angebote.FirstOrDefault(a => a.Moeglich);
        _k.Ansicht.EngstellenZeigen = _k.Welt.StatikWarnzeichen;
        _k.Ansicht.QueueRedraw(); // Stuetzen sofort an der neuen Stelle zeigen, nicht erst bei der naechsten Mausbewegung (T-29)
        string gewinn = Gewinn(nurArt, von, bis, stockwerk);
        _k.Ui.Raumfenster.GeldPruefen = a => _k.Welt.Kasse.Grund(a.GesamtEuro);
        _k.Ui.Raumfenster.EinbauName = id => _k.Welt.Einbauten.Regeln[id].Name;
        _k.Ui.Raumfenster.EinbauWirkung = id => _k.Welt.Einbauten.Regeln[id].Wirkungstext(1);
        _k.Ui.Raumfenster.GeldFehlt = grund =>
        {
            _k.Ui.Meldung(grund, fehler: true);
            _k.Ansicht.GeldFehltBisMs = Godot.Time.GetTicksMsec() + 1500;
            _k.Ansicht.QueueRedraw();
        };
        _k.Ui.RaumAnbieten(Plan, angebote, Bauen, () =>
        {
            _offen = null;
            _k.Ansicht.RaumGriffe = false;
            _k.Ansicht.RaumRahmen = null;
            _k.Ansicht.RaumAngebot = null;
            _k.Ansicht.QueueRedraw();
        }, _k.Welt.StatikWarnzeichen, _k.Katalog[Material].Name,
            neu => Anbieten(von, bis, stockwerk, nurArt, neu), // neu gerechnet nach jedem Klick (UI-Konzept 3.3, F-03)
            _k.Welt.Art == Uprise.Core.Welt.Spielart.Motel
                ? string.Join("\n", new[] { _k.Welt.Auskunft.Vorschau(angebote[0].ArtId, von, bis, stockwerk), gewinn }.Where(z => !string.IsNullOrEmpty(z)))
                : null);
        _offen = (von, bis, stockwerk, nurArt);
        _k.Ansicht.RaumGriffe = true;
    }

    /// <summary>Sonnen an den freien Seiten zeigen und sagen, was die Stelle einbringt (Paket Bauformen, Teil E); nur im Motel.</summary>
    private string Gewinn(string? nurArt, int von, int bis, int stockwerk)
    {
        string art = Plan.Katalog.Auswahl(nurArt)[0].Id; // alle Zimmerstufen bekommen gleich viel
        if (_k.Welt.Art != Uprise.Core.Welt.Spielart.Motel || bis - von < 1) return "";
        var v = _k.Welt.Bauformen.Planen(art, von, bis, stockwerk);
        _k.Ansicht.Sonnen = (v.SonneLinks, v.SonneRechts);
        return Bauformtexte.Vorschau(_k.Welt.Bauformen, v);
    }

    public void Abbrechen()
    {
        _start = null;
        _verworfen = null;
        _offen = null;
        _festesStockwerk = null;
        _k.Ansicht.RaumGriffe = false;
        Godot.Input.SetDefaultCursorShape(Godot.Input.CursorShape.Arrow);
        _k.Ansicht.RaumRahmen = null;
        _k.Ansicht.ImWeg = Array.Empty<int>();
        _k.Ansicht.QueueRedraw();
    }

    private void Bauen(Raumangebot angebot)
    {
        _offen = null;
        _k.Ansicht.RaumGriffe = false;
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

    /// <summary>Grund, warum die gewaehlte Raumart (oder keine Zimmerstufe) hier nicht geht (auch zu schmal); ohne Art wie <see cref="EinfachsterGrund"/>.</summary>
    private string? Grund(int von, int bis, int stockwerk)
    {
        if (_nurArt is null) return EinfachsterGrund(von, bis, stockwerk);
        // Bei „Gästezimmer“ ist der Rahmen gruen, sobald eine Stufe passt; sonst der Grund der einfachsten Stufe.
        var angebote = Plan.Katalog.Auswahl(_nurArt).Select(a => _k.Raumbau.Anbieten(a.Id, von, bis, stockwerk, Material)).ToList();
        return angebote.Any(a => a.Moeglich) ? null : angebote[0].Grund ?? T("Geht hier nicht.");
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
        Math.Max(Math.Min(Raumplan.KellerStockwerk, Plan.Katalog.Keller.TiefstesStockwerk), (int)Math.Floor((startY + p.Meter.Y) / 2 / Plan.Katalog.RaumhoeheM));

    private static (int Von, int Bis) Strecke(int start, Mauspunkt p)
    {
        int x = (int)Math.Round(p.Meter.X);
        return (Math.Min(start, x), Math.Max(start, x));
    }
}
