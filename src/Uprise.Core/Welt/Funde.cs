using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Eine Fundart aus <c>Daten/funde.json</c>: Wert beim Verkauf, ob man sie ausstellen kann, Chance je gegrabenem Meter.
/// <paramref name="RufFaktor"/>: ausgestellt zählt der Fund so viel mehr (Mammutzahn, Dinosaurierknochen). <paramref name="Blindgaenger"/>:
/// kein Schatz, sondern ein Ereignis (Fundliste Nr. 10, Norman 22.12.2026): Räumdienst kostet <paramref name="WertEuro"/> (negativ),
/// die Baustelle ruht <paramref name="RuheStunden"/>.</summary>
public sealed record Fundart(string Id, string Name, double WertEuro, bool Ausstellbar, double Chance, double AbTiefeM,
    IReadOnlyList<string> Boeden, string Text, double RufFaktor = 1, bool Blindgaenger = false, double RuheStunden = 0, string Geschichte = "");

/// <summary>Was der Spieler mit einem Fund macht (Pop-up, Norman 22.12.2026). Beim Blindgänger: Räumdienst normal oder Express.</summary>
public enum Fundwahl { Inventar, Haendler, Schwarzmarkt, Raeumdienst, Express }

/// <summary>Eine Auswirkung einer Wahl für das Pop-up: Text und ob sie hilft (grün) oder schadet (rot).</summary>
public sealed record Auswirkung(string Text, bool Gut);

/// <summary>Schwarzmarkt und Räumdienst (Norman 22.12.2026, Startwerte Leyla): Schwarzmarkt zahlt mehr, kann aber auffliegen
/// (Strafe und Ruf weg auf Zeit). Räumdienst: normal oder Express (teurer, kürzer).</summary>
public sealed record Marktregel(double SchwarzmarktFaktor, double Risiko, double StrafeFaktor, double RufMalus, double RufMalusStunden,
    double ExpressEuro, double ExpressStunden);

/// <summary>Vitrine (Annahme W2): Ruf je Vitrine mit Fund (höchstens so viele), Freizeit für Gäste in Wegreichweite.</summary>
public sealed record Vitrinenregel(string Raumart, double RufJeVitrine, int Hoechstens, double Freizeit, double ReichweiteWegmeter);

/// <summary>Ausstellungsraum (Norman R31, 22.12.2026): ein Raum mit mehreren Plätzen für Funde. Ruf je ausgestelltem Fund
/// (höchstens so viele Funde zählen), Freizeit für Gäste in Wegreichweite. Werte in <c>Daten/funde.json</c>.</summary>
public sealed record Ausstellungsregel(string Raumart, int Plaetze, double RufJeFund, int Hoechstens, double Freizeit, double ReichweiteWegmeter);

public sealed record Fundregeln(IReadOnlyList<Fundart> Arten, Vitrinenregel Vitrine, Ausstellungsregel? Ausstellung = null, Marktregel? Markt = null)
{
    public static Fundregeln Standard() => Datenquelle.Json<Fundregeln>(Datenquelle.Text("funde.json"));

    public Fundart? Finde(string id) => Arten.FirstOrDefault(a => a.Id == id);
}

/// <summary>Ein Fund an einer Stelle (Meter, Kellergeschoss).</summary>
public sealed record Fund(int Nr, string ArtId, int XM, int Stockwerk);

/// <summary>
/// Funde beim Graben (Paket Welt und Untergrund, Teil D; Norman R29-2 21.12.2026): Jeder neu ausgehobene Meter eines
/// Kellerraums hat eine kleine Chance nach Schicht und Tiefe (W1: gewürfelt aus Startzahl und Stelle, beim Neuladen gleich).
/// Der Spieler entscheidet: ausstellen (Vitrine: Ruf und Freizeit) oder verkaufen (einmalig Geld). Öl nur verkaufen.
/// </summary>
/// <summary>Ein ausgestellter Fund: Raum und Platz darin (Vitrine 1 Platz, Ausstellungsraum mehrere).</summary>
public sealed record Ausstellplatz(int RaumId, int Platz, int FundNr);

