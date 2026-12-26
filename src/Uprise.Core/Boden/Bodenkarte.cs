using static Uprise.Core.Texte.Sprache;
namespace Uprise.Core.Boden;

/// <summary>Eine Bodenschicht bis zu dieser Tiefe (in Metern unter der Bodenlinie). Die letzte Schicht reicht beliebig tief.</summary>
public sealed record Schicht(string ArtId, double BisTiefeM)
{
    public const double Endlos = 1000;
}

/// <summary>Ein Abschnitt des Baugelaendes von <see cref="VonMeter"/> bis <see cref="BisMeter"/> mit gleichen Schichten.</summary>
public sealed record Bodenabschnitt(int VonMeter, int BisMeter, IReadOnlyList<Schicht> Schichten);

/// <summary>
/// Was unter dem Baugelaende liegt (Designreferenz 6.1, Bauplan 0.3 Abschnitt 4.1): Abschnitte von 6 bis 14 m mit
/// Schichten. Verdeckt in Feldern von 1 m × 1 m, bis Bohrung, Graben oder Gutachten sie aufdecken
/// (Paket Welt und Untergrund, Teil B).
/// </summary>
public sealed class Bodenkarte
{
    /// <summary>Tiefste Zeile, die als aufgedeckt gemerkt wird (ein Bit je Meter Tiefe).</summary>
    public const int TiefeMaxM = 63;

    private readonly List<Bodenabschnitt> _abschnitte;
    private readonly SortedSet<int> _gebohrt = new();
    private readonly SortedDictionary<int, ulong> _aufgedeckt = new();

    /// <param name="aufgedeckt">Je Meter (Spalte) ein Bitfeld der aufgedeckten Tiefen-Meter.</param>
    /// <param name="allesAufgedeckt">Alte Spielstaende (Annahme W3): der ganze Boden gilt als bekannt.</param>
    public Bodenkarte(IEnumerable<Bodenabschnitt> abschnitte, int startzahl, IEnumerable<int>? gebohrt = null,
        IReadOnlyDictionary<int, ulong>? aufgedeckt = null, bool allesAufgedeckt = false, double? grundwasserTiefeM = null)
    {
        GrundwasserTiefeM = grundwasserTiefeM;
        _abschnitte = abschnitte.OrderBy(a => a.VonMeter).ToList();
        if (_abschnitte.Count == 0) throw new ArgumentException(T("Die Bodenkarte braucht mindestens einen Abschnitt."));
        foreach (var a in _abschnitte)
            if (a.BisMeter <= a.VonMeter || a.Schichten.Count == 0)
                throw new ArgumentException(T("Bodenabschnitt {0}–{1} m ist leer.", a.VonMeter, a.BisMeter));
        Startzahl = startzahl;
        if (gebohrt is not null) _gebohrt.UnionWith(gebohrt);
        if (aufgedeckt is not null)
            foreach (var (meter, bits) in aufgedeckt) if (bits != 0) _aufgedeckt[meter] = bits;
        AllesAufgedeckt = allesAufgedeckt;
    }

    /// <summary>Grundwasserspiegel in Metern unter der Bodenlinie (Teil G, R30 „je Karte verschieden“); null = keins.</summary>
    public double? GrundwasserTiefeM { get; }

    /// <summary>Reicht ein Raum mit diesem Boden (Meter unter der Bodenlinie) ins Grundwasser?</summary>
    public bool ImGrundwasser(double bodenTiefeM) => GrundwasserTiefeM is { } g && bodenTiefeM > g + 1e-9;

    /// <summary>Der ganze Boden ist bekannt (alte Spielstaende, W3).</summary>
    public bool AllesAufgedeckt { get; }

    /// <summary>Aufgedeckte Felder je Meter als Bitfeld (Bit n = Tiefe n bis n+1 m); fuer den Spielstand.</summary>
    public IReadOnlyDictionary<int, ulong> Aufgedeckt => _aufgedeckt;

    /// <summary>Ist das Feld an diesem Meter in dieser Tiefe (ganze Meter unter der Bodenlinie) bekannt?</summary>
    public bool IstAufgedeckt(int meter, int tiefeM)
    {
        if (AllesAufgedeckt) return true;
        if (tiefeM < 0 || tiefeM > TiefeMaxM) return false;
        return _aufgedeckt.TryGetValue(meter, out ulong bits) && (bits & (1UL << tiefeM)) != 0;
    }

