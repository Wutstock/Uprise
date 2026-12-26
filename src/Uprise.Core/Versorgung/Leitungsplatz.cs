using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>Worin eine Leitung liegt (Bauplan 0.5, Abschnitt 4.2).</summary>
public enum Leitungstraeger
{
    Keiner,
    Decke,
    Wand,
    Installationswand,
    Zwischendecke,
}

/// <summary>
/// Platzpruefung (Bauplan 0.5, 4.2; PruefFall 47): Leitungen liegen immer in einem Bauteil, nie frei in der Luft.
/// Decke 4 Leitungen, normale Wand 1 duenne, Installationswand 6, Zwischendecke 6 (Werte aus <c>leitungen.json</c>).
/// Gerechnet wird je Viertelmeter: An jeder Stelle der neuen Leitung muss ein Traeger liegen, der noch Platz hat.
/// </summary>
public sealed class Leitungsplatz
{
    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;
    private readonly Leitungsregeln _regeln;

    public Leitungsplatz(Bauwerk bauwerk, Raumplan plan, Leitungsregeln regeln)
    {
        _bw = bauwerk;
        _plan = plan;
        _regeln = regeln;
    }

    /// <summary>Hoehe einer Leitung in der Zwischendecke: 0,25 m unter der Decke des Raums.</summary>
    public int ZwischendeckeY(Raum r) => r.DeckeM(_plan.Katalog.RaumhoeheM) * Punkt.ViertelJeMeter - 1;

    /// <summary>
    /// Einrasten (A1): X auf den vollen Meter, Y auf den vollen Meter oder auf die Hoehe einer Zwischendecke an dieser Stelle.
    /// </summary>
    /// <summary>
    /// Teile, die die Baufirma noch baut (Normans Test 0.8, T-162): Leitungen dürfen schon hineingeplant werden, damit man sie
    /// nicht vergisst. Setzt die Spielwelt.
    /// </summary>
    public Func<IEnumerable<Bauteil>> Geplant { get; set; } = () => Array.Empty<Bauteil>();

    /// <summary>Fertige und geplante Bauteile zusammen.</summary>
    private IEnumerable<Bauteil> Teile => _bw.Bauteile.Concat(Geplant());

    public Punkt Fange(double xM, double yM)
    {
        int vier = Punkt.ViertelJeMeter;
        int x = (int)Math.Round(xM) * vier;
        // T-156: Eine Installationswand steht auf 0,5 m; senkrechte Leitungen sollen in ihr liegen, nicht daneben.
        foreach (var iw in Teile.Where(b => b.Art == BauteilArt.Installationswand))
            if (Math.Abs(xM * vier - iw.Start.X) < Math.Abs(xM * vier - x)) x = iw.Start.X;
        int y = (int)Math.Round(yM) * vier;
        double best = Math.Abs(yM * vier - y);
        foreach (var r in _plan.Raeume.Where(r => r.Zwischendecke && r.VonM * vier <= x && r.BisM * vier >= x))
        {
            int zy = ZwischendeckeY(r);
            if (Math.Abs(yM * vier - zy) < best)
            {
                best = Math.Abs(yM * vier - zy);
                y = zy;
            }
        }
        return new Punkt(x, y);
    }

    /// <summary>Endpunkt beim Ziehen: gerade weiter vom Start aus, waagrecht oder senkrecht (je nachdem, wohin mehr gezogen wird).</summary>
    public Punkt FangeEnde(Punkt start, double xM, double yM)
    {
        bool waagrecht = Math.Abs(xM - start.XMeter) >= Math.Abs(yM - start.YMeter);
        var p = Fange(waagrecht ? xM : start.XMeter, waagrecht ? start.YMeter : yM);
        return waagrecht ? p with { Y = start.Y } : p with { X = start.X };
    }

    /// <summary>Wie viele Leitungen der Traeger fasst.</summary>
    public int Platz(Leitungstraeger t) => t switch
    {
        Leitungstraeger.Decke => _regeln.PlatzDecke,
        Leitungstraeger.Wand => _regeln.PlatzWand,
        Leitungstraeger.Installationswand => _regeln.PlatzInstallationswand,
        Leitungstraeger.Zwischendecke => _regeln.PlatzZwischendecke,
        _ => 0,
    };