/// <summary>
/// Funde beim Graben (Paket Welt und Untergrund, Teil D; Norman R29-2 21.12.2026): Jeder neu ausgehobene Meter eines
/// Kellerraums hat eine kleine Chance nach Schicht und Tiefe (W1: gewürfelt aus Startzahl und Stelle, beim Neuladen gleich).
/// Der Spieler entscheidet: behalten (ins Inventar) oder verkaufen (einmalig Geld). Norman 22.12.2026: Behaltene Funde liegen im
/// Inventar (Verwaltung), bis der Spieler sie selbst in einen freien Platz einer Vitrine oder eines Ausstellungsraums legt.
/// </summary>
public sealed class Fundbuero : ISpielsystem
{
    private readonly Raumplan _plan;
    private readonly Bauwerk _bw;
    private readonly Kasse _kasse;
    private readonly HashSet<(int X, int Stockwerk)> _gegraben = new();
    private readonly List<Fund> _offen = new();
    private readonly List<Fund> _sammlung = new();
    private readonly List<Ausstellplatz> _plaetze = new();
    private readonly List<Meldung> _neu = new();

    public Fundbuero(Fundregeln regeln, Raumplan plan, Bauwerk bauwerk, Kasse kasse)
    {
        Regeln = regeln;
        _plan = plan;
        _bw = bauwerk;
        _kasse = kasse;
        _plan.Ausgehoben += Ausgehoben;
    }

    public Fundregeln Regeln { get; }

    /// <summary>Nur im Motel wird gefunden (im Sandkasten graeben sonst Beispielbauten Schaetze aus).</summary>
    public Func<bool> Aktiv { get; set; } = () => true;

    public int NaechsteNr { get; private set; } = 1;

    /// <summary>Funde, über die der Spieler noch entscheiden muss (ältester zuerst).</summary>
    public IReadOnlyList<Fund> Offen => _offen;

    /// <summary>Alle behaltenen Funde (im Inventar oder ausgestellt).</summary>
    public IReadOnlyList<Fund> Sammlung => _sammlung;

    /// <summary>Gespeicherte Plätze (auch solche, deren Raum gerade nicht benutzbar ist).</summary>
    public IReadOnlyList<Ausstellplatz> Plaetze => _plaetze;

    public IReadOnlyCollection<(int X, int Stockwerk)> Gegraben => _gegraben;

    /// <summary>Blindgänger: so viele Spielstunden ruht die Baustelle noch.</summary>
    public double RuhtNochStunden { get; private set; }

    public event Action? Geaendert;

    public Fundart Art(Fund f) => Regeln.Finde(f.ArtId) ?? throw new InvalidOperationException(T("Fundart „{0}“ gibt es nicht.", f.ArtId));

    private void Ausgehoben(Raum r)
    {
        if (!Aktiv() || r.Stockwerk >= 0) return;
        double tiefe = Kellerregeln.MitteM(r.Stockwerk, _plan.Katalog.RaumhoeheM);
        for (int m = r.VonM; m < r.BisM; m++)
        {
            if (!_gegraben.Add((m, r.Stockwerk))) continue;
            if (Wuerfeln(m, r.Stockwerk, tiefe) is not { } art) continue;
            double x = m + 0.5, y = r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5;
            _offen.Add(new Fund(NaechsteNr++, art.Id, m, r.Stockwerk));
            if (art.Blindgaenger)
            {
                // Bis der Spieler den Räumdienst ruft, ruht die Kellerbaustelle schon (Sperrzone).
                _neu.Add(new Meldung(Meldungsart.Warnung, T("{0} beim Graben! Die Kellerbaustelle ist gesperrt, bis der Räumdienst da war.", art.Name), x, y)
                    { Bremst = true });
                continue;
            }
            _neu.Add(new Meldung(Meldungsart.Hinweis, T("Fund beim Graben: {0} (Wert {1} €). Behalten oder verkaufen?", art.Name, art.WertEuro), x, y)
                { Bremst = true });
        }
        Geaendert?.Invoke();
    }