    /// <summary>
    /// Deckt die Felder von <paramref name="vonM"/> bis <paramref name="bisM"/> (rechts ausschliesslich) in den Tiefen
    /// <paramref name="tiefeVonM"/> bis <paramref name="tiefeBisM"/> (ausschliesslich) auf. Gibt die Zahl neuer Felder zurueck.
    /// </summary>
    public int Aufdecken(int vonM, int bisM, int tiefeVonM, int tiefeBisM)
    {
        int neu = 0;
        int t0 = Math.Max(0, tiefeVonM), t1 = Math.Min(TiefeMaxM + 1, tiefeBisM);
        for (int m = Math.Max(0, vonM); m < Math.Min(BreiteMeter, bisM); m++)
        {
            ulong alt = _aufgedeckt.GetValueOrDefault(m), bits = alt;
            for (int t = t0; t < t1; t++) bits |= 1UL << t;
            if (bits == alt) continue;
            neu += System.Numerics.BitOperations.PopCount(bits & ~alt);
            _aufgedeckt[m] = bits;
        }
        return neu;
    }

    /// <summary>Startzahl des Zufalls; bestimmt auch die Streuung auf Moor.</summary>
    public int Startzahl { get; }

    public IReadOnlyList<Bodenabschnitt> Abschnitte => _abschnitte;

    /// <summary>Breite des Grundstuecks in Metern (rechte Kante des letzten Abschnitts): 64 m im Sandkasten, 30 m im Motel.</summary>
    public int BreiteMeter => _abschnitte[^1].BisMeter;

    /// <summary>Meter (linke Kante), an denen schon gebohrt wurde.</summary>
    public IReadOnlyCollection<int> Gebohrt => _gebohrt;

    public bool IstGebohrt(int meter) => _gebohrt.Contains(meter);

    /// <summary>Probebohrung an diesem Meter: deckt die Saeule bis <paramref name="tiefeM"/> auf. Gibt false zurueck, wenn
    /// dort schon gebohrt wurde oder es ausserhalb liegt.</summary>
    public bool Bohren(int meter, int tiefeM = 10)
    {
        if (meter < 0 || meter >= BreiteMeter) return false;
        if (!_gebohrt.Add(meter)) return false;
        Aufdecken(meter, meter + 1, 0, tiefeM);
        return true;
    }

    /// <summary>Der Abschnitt an dieser Stelle (Meter); ausserhalb gilt der naechste Rand.</summary>
    public Bodenabschnitt AbschnittBei(double xMeter)
    {
        foreach (var a in _abschnitte)
            if (xMeter < a.BisMeter) return a;
        return _abschnitte[^1];
    }

    public IReadOnlyList<Schicht> SchichtenBei(double xMeter) => AbschnittBei(xMeter).Schichten;

    /// <summary>Bodenart in dieser Tiefe. Genau auf einer Schichtgrenze gilt die untere Schicht (das Fundament steht darauf).</summary>
    public Bodenart ArtBei(double xMeter, double tiefeM, Regelwerk regeln)
    {
        var schichten = SchichtenBei(xMeter);
        foreach (var s in schichten)
            if (tiefeM < s.BisTiefeM - 1e-9) return regeln.Bodenart(s.ArtId);
        return regeln.Bodenart(schichten[^1].ArtId);
    }

    /// <summary>
    /// Wie schnell diese Stelle im Verhaeltnis zur Tabelle einsinkt: 1 ± Streuung der Bodenart, fest je Meter
    /// (Moor sinkt ungleich ein, Bauplan 0.3 Abschnitt 4.3).
    /// </summary>
    public double Streufaktor(double xMeter, Bodenart art)
    {
        if (art.Streuung <= 0) return 1;
        int meter = (int)Math.Floor(xMeter);
        unchecked
        {
            uint h = (uint)(Startzahl * 73856093) ^ (uint)(meter * 19349663) ^ 0x9E3779B9u;
            h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
            double zufall = h / (double)uint.MaxValue; // 0..1
            return 1 + art.Streuung * (2 * zufall - 1);
        }
    }

