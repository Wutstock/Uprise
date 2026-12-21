using Uprise.Core.Statik;

namespace Uprise.Core.Boden;

/// <summary>
/// Wie weit der Bau schon eingesunken ist (Bauplan 0.3, Abschnitt 10): je Fundament am linken und rechten Ende
/// (dazwischen gerade), je freiem Fuss eine Setzung je X. Meter, positiv = nach unten.
/// </summary>
public sealed class Setzungen
{
    private readonly Dictionary<int, (double Links, double Rechts)> _fundamente = new();
    private readonly SortedDictionary<int, double> _fuesse = new();

    public IReadOnlyDictionary<int, (double Links, double Rechts)> Fundamente => _fundamente;

    /// <summary>Setzung freier Fuesse je X (Viertelmeter).</summary>
    public IReadOnlyDictionary<int, double> Fuesse => _fuesse;

    public bool Leer => _fundamente.Count == 0 && _fuesse.Count == 0;

    public void SetzeFundament(int id, double links, double rechts) => _fundamente[id] = (links, rechts);

    public void SetzeFuss(int xViertel, double meter)
    {
        if (meter == 0) _fuesse.Remove(xViertel);
        else _fuesse[xViertel] = meter;
    }

    public (double Links, double Rechts) Fundament(int id) => _fundamente.GetValueOrDefault(id);

    public double Fuss(int xViertel) => _fuesse.GetValueOrDefault(xViertel);

    public void Entferne(int fundamentId) => _fundamente.Remove(fundamentId);

    public void Leeren()
    {
        _fundamente.Clear();
        _fuesse.Clear();
    }

    /// <summary>
    /// Setzung an jeder Stelle der Bodenlinie fuer die Statik: auf einem Fundament dessen Gerade, sonst der freie Fuss.
    /// null, wenn nichts eingesunken ist (dann rechnet die Statik wie in Stufe 0.2).
    /// </summary>
    public Func<int, double>? Funktion(IEnumerable<Bauteil> bauteile)
    {
        if (Leer) return null;
        var fundamente = bauteile.Where(b => b.IstFundament).OrderBy(b => b.Start.X).ToArray();
        return x =>
        {
            foreach (var f in fundamente)
            {
                if (f.Start.X > x) break;
                if (x > f.Ende.X) continue;
                var (l, r) = Fundament(f.Id);
                double t = f.Ende.X == f.Start.X ? 0 : (x - f.Start.X) / (double)(f.Ende.X - f.Start.X);
                return l + t * (r - l);
            }
            return Fuss(x);
        };
    }
}

/// <summary>
/// Eine Stelle, an der der Bau auf dem Boden steht: ein Fundament oder ein Fuss ohne Fundament (Bauplan 0.3, 4.2).
/// Bodendruck = Last ÷ Flaeche; je Ende Bodenart, Anteil der Tragfaehigkeit und Einsinken in cm je Spieltag.
/// </summary>
public sealed record Gruendung(
    int? FundamentId,
    int XVon,
    int XBis,
    int TiefeMeter,
    double FlaecheM2,
    double LastKN,
    Bodenart Links,
    Bodenart Rechts,
    double CmJeTagLinks,
    double CmJeTagRechts,
    bool FehltFundament = false)
{
    public double DruckKNm2 => FlaecheM2 > 0 ? Math.Max(0, LastKN) / FlaecheM2 : 0;

    public double AnteilLinks => DruckKNm2 / Links.TraegtKNm2;
    public double AnteilRechts => DruckKNm2 / Rechts.TraegtKNm2;

    /// <summary>Der hoehere der beiden Anteile (die schwaechere Stelle).</summary>
    public double Anteil => Math.Max(AnteilLinks, AnteilRechts);

    /// <summary>Die schwaechere der beiden Bodenarten.</summary>
    public Bodenart Boden => Links.TraegtKNm2 <= Rechts.TraegtKNm2 ? Links : Rechts;

    public double CmJeTag => Math.Max(CmJeTagLinks, CmJeTagRechts);

    public bool Enthaelt(int xViertel) => xViertel >= XVon && xViertel <= XBis;
}

/// <summary>Bodendruck und Einsinken (Bauplan 0.3, 4.2 und 4.3).</summary>
public static class Gruendungsrechnung
{
    /// <summary>Wie ein Fuss auf einem Kellerraum zählt: wie ein schmales Fundament (1 m breit), das bis zum Boden des
    /// tiefsten Kellers reicht (R26-1; Paket Welt und Untergrund, Teil C).</summary>
    public const double KellerBreite = 1.0;