    /// <summary>W1: fest aus Startzahl, Meter und Geschoss; seltene Arten zuerst (Reihenfolge der Datei).</summary>
    private Fundart? Wuerfeln(int meter, int stockwerk, double tiefe)
    {
        string boden = _bw.Boden.ArtBei(meter + 0.5, tiefe, _bw.Regeln).Id;
        for (int i = 0; i < Regeln.Arten.Count; i++)
        {
            var a = Regeln.Arten[i];
            if (tiefe < a.AbTiefeM || !a.Boeden.Contains(boden)) continue;
            if (Zufall(_bw.Boden.Startzahl, meter, stockwerk, i) < a.Chance) return a;
        }
        return null;
    }

    private static double Zufall(int startzahl, int meter, int stockwerk, int art)
    {
        unchecked
        {
            uint h = (uint)(startzahl * 73856093) ^ (uint)(meter * 19349663) ^ (uint)(stockwerk * 83492791) ^ (uint)(art * 2654435761u) ^ 0x5bd1e995u;
            h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
            return h / (double)uint.MaxValue;
        }
    }

    /// <summary>Entscheidung zu einem offenen Fund: behalten (ins Inventar) oder beim Händler verkaufen.</summary>
    public bool Entscheiden(int nr, bool behalten, out string? grund) => Entscheiden(nr, behalten ? Fundwahl.Inventar : Fundwahl.Haendler, out grund);

    private Marktregel Markt => Regeln.Markt ?? new Marktregel(1, 0, 0, 0, 0, 0, 0);

    /// <summary>Welche Wahlen das Pop-up für diesen Fund anbietet.</summary>
    public IReadOnlyList<Fundwahl> Wahlen(Fund fund) => Art(fund).Blindgaenger
        ? new[] { Fundwahl.Raeumdienst, Fundwahl.Express }
        : Regeln.Markt is null ? new[] { Fundwahl.Inventar, Fundwahl.Haendler } : new[] { Fundwahl.Inventar, Fundwahl.Haendler, Fundwahl.Schwarzmarkt };

    /// <summary>Was eine Wahl bringt (grün) und kostet (rot); das Pop-up zeigt es über den Knöpfen.</summary>
    public IReadOnlyList<Auswirkung> Auswirkungen(Fund fund, Fundwahl wahl)
    {
        var a = Art(fund);
        var m = Markt;
        double rufAus = Regeln.Ausstellung?.RufJeFund ?? Regeln.Vitrine.RufJeVitrine;
        return wahl switch
        {
            Fundwahl.Inventar when a.Ausstellbar => new[] { new Auswirkung(T("Ausstellen möglich: Ruf +{0:0.##}", rufAus * a.RufFaktor), true),
                new Auswirkung(T("Später verkaufen geht noch"), true), new Auswirkung(T("Kein Geld jetzt"), false) },
            Fundwahl.Inventar => new[] { new Auswirkung(T("Später verkaufen geht noch"), true), new Auswirkung(T("Lässt sich nicht ausstellen"), false),
                new Auswirkung(T("Kein Geld jetzt"), false) },
            Fundwahl.Haendler => new[] { new Auswirkung(T("+{0} € sofort", a.WertEuro), true), new Auswirkung(T("Sicher und legal"), true) },
            Fundwahl.Schwarzmarkt => new[] { new Auswirkung(T("+{0} € sofort", Math.Round(a.WertEuro * m.SchwarzmarktFaktor)), true),
                new Auswirkung(T("{0:0} % Risiko: Strafe −{1} € und Ruf −{2:0.##} für {3} Tage", m.Risiko * 100, Math.Round(a.WertEuro * m.StrafeFaktor),
                    m.RufMalus, m.RufMalusStunden / 24), false) },
            Fundwahl.Raeumdienst => new[] { new Auswirkung(T("Kosten −{0} €", -a.WertEuro), false), new Auswirkung(T("Keller ruht {0} Stunden", a.RuheStunden), false),
                new Auswirkung(T("Der Rest der Baustelle läuft weiter"), true) },
            Fundwahl.Express => new[] { new Auswirkung(T("Kosten −{0} €", m.ExpressEuro), false), new Auswirkung(T("Keller ruht nur {0} Stunden", m.ExpressStunden), true),
                new Auswirkung(T("Der Rest der Baustelle läuft weiter"), true) },
            _ => Array.Empty<Auswirkung>(),
        };
    }