    /// <summary>Alle Traeger einmal einsammeln (je Linie die Abschnitte), damit viele Pruefungen schnell gehen.</summary>
    public Traegerkarte Karte()
    {
        var karte = new Traegerkarte();
        foreach (var b in Teile)
        {
            if (b.Art == BauteilArt.Decke) karte.Waagrecht(b.Start.Y, b.Start.X, b.Ende.X, Leitungstraeger.Decke, b.Id);
            else if (b.Art == BauteilArt.Wand) karte.Senkrecht(b.Start.X, b.Start.Y, b.Ende.Y, Leitungstraeger.Wand, b.Id);
            else if (b.Art == BauteilArt.Installationswand) karte.Senkrecht(b.Start.X, b.Start.Y, b.Ende.Y, Leitungstraeger.Installationswand, b.Id);
        }
        int vier = Punkt.ViertelJeMeter;
        foreach (var r in _plan.Raeume.Where(r => r.Zwischendecke))
            karte.Waagrecht(ZwischendeckeY(r), r.VonM * vier, r.BisM * vier, Leitungstraeger.Zwischendecke, -r.Id);
        Kellertraeger(karte);
        Durchbrueche(karte);
        return karte;
    }

    /// <summary>
    /// Keller (Normans Test 0.7b, T-157): Kellerdecke und Kellerboden tragen Leitungen wie eine Decke, die Kellerwände
    /// links und rechts wie eine Wand. Sonst käme keine Leitung zu einem Technikraum unter der Erde.
    /// </summary>
    private void Kellertraeger(Traegerkarte karte)
    {
        int vier = Punkt.ViertelJeMeter, h = _plan.Katalog.RaumhoeheM;
        foreach (var r in _plan.Raeume.Where(r => r.Stockwerk < 0))
        {
            int boden = r.BodenM(h) * vier, decke = r.DeckeM(h) * vier;
            karte.Waagrecht(decke, r.VonM * vier, r.BisM * vier, Leitungstraeger.Decke, -(100000 + r.Id * 4));
            karte.Waagrecht(boden, r.VonM * vier, r.BisM * vier, Leitungstraeger.Decke, -(100000 + r.Id * 4 + 1));
            if (r.ArtId == Welt.Einbauplan.Technikraum) continue; // Wände: siehe unten
            karte.Senkrecht(r.VonM * vier, boden, decke, Leitungstraeger.Wand, -(100000 + r.Id * 4 + 2));
            karte.Senkrecht(r.BisM * vier, boden, decke, Leitungstraeger.Wand, -(100000 + r.Id * 4 + 3));
        }
        // T-190 (Normans Test 0.8): Die Wände eines Technikraums sind Versorgungswände wie eine Installationswand, damit Strom
        // und Wasser rundherum laufen können (eine normale Wand hätte nur Platz für eine Leitung).
        foreach (var r in _plan.Raeume.Where(r => r.ArtId == Welt.Einbauplan.Technikraum))
        {
            int boden = r.BodenM(h) * vier, decke = r.DeckeM(h) * vier;
            karte.Senkrecht(r.VonM * vier, boden, decke, Leitungstraeger.Installationswand, -(100000 + r.Id * 4 + 2));
            karte.Senkrecht(r.BisM * vier, boden, decke, Leitungstraeger.Installationswand, -(100000 + r.Id * 4 + 3));
        }
    }

    /// <summary>
    /// Durchbruch (T-156): Steht eine Installationswand bis 0,5 m neben dem Ende einer Decke (z. B. direkt an der Turmwand),
    /// darf eine waagrechte Leitung das kurze Stück von der Wand bis in die Decke laufen.
    /// </summary>
    private void Durchbrueche(Traegerkarte karte)
    {
        int vier = Punkt.ViertelJeMeter, luecke = vier / 2, h = _plan.Katalog.RaumhoeheM;
        var decken = Teile.Where(b => b.Art == BauteilArt.Decke)
            .Select(b => (Y: b.Start.Y, Von: Math.Min(b.Start.X, b.Ende.X), Bis: Math.Max(b.Start.X, b.Ende.X)))
            .Concat(_plan.Raeume.Where(r => r.Stockwerk < 0).Select(r => (Y: r.DeckeM(h) * vier, Von: r.VonM * vier, Bis: r.BisM * vier)))
            .ToList();
        foreach (var iw in Teile.Where(b => b.Art == BauteilArt.Installationswand))
        {
            int x = iw.Start.X, unten = Math.Min(iw.Start.Y, iw.Ende.Y), oben = Math.Max(iw.Start.Y, iw.Ende.Y);
            foreach (var d in decken.Where(d => d.Y >= unten && d.Y <= oben))
            {
                if (d.Von > x && d.Von - x <= luecke) karte.Waagrecht(d.Y, x, d.Von, Leitungstraeger.Installationswand, -(200000 + iw.Id));
                if (d.Bis < x && x - d.Bis <= luecke) karte.Waagrecht(d.Y, d.Bis, x, Leitungstraeger.Installationswand, -(200000 + iw.Id));
            }
        }
    }