    /// <summary>Dieselbe Karte mit weiteren Abschnitten am rechten Rand (Nachbargrundstück).</summary>
    public Bodenkarte Erweitert(IEnumerable<Bodenabschnitt> neue) =>
        new(_abschnitte.Concat(neue), Startzahl, _gebohrt, _aufgedeckt, AllesAufgedeckt, GrundwasserTiefeM);

    /// <summary>Der ganze Boden aus einer Bodenart (fuer Beispielbauten und Tests).</summary>
    public static Bodenkarte Einheitlich(string artId, int breiteMeter = Raster.BaugelaendeBreiteMeter) =>
        new(new[] { new Bodenabschnitt(0, breiteMeter, new[] { new Schicht(artId, Schicht.Endlos) }) }, 0);

    /// <summary>Links von <paramref name="grenzeMeter"/> die eine, rechts die andere Schichtfolge.</summary>
    public static Bodenkarte Geteilt(int grenzeMeter, IReadOnlyList<Schicht> links, IReadOnlyList<Schicht> rechts, int startzahl = 0) =>
        new(new[]
        {
            new Bodenabschnitt(0, grenzeMeter, links),
            new Bodenabschnitt(grenzeMeter, Raster.BaugelaendeBreiteMeter, rechts),
        }, startzahl);

    /// <summary>
    /// Zufaelliger Boden (Bauplan 0.3, 4.1): Abschnitte von 6 bis 14 m; oben Fels, Lehm oder Moor; darunter die
    /// naechstbessere Art. In der Mitte des Gelaendes liegt nie Moor oben (Zahlenpaket 5: unter dem Motel kein Moor).
    /// </summary>
    public static Bodenkarte Zufall(int startzahl, Regelwerk regeln)
    {
        var zufall = new Random(startzahl);
        var abschnitte = new List<Bodenabschnitt>();
        int mitte = Raster.BaugelaendeBreiteMeter / 2;
        int x = 0;
        while (x < Raster.BaugelaendeBreiteMeter)
        {
            int breite = zufall.Next(6, 15);
            int bis = Math.Min(Raster.BaugelaendeBreiteMeter, x + breite);
            if (Raster.BaugelaendeBreiteMeter - bis < 6) bis = Raster.BaugelaendeBreiteMeter; // kein Rest unter 6 m
            double wurf = zufall.NextDouble();
            string oben = wurf < 0.30 ? "fels" : wurf < 0.75 ? "lehm" : "moor";
            if (oben == "moor" && x <= mitte && mitte < bis) oben = "lehm";
            if (!regeln.GibtBodenart(oben)) oben = regeln.Bodenarten[^1].Id;
            abschnitte.Add(new Bodenabschnitt(x, bis, Schichtfolge(regeln.Bodenart(oben), regeln, zufall)));
            x = bis;
        }
        return new Bodenkarte(abschnitte, startzahl);
    }

    private static List<Schicht> Schichtfolge(Bodenart oben, Regelwerk regeln, Random zufall)
    {
        var schichten = new List<Schicht>();
        var art = oben;
        double tiefe = 0;
        while (true)
        {
            var besser = regeln.Besser(art);
            if (besser.Id == art.Id)
            {
                schichten.Add(new Schicht(art.Id, Schicht.Endlos));
                return schichten;
            }
            // Moor 2 bis 4 m, Lehm 2 bis 5 m dick (ganze Meter, damit Fundamenttiefen klar wirken).
            int dicke = art.Id == "moor" ? zufall.Next(2, 5) : zufall.Next(2, 6);
            tiefe += dicke;
            schichten.Add(new Schicht(art.Id, tiefe));
            art = besser;
        }
    }

    /// <summary>Kurztext der Schichten an einer Stelle, z. B. „0–2 m Moor · 2–5 m Lehm · ab 5 m Fels“.</summary>
    public string Beschreibung(double xMeter, Regelwerk regeln)
    {
        var teile = new List<string>();
        double von = 0;
        foreach (var s in SchichtenBei(xMeter))
        {
            string name = regeln.Bodenart(s.ArtId).Name;
            teile.Add(s.BisTiefeM >= Schicht.Endlos ? T("ab {0:0.#} m {1}", von, name) : T("{0:0.#}–{1:0.#} m {2}", von, s.BisTiefeM, name));
            von = s.BisTiefeM;
        }
        return string.Join(" · ", teile);
    }
}