    /// <summary>Ruf-Abzug, solange ein aufgeflogener Schwarzmarkt-Verkauf nachwirkt.</summary>
    public double RufMalusNochStunden { get; private set; }

    /// <summary>Entscheidung zu einem offenen Fund (Pop-up, Norman 22.12.2026).</summary>
    public bool Entscheiden(int nr, Fundwahl wahl, out string? grund)
    {
        grund = null;
        var fund = _offen.FirstOrDefault(f => f.Nr == nr);
        if (fund is null)
        {
            grund = T("Diesen Fund gibt es nicht mehr.");
            return false;
        }
        if (!Wahlen(fund).Contains(wahl))
        {
            grund = T("Das geht bei diesem Fund nicht.");
            return false;
        }
        var a = Art(fund);
        var m = Markt;
        _offen.Remove(fund);
        switch (wahl)
        {
            case Fundwahl.Inventar:
                _sammlung.Add(fund);
                break;
            case Fundwahl.Haendler:
                _kasse.Buchen(Buchungsgruppe.Betrieb, T("Fund verkauft: {0}", a.Name), a.WertEuro);
                break;
            case Fundwahl.Schwarzmarkt:
                _kasse.Buchen(Buchungsgruppe.Betrieb, T("Fund auf dem Schwarzmarkt verkauft: {0}", a.Name), Math.Round(a.WertEuro * m.SchwarzmarktFaktor));
                if (Zufall(_bw.Boden.Startzahl, fund.Nr, 0, 99) < m.Risiko)
                {
                    _kasse.Buchen(Buchungsgruppe.Betrieb, T("Strafe: Schwarzmarkt-Verkauf aufgeflogen ({0})", a.Name), -Math.Round(a.WertEuro * m.StrafeFaktor));
                    RufMalusNochStunden = Math.Max(RufMalusNochStunden, m.RufMalusStunden);
                    _neu.Add(new Meldung(Meldungsart.Warnung, T("Aufgeflogen! Die Zeitung berichtet über den Schwarzmarkt-Verkauf ({0}). Strafe und Ruf −{1:0.##} für {2} Tage.",
                        a.Name, m.RufMalus, m.RufMalusStunden / 24)) { Bremst = true });
                }
                break;
            case Fundwahl.Raeumdienst:
                _kasse.Buchen(Buchungsgruppe.Bau, T("Kampfmittelräumdienst: {0}", a.Name), a.WertEuro);
                RuhtNochStunden = Math.Max(RuhtNochStunden, a.RuheStunden);
                break;
            case Fundwahl.Express:
                _kasse.Buchen(Buchungsgruppe.Bau, T("Kampfmittelräumdienst (Express): {0}", a.Name), -m.ExpressEuro);
                RuhtNochStunden = Math.Max(RuhtNochStunden, m.ExpressStunden);
                break;
        }
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Einen behaltenen Fund verkaufen (aus dem Inventar oder aus seinem Platz).</summary>
    public bool Verkaufen(int nr, out string? grund)
    {
        grund = null;
        var fund = _sammlung.FirstOrDefault(f => f.Nr == nr);
        if (fund is null)
        {
            grund = T("Diesen Fund gibt es nicht mehr.");
            return false;
        }
        _sammlung.Remove(fund);
        _plaetze.RemoveAll(p => p.FundNr == nr);
        _kasse.Buchen(Buchungsgruppe.Betrieb, T("Fund verkauft: {0}", Art(fund).Name), Art(fund).WertEuro);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Wie viele Plätze ein Raum für Funde hat: Vitrine 1, Ausstellungsraum laut Regel, sonst 0.</summary>
    public int PlaetzeIn(Raum raum) =>
        raum.ArtId == Regeln.Vitrine.Raumart ? 1 : Regeln.Ausstellung is { } a && raum.ArtId == a.Raumart ? a.Plaetze
        : Skylobby is { } s && raum.ArtId == s.Raumart ? s.FundPlaetze : 0;

    /// <summary>Skylobby (Norman R32): Plätze für Funde, dort zählen sie mit <see cref="Skylobbyregeln.FundFaktor"/> mehr.</summary>
    public Skylobbyregeln? Skylobby { get; set; }

    /// <summary>Hat die Skylobby gerade offen (Aufzug und Strom)? Sonst zählen die Funde dort nicht (S2, Norman 26.12.2026).</summary>
    public Func<bool> SkylobbyOffen { get; set; } = () => true;

    private bool Gueltig(Ausstellplatz p) =>
        _plan.Raeume.FirstOrDefault(r => r.Id == p.RaumId) is { } r && p.Platz < PlaetzeIn(r) && _sammlung.Any(f => f.Nr == p.FundNr);

    /// <summary>Funde im Inventar: behalten, aber in keinem Platz (oder ihr Raum ist abgerissen).</summary>
    public IReadOnlyList<Fund> Inventar => _sammlung.Where(f => !_plaetze.Any(p => p.FundNr == f.Nr && Gueltig(p))).ToList();

    /// <summary>Die Plätze eines Raums: je Platz der Fund darin oder null (leer).</summary>
    public IReadOnlyList<Fund?> PlaetzeVon(Raum raum)
    {
        var liste = new Fund?[PlaetzeIn(raum)];
        foreach (var p in _plaetze.Where(p => p.RaumId == raum.Id && Gueltig(p)))
            liste[p.Platz] = _sammlung.First(f => f.Nr == p.FundNr);
        return liste;
    }

    /// <summary>Einen Fund aus dem Inventar in einen Platz legen; ein Fund, der dort lag, geht zurück ins Inventar.</summary>
    public bool Einlegen(Raum raum, int platz, int nr, out string? grund)
    {
        grund = null;
        var fund = Inventar.FirstOrDefault(f => f.Nr == nr);
        if (fund is null) grund = T("Der Fund liegt nicht im Inventar.");
        else if (!Art(fund).Ausstellbar) grund = T("{0} lässt sich nicht ausstellen, nur verkaufen.", Art(fund).Name);
        else if (platz < 0 || platz >= PlaetzeIn(raum)) grund = T("Hier ist kein Platz für Funde.");
        if (grund is not null) return false;
        _plaetze.RemoveAll(p => (p.RaumId == raum.Id && p.Platz == platz) || p.FundNr == nr);
        _plaetze.Add(new Ausstellplatz(raum.Id, platz, nr));
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Den Fund aus einem Platz zurück ins Inventar nehmen.</summary>
    public void Herausnehmen(Raum raum, int platz)
    {
        if (_plaetze.RemoveAll(p => p.RaumId == raum.Id && p.Platz == platz) > 0) Geaendert?.Invoke();
    }

    /// <summary>Ausgestellte Funde, die gerade wirken (Raum benutzbar), mit ihrem Raum.</summary>
    private List<(Raum Raum, Fund Fund)> Wirksam() =>
        _plaetze.Where(Gueltig).Select(p => (Raum: _plan.Raeume.First(r => r.Id == p.RaumId), Fund: _sammlung.First(f => f.Nr == p.FundNr)))
            .Where(x => x.Raum.Benutzbar).ToList();

    /// <summary>Vitrinen, in denen ein Fund steht.</summary>
    public IReadOnlyList<Raum> BestueckteVitrinen() =>
        Wirksam().Where(b => b.Raum.ArtId == Regeln.Vitrine.Raumart).Select(b => b.Raum).ToList();

    /// <summary>Fund, der in dieser Vitrine steht (für Bild und Info), oder null.</summary>
    public Fund? InVitrine(Raum vitrine) => PlaetzeVon(vitrine).FirstOrDefault();

    /// <summary>Ruf-Zuschlag: je bestückte Vitrine (W2, die besten <see cref="Vitrinenregel.Hoechstens"/>) plus je Fund in einem
    /// Ausstellungsraum (R31, die besten <see cref="Ausstellungsregel.Hoechstens"/>); seltene Stücke zählen mit ihrem Ruf-Faktor mehr.</summary>
    public double RufZusatz
    {
        get
        {
            double malus = RufMalusNochStunden > 0 ? Markt.RufMalus : 0;
            var w = Wirksam();
            double Summe(string art, int hoechstens, double je) =>
                w.Where(x => x.Raum.ArtId == art).Select(x => Art(x.Fund).RufFaktor).OrderByDescending(f => f).Take(hoechstens).Sum() * je;
            double ruf = Summe(Regeln.Vitrine.Raumart, Regeln.Vitrine.Hoechstens, Regeln.Vitrine.RufJeVitrine);
            if (Regeln.Ausstellung is { } a) ruf += Summe(a.Raumart, a.Hoechstens, a.RufJeFund);
            if (Skylobby is { } s && Regeln.Ausstellung is { } aus && SkylobbyOffen()) ruf += Summe(s.Raumart, s.FundPlaetze, aus.RufJeFund * s.FundFaktor);
            return ruf - malus;
        }
    }

    /// <summary>Freizeit-Zuschlag für ein Zimmer: der größte Zuschlag eines bestückten Raums in Wegreichweite
    /// (Vitrine W2, Ausstellungsraum R31).</summary>
    public double Freizeit(Raum zimmer)
    {
        double best = 0;
        foreach (var raum in Wirksam().Select(b => b.Raum).DistinctBy(r => r.Id))
        {
            bool ausstellung = Regeln.Ausstellung is { } a && raum.ArtId == a.Raumart;
            double reichweite = ausstellung ? Regeln.Ausstellung!.ReichweiteWegmeter : Regeln.Vitrine.ReichweiteWegmeter;
            double wert = ausstellung ? Regeln.Ausstellung!.Freizeit : Regeln.Vitrine.Freizeit;
            if (wert > best && _plan.Wegmeter(zimmer, raum) is double weg && weg <= reichweite) best = wert;
        }
        return best;
    }

    /// <summary>Für die Baufirma: ruht die Kellerbaustelle wegen eines Blindgängers (gesperrt bis zur Entscheidung, dann Räumdienst)?</summary>
    public bool BaustelleRuht => RuhtNochStunden > 0 || _offen.Any(f => Art(f).Blindgaenger);

    /// <summary>Der Zeitlauf hält genau dann an, wenn der Räumdienst fertig ist.</summary>
    public double StundenBisZumNaechstenTermin => RuhtNochStunden > 0 ? RuhtNochStunden : double.PositiveInfinity;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        if (RufMalusNochStunden > 0) RufMalusNochStunden = Math.Max(0, RufMalusNochStunden - stunden);
        if (RuhtNochStunden > 0)
        {
            RuhtNochStunden = Math.Max(0, RuhtNochStunden - stunden);
            if (RuhtNochStunden == 0)
            {
                meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Der Räumdienst ist fertig. Auf der Baustelle wird wieder gearbeitet.")));
                Geaendert?.Invoke();
            }
        }
        Abgeben(meldungen);
    }

    public void NachAenderung(List<Meldung> meldungen) => Abgeben(meldungen);

    private void Abgeben(List<Meldung> meldungen)
    {
        if (_neu.Count == 0) return;
        meldungen.AddRange(_neu);
        _neu.Clear();
    }

    public void Zuruecksetzen() => Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), Array.Empty<Fund>(), 1);

    /// <summary>Spielstand laden.</summary>
    public void Setzen(IEnumerable<(int X, int Stockwerk)> gegraben, IEnumerable<Fund> offen, IEnumerable<Fund> sammlung, int naechsteNr,
        IEnumerable<Ausstellplatz>? plaetze = null, double ruhtNochStunden = 0, double rufMalusStunden = 0)
    {
        _gegraben.Clear();
        _gegraben.UnionWith(gegraben);
        _offen.Clear();
        _offen.AddRange(offen.Where(f => Regeln.Finde(f.ArtId) is not null));
        _sammlung.Clear();
        _sammlung.AddRange(sammlung.Where(f => Regeln.Finde(f.ArtId) is not null));
        _plaetze.Clear();
        if (plaetze is not null) _plaetze.AddRange(plaetze.Where(p => _sammlung.Any(f => f.Nr == p.FundNr)));
        RuhtNochStunden = Math.Max(0, ruhtNochStunden);
        RufMalusNochStunden = Math.Max(0, rufMalusStunden);
        _neu.Clear();
        NaechsteNr = Math.Max(naechsteNr, _offen.Concat(_sammlung).Select(f => f.Nr + 1).DefaultIfEmpty(1).Max());
        Geaendert?.Invoke();
    }
}