    /// <summary>
    /// Schnelle Pruefung je Viertelmeter fuer die Wegsuche (T-177): dieselben Regeln wie <see cref="Grund"/> (Traeger da,
    /// dicke Leitung nicht in normaler Wand, je Traeger nur eine Leitung je Art, Platz), aber mit vorab sortierten Leitungen.
    /// </summary>
    public Func<bool, int, int, bool> Pruefer(Medium medium, string materialId, IEnumerable<Leitung> vorhandene, Traegerkarte karte)
    {
        bool dick = _regeln[materialId].Dick;
        var jeLinie = vorhandene.GroupBy(l => (l.IstSenkrecht, l.IstSenkrecht ? l.Start.X : l.Start.Y))
            .ToDictionary(g => g.Key, g => g.ToList());
        return (senkrecht, linie, von) =>
        {
            var (art, _) = karte.An(senkrecht, linie, von);
            if (art == Leitungstraeger.Keiner || (art == Leitungstraeger.Wand && dick)) return false;
            if (!jeLinie.TryGetValue((senkrecht, linie), out var liste)) return true;
            int belegt = 0;
            foreach (var l in liste)
            {
                if (!Ueberdeckt(l, von)) continue;
                if (l.Medium == medium) return false;
                belegt++;
            }
            return belegt < Platz(art);
        };
    }

    /// <summary>Liegt die Leitung ganz in Traegern? Sonst der Grund (ohne Platzfrage).</summary>
    public bool Liegt(Leitung l, Traegerkarte karte) => Abschnitte(l).All(s => karte.An(l.IstSenkrecht, s.Linie, s.Von).Art != Leitungstraeger.Keiner);

    /// <summary>Darf die neue Leitung hier liegen? null = ja, sonst der Grund fuer die Vorschau.</summary>
    public string? Grund(Leitung neu, IEnumerable<Leitung> vorhandene, Traegerkarte? karte = null)
    {
        karte ??= Karte();
        var material = _regeln[neu.MaterialId];
        var aufLinie = vorhandene.Where(l => l.Id != neu.Id && l.IstSenkrecht == neu.IstSenkrecht
            && (neu.IstSenkrecht ? l.Start.X == neu.Start.X : l.Start.Y == neu.Start.Y)).ToList();
        foreach (var s in Abschnitte(neu))
        {
            var (art, _) = karte.An(neu.IstSenkrecht, s.Linie, s.Von);
            if (art == Leitungstraeger.Keiner)
                return neu.IstSenkrecht
                    ? T("Senkrechte Leitungen liegen in einer Wand oder Installationswand, nicht frei in der Luft.")
                    : T("Waagrechte Leitungen liegen in einer Decke oder Zwischendecke, nicht frei in der Luft.");
            if (art == Leitungstraeger.Wand && material.Dick)
                return T("{0} passt nicht in eine normale Wand – Installationswand bauen.", material.Name);
            // Je Decke oder Wand nur eine Leitung je Art (Norman 10.12.2026, T-97): mehr Leistung = dickere Leitung
            // oder ein zweiter Träger (Installationswand, Zwischendecke).
            if (aufLinie.Any(l => l.Medium == neu.Medium && Ueberdeckt(l, s.Von)))
                return neu.Medium == Medium.Strom
                    ? T("Hier liegt schon ein Stromkabel. Je Decke oder Wand nur eins: dickeres Kabel nehmen oder einen zweiten Weg bauen.")
                    : neu.Medium == Medium.Waerme
                    ? T("Hier liegt schon ein Heizungsrohr. Je Decke oder Wand nur eins: dickeres Rohr nehmen oder einen zweiten Weg bauen.")
                    : T("Hier liegt schon ein Wasserrohr. Je Decke oder Wand nur eins: dickeres Rohr nehmen oder einen zweiten Weg bauen.");
            int belegt = aufLinie.Count(l => Ueberdeckt(l, s.Von));
            if (belegt >= Platz(art))
                return T("Kein Platz mehr – Installationswand oder Zwischendecke bauen.");
        }
        return null;
    }