    /// <summary>Alle Gruendungen: jedes Fundament und jeder Fuss am Boden, der nicht auf einem Fundament steht.</summary>
    public static IReadOnlyList<Gruendung> Ermitteln(IReadOnlyCollection<Bauteil> bauteile, Statikergebnis statik,
        Bodenkarte boden, Regelwerk regeln, Materialkatalog katalog, Func<int, int?>? kellerTiefe = null)
    {
        var fundamente = bauteile.Where(b => b.IstFundament).OrderBy(b => b.Start.X).ToList();
        var lastJeFundament = new Dictionary<int, double>();
        var lastJeFuss = new SortedDictionary<int, double>();
        foreach (var kraft in statik.Bodenkraefte)
        {
            if (kraft.Ort.Y != 0) continue;
            var f = fundamente.FirstOrDefault(x => x.Start.X <= kraft.Ort.X && kraft.Ort.X <= x.Ende.X);
            if (f is not null) lastJeFundament[f.Id] = lastJeFundament.GetValueOrDefault(f.Id) + kraft.KN;
            else lastJeFuss[kraft.Ort.X] = lastJeFuss.GetValueOrDefault(kraft.Ort.X) + kraft.KN;
        }

        var ergebnis = new List<Gruendung>();
        foreach (var f in fundamente)
        {
            double flaeche = f.LaengeMeter * Materialkatalog.GebaeudetiefeMeter;
            // Ein wenig nach innen, damit an einer Abschnittsgrenze der Boden unter dem Fundament zaehlt.
            double xl = f.Start.XMeter + 0.01, xr = f.Ende.XMeter - 0.01;
            ergebnis.Add(Neu(f.Id, f.Start.X, f.Ende.X, f.TiefeMeter, flaeche, lastJeFundament.GetValueOrDefault(f.Id), xl, xr));
        }

        var fuesse = bauteile.Where(b => b.IstSenkrecht && b.Start.Y == 0).ToLookup(b => b.Start.X);
        bool hoch = Hoch(bauteile, regeln);
        foreach (var (x, last) in lastJeFuss)
        {
            double dicke = fuesse[x]
                .Select(b => katalog.Gibt(b.MaterialId) ? katalog[b.MaterialId].QuerschnittFuer(b.Art)?.DickeM ?? 0 : 0)
                .DefaultIfEmpty(0).Max();
            if (dicke <= 0) dicke = 0.2;
            double xm = x / (double)Punkt.ViertelJeMeter;
            if (kellerTiefe?.Invoke(x) is int tiefe)
            {
                // R26-1 (Norman 19.12.2026): Der Kellerraum trägt wie ein Fundament von 1 m Breite; die Tragkraft kommt aus
                // der Schicht unter dem tiefsten Keller (Paket Welt und Untergrund, Teil C).
                ergebnis.Add(Neu(null, x, x, tiefe, Math.Max(dicke, KellerBreite) * Materialkatalog.GebaeudetiefeMeter, last, xm, xm));
                continue;
            }
            var g = Neu(null, x, x, 0, dicke * Materialkatalog.GebaeudetiefeMeter, last, xm, xm);
            // Bauplan 0.8 Teil F (R20-2): hoher Bau oder Moor ohne Fundament sinkt schneller.
            if (hoch || regeln.FundamentBoeden.Contains(g.Boden.Id))
                g = g with { CmJeTagLinks = g.CmJeTagLinks * regeln.OhneFundamentFaktor, CmJeTagRechts = g.CmJeTagRechts * regeln.OhneFundamentFaktor, FehltFundament = true };
            ergebnis.Add(g);
        }
        return ergebnis;

        Gruendung Neu(int? id, int von, int bis, int tiefe, double flaeche, double last, double xl, double xr)
        {
            var links = boden.ArtBei(xl, tiefe, regeln);
            var rechts = boden.ArtBei(xr, tiefe, regeln);
            double druck = flaeche > 0 ? Math.Max(0, last) / flaeche : 0;
            double cmL = regeln.CmJeTag(druck / links.TraegtKNm2) * boden.Streufaktor(xl, links);
            double cmR = regeln.CmJeTag(druck / rechts.TraegtKNm2) * boden.Streufaktor(xr, rechts);
            return new Gruendung(id, von, bis, tiefe, flaeche, last, links, rechts, cmL, cmR);
        }
    }

    /// <summary>Reicht der Bau bis ins Stockwerk, ab dem ein Fundament Pflicht ist (Teil F)?</summary>
    public static bool Hoch(IEnumerable<Bauteil> bauteile, Regelwerk regeln) =>
        bauteile.Select(b => Math.Max(b.Start.Y, b.Ende.Y)).DefaultIfEmpty(0).Max()
        > regeln.FundamentAbStockwerk * Raster.StockwerkMeter * Punkt.ViertelJeMeter;

    /// <summary>Laesst jede Gruendung um ihr Einsinken in dieser Zeit tiefer sinken. Gibt an, ob sich etwas bewegt hat.</summary>
    /// <param name="hoechstensCmJeStunde">Obergrenze je Spielstunde (Norman R23-2); unendlich = ohne Grenze.</param>
    public static bool Einsinken(IReadOnlyList<Gruendung> gruendungen, Setzungen setzungen, double spielstunden,
        double hoechstensCmJeStunde = double.PositiveInfinity)
    {
        bool bewegt = false;
        double tage = spielstunden / 24.0;
        double grenze = hoechstensCmJeStunde / 100 * spielstunden;
        foreach (var g in gruendungen)
        {
            if (g.CmJeTag <= 0) continue;
            double dl = Math.Min(grenze, g.CmJeTagLinks / 100 * tage), dr = Math.Min(grenze, g.CmJeTagRechts / 100 * tage);
            if (g.FundamentId is { } id)
            {
                var (l, r) = setzungen.Fundament(id);
                setzungen.SetzeFundament(id, l + dl, r + dr);
            }
            else
            {
                setzungen.SetzeFuss(g.XVon, setzungen.Fuss(g.XVon) + dl);
            }
            bewegt = true;
        }
        return bewegt;
    }
}
