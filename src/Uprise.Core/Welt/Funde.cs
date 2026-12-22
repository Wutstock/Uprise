using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Eine Fundart aus <c>Daten/funde.json</c>: Wert beim Verkauf, ob man sie ausstellen kann, Chance je gegrabenem Meter.</summary>
public sealed record Fundart(string Id, string Name, double WertEuro, bool Ausstellbar, double Chance, double AbTiefeM,
    IReadOnlyList<string> Boeden, string Text);

/// <summary>Vitrine (Annahme W2): Ruf je Vitrine mit Fund (höchstens so viele), Freizeit für Gäste in Wegreichweite.</summary>
public sealed record Vitrinenregel(string Raumart, double RufJeVitrine, int Hoechstens, double Freizeit, double ReichweiteWegmeter);

/// <summary>Ausstellungsraum (Norman R31, 22.12.2026): ein Raum mit mehreren Plätzen für Funde. Ruf je ausgestelltem Fund
/// (höchstens so viele Funde zählen), Freizeit für Gäste in Wegreichweite. Werte in <c>Daten/funde.json</c>.</summary>
public sealed record Ausstellungsregel(string Raumart, int Plaetze, double RufJeFund, int Hoechstens, double Freizeit, double ReichweiteWegmeter);

public sealed record Fundregeln(IReadOnlyList<Fundart> Arten, Vitrinenregel Vitrine, Ausstellungsregel? Ausstellung = null)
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
public sealed class Fundbuero : ISpielsystem
{
    private readonly Raumplan _plan;
    private readonly Bauwerk _bw;
    private readonly Kasse _kasse;
    private readonly HashSet<(int X, int Stockwerk)> _gegraben = new();
    private readonly List<Fund> _offen = new();
    private readonly List<Fund> _sammlung = new();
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

    /// <summary>Ausgestellte Funde (in Vitrinen oder wartend auf eine).</summary>
    public IReadOnlyList<Fund> Sammlung => _sammlung;

    public IReadOnlyCollection<(int X, int Stockwerk)> Gegraben => _gegraben;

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
            var fund = new Fund(NaechsteNr++, art.Id, m, r.Stockwerk);
            _offen.Add(fund);
            _neu.Add(new Meldung(Meldungsart.Hinweis, T("Fund beim Graben: {0} (Wert {1} €). Ausstellen oder verkaufen?", art.Name, art.WertEuro),
                m + 0.5, r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5) { Bremst = true });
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