    /// <summary>
    /// Die Stuecke der Leitung, die noch in Traegern liegen, als (Von, Bis) in Viertelmetern entlang der Leitung
    /// (Normans Test 0.8, T-176: nach einem Einsturz bleibt alles ausser dem Stueck im eingestuerzten Teil).
    /// </summary>
    public IReadOnlyList<(int Von, int Bis)> LiegendeStuecke(Leitung l, Traegerkarte karte)
    {
        var stuecke = new List<(int Von, int Bis)>();
        int? anfang = null, ende = 0;
        foreach (var s in Abschnitte(l))
        {
            bool liegt = karte.An(l.IstSenkrecht, s.Linie, s.Von).Art != Leitungstraeger.Keiner;
            if (liegt) { anfang ??= s.Von; ende = s.Von + 1; }
            else if (anfang is int a) { stuecke.Add((a, ende!.Value)); anfang = null; }
        }
        if (anfang is int rest) stuecke.Add((rest, ende!.Value));
        return stuecke;
    }

    /// <summary>Die Bauteile (positive IDs) bzw. Zwischendecken (negative Raum-IDs), durch die eine Leitung laeuft.</summary>
    public IReadOnlySet<int> TraegerVon(Leitung l, Traegerkarte karte) =>
        Abschnitte(l).Select(s => karte.An(l.IstSenkrecht, s.Linie, s.Von).Id).Where(id => id != 0).ToHashSet();

    /// <summary>Liegt die Leitung ueber dem Viertelmeter-Abschnitt, der bei <paramref name="von"/> beginnt?</summary>
    private static bool Ueberdeckt(Leitung l, int von) => l.IstSenkrecht
        ? l.Start.Y <= von && l.Ende.Y >= von + 1
        : l.Start.X <= von && l.Ende.X >= von + 1;

    private static IEnumerable<(int Linie, int Von)> Abschnitte(Leitung l)
    {
        int linie = l.IstSenkrecht ? l.Start.X : l.Start.Y;
        int a = l.IstSenkrecht ? l.Start.Y : l.Start.X, b = l.IstSenkrecht ? l.Ende.Y : l.Ende.X;
        for (int v = a; v < b; v++) yield return (linie, v);
    }
}

/// <summary>Die Traeger je Linie (waagrecht: je Hoehe, senkrecht: je X), in Viertelmetern.</summary>
public sealed class Traegerkarte
{
    private readonly Dictionary<int, List<(int Von, int Bis, Leitungstraeger Art, int Id)>> _waagrecht = new();
    private readonly Dictionary<int, List<(int Von, int Bis, Leitungstraeger Art, int Id)>> _senkrecht = new();

    internal void Waagrecht(int y, int von, int bis, Leitungstraeger art, int id) => Hinzu(_waagrecht, y, von, bis, art, id);

    internal void Senkrecht(int x, int von, int bis, Leitungstraeger art, int id) => Hinzu(_senkrecht, x, von, bis, art, id);

    /// <summary>Traeger des Viertelmeters ab <paramref name="von"/> auf der Linie (der mit dem meisten Platz zuerst).</summary>
    public (Leitungstraeger Art, int Id) An(bool senkrecht, int linie, int von)
    {
        if (!(senkrecht ? _senkrecht : _waagrecht).TryGetValue(linie, out var liste)) return (Leitungstraeger.Keiner, 0);
        (Leitungstraeger Art, int Id) best = (Leitungstraeger.Keiner, 0);
        foreach (var t in liste)
            if (t.Von <= von && t.Bis >= von + 1 && t.Art > best.Art) best = (t.Art, t.Id);
        return best;
    }

    private static void Hinzu(Dictionary<int, List<(int, int, Leitungstraeger, int)>> karte, int linie, int von, int bis, Leitungstraeger art, int id)
    {
        if (!karte.TryGetValue(linie, out var liste)) karte[linie] = liste = new();
        liste.Add((von, bis, art, id));
    }
}