    /// <summary>Entscheidung zu einem offenen Fund. Ausstellen geht nicht bei Öl (Grund).</summary>
    public bool Entscheiden(int nr, bool ausstellen, out string? grund)
    {
        grund = null;
        var fund = _offen.FirstOrDefault(f => f.Nr == nr);
        if (fund is null)
        {
            grund = T("Diesen Fund gibt es nicht mehr.");
            return false;
        }
        var art = Art(fund);
        if (ausstellen && !art.Ausstellbar)
        {
            grund = T("{0} lässt sich nicht ausstellen, nur verkaufen.", art.Name);
            return false;
        }
        _offen.Remove(fund);
        if (ausstellen) _sammlung.Add(fund);
        else _kasse.Buchen(Buchungsgruppe.Betrieb, T("Fund verkauft: {0}", art.Name), art.WertEuro);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Wo jeder Fund der Sammlung steht (R31): zuerst die Plätze der Ausstellungsräume, dann die Vitrinen, je nach
    /// Raum-Nummer. Funde ohne freien Platz warten in der Sammlung.</summary>
    private List<(Raum Raum, Fund Fund)> Belegung()
    {
        var plaetze = new List<Raum>();
        if (Regeln.Ausstellung is { } a)
            foreach (var r in BenutzbareRaeume(a.Raumart))
                for (int i = 0; i < a.Plaetze; i++) plaetze.Add(r);
        plaetze.AddRange(BenutzbareRaeume(Regeln.Vitrine.Raumart));
        return plaetze.Zip(_sammlung, (r, f) => (r, f)).ToList();
    }

    private IEnumerable<Raum> BenutzbareRaeume(string art) => _plan.Raeume.Where(r => r.ArtId == art && r.Benutzbar).OrderBy(r => r.Id);

    /// <summary>Vitrinen, in denen ein Fund steht.</summary>
    public IReadOnlyList<Raum> BestueckteVitrinen() =>
        Belegung().Where(b => b.Raum.ArtId == Regeln.Vitrine.Raumart).Select(b => b.Raum).ToList();

    /// <summary>Fund, der in dieser Vitrine steht (für Bild und Info), oder null.</summary>
    public Fund? InVitrine(Raum vitrine) => Belegung().Where(b => b.Raum.Id == vitrine.Id).Select(b => b.Fund).FirstOrDefault();

    /// <summary>Alle Funde in einem Raum (Vitrine: höchstens einer, Ausstellungsraum: bis zu seinen Plätzen).</summary>
    public IReadOnlyList<Fund> FundeIn(Raum raum) => Belegung().Where(b => b.Raum.Id == raum.Id).Select(b => b.Fund).ToList();

    /// <summary>Ruf-Zuschlag: je bestückte Vitrine (W2, höchstens <see cref="Vitrinenregel.Hoechstens"/>) plus je Fund
    /// in einem Ausstellungsraum (R31, höchstens <see cref="Ausstellungsregel.Hoechstens"/>).</summary>
    public double RufZusatz
    {
        get
        {
            var b = Belegung();
            double ruf = Math.Min(b.Count(x => x.Raum.ArtId == Regeln.Vitrine.Raumart), Regeln.Vitrine.Hoechstens) * Regeln.Vitrine.RufJeVitrine;
            if (Regeln.Ausstellung is { } a) ruf += Math.Min(b.Count(x => x.Raum.ArtId == a.Raumart), a.Hoechstens) * a.RufJeFund;
            return ruf;
        }
    }

    /// <summary>Freizeit-Zuschlag für ein Zimmer: der größte Zuschlag eines bestückten Raums in Wegreichweite
    /// (Vitrine W2, Ausstellungsraum R31).</summary>
    public double Freizeit(Raum zimmer)
    {
        double best = 0;
        foreach (var raum in Belegung().Select(b => b.Raum).DistinctBy(r => r.Id))
        {
            bool ausstellung = Regeln.Ausstellung is { } a && raum.ArtId == a.Raumart;
            double reichweite = ausstellung ? Regeln.Ausstellung!.ReichweiteWegmeter : Regeln.Vitrine.ReichweiteWegmeter;
            double wert = ausstellung ? Regeln.Ausstellung!.Freizeit : Regeln.Vitrine.Freizeit;
            if (wert > best && _plan.Wegmeter(zimmer, raum) is double weg && weg <= reichweite) best = wert;
        }
        return best;
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen) => Abgeben(meldungen);

    public void NachAenderung(List<Meldung> meldungen) => Abgeben(meldungen);

    private void Abgeben(List<Meldung> meldungen)
    {
        if (_neu.Count == 0) return;
        meldungen.AddRange(_neu);
        _neu.Clear();
    }

    public void Zuruecksetzen() => Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), Array.Empty<Fund>(), 1);

    /// <summary>Spielstand laden.</summary>
    public void Setzen(IEnumerable<(int X, int Stockwerk)> gegraben, IEnumerable<Fund> offen, IEnumerable<Fund> sammlung, int naechsteNr)
    {
        _gegraben.Clear();
        _gegraben.UnionWith(gegraben);
        _offen.Clear();
        _offen.AddRange(offen.Where(f => Regeln.Finde(f.ArtId) is not null));
        _sammlung.Clear();
        _sammlung.AddRange(sammlung.Where(f => Regeln.Finde(f.ArtId) is not null));
        _neu.Clear();
        NaechsteNr = Math.Max(naechsteNr, _offen.Concat(_sammlung).Select(f => f.Nr + 1).DefaultIfEmpty(1).Max());
        Geaendert?.Invoke();
    }
}
