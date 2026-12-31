namespace Uprise.Core.Statik;

/// <summary>
/// Rechenmodell aus den Bauteilen (Bauplan 0.2, Schritte 1 und 2): Jedes stehende Bauteil wird an Endpunkten,
/// Kreuzungen und Testlasten in Staebe zerlegt; gleiche Punkte werden zu einem Knoten.
/// </summary>
internal sealed class Stabwerk
{
    /// <summary>Bauteile, die mitrechnen (stehen, nicht auf oder im Boden).</summary>
    public List<Bauteil> Aktiv { get; } = new();

    /// <summary>Ergebnisse, die ohne Rechnung feststehen (auf dem Boden liegend, Fundamente).</summary>
    public Dictionary<int, TeilErgebnis> Feststehend { get; } = new();

    public List<Stab> Staebe { get; } = new();
    public Dictionary<int, List<Stab>> StaebeJeTeil { get; } = new();
    public List<Punkt> KnotenOrt { get; } = new();
    public Dictionary<Punkt, int> Knoten { get; } = new();

    /// <summary>Punktlasten der Testlasten (kN nach unten).</summary>
    public List<(Punkt Ort, double KN)> Lastpunkte { get; } = new();

    /// <summary>Windkräfte (kN nach rechts) an den Deckenkanten.</summary>
    public List<(Punkt Ort, double KN)> Windpunkte { get; } = new();

    /// <summary>Knoten auf dem Boden sind eingespannt.</summary>
    public bool[] Fest { get; private set; } = Array.Empty<bool>();

    /// <summary>Alle 0,5 m eine Verschraubung.</summary>
    private const int KontaktabstandViertel = 2;

    /// <summary>Biegesteifigkeit der Verschraubung: deutlich steifer als jeder Träger, damit nichts gegeneinander rutscht.</summary>
    private const double KontaktTraegheitM4 = 0.01;

    public int AnzahlKnoten => KnotenOrt.Count;

    private readonly Dictionary<int, List<Bauteil>> _waagerecht = new(); // je Hoehe, sortiert nach X
    private readonly Dictionary<int, List<Bauteil>> _senkrecht = new(); // je X, sortiert nach Y
    private readonly List<Bauteil> _windverbaende = new();
    private readonly Dictionary<int, List<Punkt>> _punkte = new();
    private readonly List<(Bauteil Traeger, Punkt Unten, Punkt Oben)> _kontakte = new();

    private Stabwerk() { }

    /// <summary>Baut das Modell. Wirft, wenn ein Material keine Statikwerte hat (wird in <see cref="Statikrechnung"/> abgefangen).</summary>
    public static Stabwerk Aufbauen(IReadOnlyList<Bauteil> bauteile, IReadOnlyList<Testlast> testlasten, Materialkatalog katalog,
        bool pauschaleNutzlast = true, Windlast? wind = null)
    {
        var w = new Stabwerk();
        w.Aussortieren(bauteile);
        if (w.Aktiv.Count == 0) return w;
        w.LinienBilden();
        w.PunkteVerteilen(testlasten);
        w.WindverbaendeAnschliessen();
        if (wind is { } b) w.WindAnsetzen(b);
        w.KontakteFinden();
        w.StaebeBilden(katalog, pauschaleNutzlast);
        w.StrebenBilden(katalog);
        w.KontakteVerbinden(katalog);
        w.Fest = w.KnotenOrt.Select(p => p.Y == 0).ToArray();
        return w;
    }

    private void Aussortieren(IReadOnlyList<Bauteil> bauteile)
    {
        var stehend = Tragpruefung.StehendeBauteile(bauteile);
        foreach (var b in bauteile)
        {
            if (!stehend.Contains(b.Id)) continue;
            if (b.IstFundament || (b.IstWaagerecht && b.Start.Y == 0))
            {
                Feststehend[b.Id] = new TeilErgebnis(b.Id, 0, 0, 0, 0, false, true);
                continue;
            }
            Aktiv.Add(b);
            if (b.IstWindverband) _windverbaende.Add(b);
        }
    }

    /// <summary>Alle Teile außer den Windverbänden: die liegen auf keiner Linie, sondern schräg zwischen zwei Stützen.</summary>
    private IEnumerable<Bauteil> AufLinien => Aktiv.Where(b => !b.IstWindverband);

    /// <summary>Die vier Ecken jedes Windverbands werden Punkte der Stützen (und der Decken, die dort liegen).</summary>
    private void WindverbaendeAnschliessen()
    {
        foreach (var v in _windverbaende)
            foreach (var ecke in Ecken(v))
                Verteile(ecke);
    }

    private static Punkt[] Ecken(Bauteil v) =>
        new[] { v.Start, new Punkt(v.Ende.X, v.Start.Y), new Punkt(v.Start.X, v.Ende.Y), v.Ende };

    /// <summary>
    /// Wind von links (Paket Hochbau, R45-1): drückt auf jede Deckenkante, die höher als <see cref="Windlast.AbHoeheM"/>
    /// liegt. Jede Decke bekommt die Wandfläche bis zur nächsttieferen Decke ab. Teile weiter rechts stehen im Windschatten.
    /// </summary>
    private void WindAnsetzen(Windlast wind)
    {
        double unten = wind.AbHoeheM;
        foreach (int y in _waagerecht.Keys.OrderBy(y => y))
        {
            double hoehe = y / (double)Punkt.ViertelJeMeter;
            if (hoehe <= unten) continue;
            Windpunkte.Add((_waagerecht[y][0].Start, wind.KNjeM2 * Materialkatalog.GebaeudetiefeMeter * (hoehe - unten)));
            unten = hoehe;
        }
    }

    /// <summary>Je Windverband zwei Streben über Kreuz, an ihren Enden fest mit den Stützen verbunden.</summary>
    private void StrebenBilden(Materialkatalog katalog)
    {
        foreach (var v in _windverbaende)
        {
            var material = katalog[v.MaterialId];
            var q = material.QuerschnittFuer(v.Art)
                ?? throw new InvalidOperationException($"keine Statikwerte für {Bauteil.ArtName(v.Art)} aus {material.Name}");
            double last = Statikrechnung.LastJeMeterKN(v, katalog);
            var e = Ecken(v);
            StaebeJeTeil[v.Id] = new List<Stab> { Strebe(e[0], e[3]), Strebe(e[2], e[1]) };
            Staebe.AddRange(StaebeJeTeil[v.Id]);

            Stab Strebe(Punkt a, Punkt b)
            {
                double dx = b.XMeter - a.XMeter, dy = b.YMeter - a.YMeter, l = v.StrebeMeter;
                return new Stab
                {
                    Teil = v, Q = q, K1 = KnotenVon(a), K2 = KnotenVon(b), X1 = a.XMeter, Y1 = a.YMeter,
                    C = dx / l, S = dy / l, L = l, E = material.EModulGPa * 1e6, Q_kN = last,
                };
            }
        }
    }

    private void LinienBilden()
    {
        foreach (var b in AufLinien)
        {
            var tabelle = b.IstSenkrecht ? _senkrecht : _waagerecht;
            int schluessel = b.IstSenkrecht ? b.Start.X : b.Start.Y;
            if (!tabelle.TryGetValue(schluessel, out var liste)) tabelle[schluessel] = liste = new List<Bauteil>();
            liste.Add(b);
            _punkte[b.Id] = new List<Punkt>();
        }
        foreach (var l in _waagerecht.Values) l.Sort((a, b) => a.Start.X.CompareTo(b.Start.X));
        foreach (var l in _senkrecht.Values) l.Sort((a, b) => a.Start.Y.CompareTo(b.Start.Y));
    }

    /// <summary>Endpunkte, Kreuzungen senkrechter Teile mit waagerechten Linien und Testlasten an die Bauteile haengen.</summary>
    private void PunkteVerteilen(IReadOnlyList<Testlast> testlasten)
    {
        foreach (var b in AufLinien)
        {
            Verteile(b.Start);
            Verteile(b.Ende);
        }
        var hoehen = _waagerecht.Keys.OrderBy(y => y).ToArray();
        foreach (var v in Aktiv.Where(b => b.IstSenkrecht))
        {
            int von = Array.BinarySearch(hoehen, v.Start.Y + 1);
            if (von < 0) von = ~von;
            for (int k = von; k < hoehen.Length && hoehen[k] < v.Ende.Y; k++)
            {
                var p = new Punkt(v.Start.X, hoehen[k]);
                if (Anhaengen(_waagerecht[hoehen[k]], v.Start.X, false, p)) _punkte[v.Id].Add(p);
            }
        }
        foreach (var t in testlasten)
        {
            if (t.Ort.Y == 0) continue; // steht auf dem Boden
            if (Verteile(t.Ort))
                Lastpunkte.Add((t.Ort, t.Tonnen * Statikrechnung.Erdbeschleunigung));
        }
    }

    /// <summary>
    /// Ein Träger an der sichtbaren Unterkante einer Decke (höchstens 0,5 m unter ihrer Linie) ist mit ihr verschraubt und trägt
    /// mit (Norman 30.12.2026: „der Träger alleine sollte schon die Stabilität geben“). Verschraubt wird alle
    /// <see cref="KontaktabstandViertel"/>; wo schon eine Stütze durchläuft, ist keine Verschraubung nötig.
    /// </summary>
    private void KontakteFinden()
    {
        foreach (var t in Aktiv.Where(b => b.Art == BauteilArt.Traeger))
            for (int y = t.Start.Y + 1; y <= t.Start.Y + Deckenanschluss.DickeViertel; y++)
            {
                if (!_waagerecht.TryGetValue(y, out var linie)) continue;
                foreach (var d in linie.Where(b => b.Art == BauteilArt.Decke))
                    for (int x = Math.Max(t.Start.X, d.Start.X); x <= Math.Min(t.Ende.X, d.Ende.X); x++)
                    {
                        if (x % KontaktabstandViertel != 0 || Durchlaufend(x, t.Start.Y, y)) continue;
                        Punkt unten = new(x, t.Start.Y), oben = new(x, y);
                        _punkte[t.Id].Add(unten);
                        _punkte[d.Id].Add(oben);
                        _kontakte.Add((t, unten, oben));
                    }
            }
    }

    private bool Durchlaufend(int x, int vonY, int bisY) =>
        _senkrecht.TryGetValue(x, out var liste) && liste.Exists(s => s.Start.Y <= vonY && s.Ende.Y >= bisY);

    /// <summary>Verschraubungen als sehr steife kurze Stäbe ohne Gewicht.</summary>
    private void KontakteVerbinden(Materialkatalog katalog)
    {
        foreach (var (traeger, unten, oben) in _kontakte)
        {
            var material = katalog[traeger.MaterialId];
            double l = oben.YMeter - unten.YMeter;
            Staebe.Add(new Stab
            {
                Teil = traeger, Q = material.QuerschnittFuer(traeger.Art)! with { TraegheitM4 = KontaktTraegheitM4 }, K1 = KnotenVon(unten), K2 = KnotenVon(oben),
                X1 = unten.XMeter, Y1 = unten.YMeter, C = 0, S = 1, L = l, E = material.EModulGPa * 1e6, Q_kN = 0, Kontakt = true,
            });
        }
    }

    private bool Verteile(Punkt p)
    {
        bool gefunden = false;
        if (_waagerecht.TryGetValue(p.Y, out var hl)) gefunden |= Anhaengen(hl, p.X, false, p);
        if (_senkrecht.TryGetValue(p.X, out var vl)) gefunden |= Anhaengen(vl, p.Y, true, p);
        return gefunden;
    }

    /// <summary>Haengt den Punkt an alle Teile der Linie, die ihn enthalten (hoechstens zwei). Gibt an, ob eines dabei war.</summary>
    private bool Anhaengen(List<Bauteil> liste, int stelle, bool senkrecht, Punkt p)
    {
        bool gefunden = false;
        for (int i = ErsterTreffer(liste, stelle, senkrecht); i < liste.Count; i++)
        {
            var t = liste[i];
            if ((senkrecht ? t.Start.Y : t.Start.X) > stelle) break;
            _punkte[t.Id].Add(p);
            gefunden = true;
        }
        return gefunden;
    }

    /// <summary>Index des ersten Teils auf der Linie, dessen Ende die Stelle erreicht (Teile ueberlappen nicht).</summary>
    private static int ErsterTreffer(List<Bauteil> liste, int stelle, bool senkrecht)
    {
        int lo = 0, hi = liste.Count - 1, erstes = liste.Count;
        while (lo <= hi)
        {
            int mitte = (lo + hi) / 2;
            int bis = senkrecht ? liste[mitte].Ende.Y : liste[mitte].Ende.X;
            if (bis >= stelle) { erstes = mitte; hi = mitte - 1; }
            else lo = mitte + 1;
        }
        return erstes;
    }

    /// <summary>
    /// Staebe zwischen aufeinanderfolgenden Punkten. Decken und Traeger liegen auf Mauerwerk gelenkig auf
    /// (Bauplan 0.2, Schritt 7): Mauerwerk nimmt kein Biegemoment auf.
    /// </summary>
    private void StaebeBilden(Materialkatalog katalog, bool pauschaleNutzlast)
    {
        var mauerPunkte = new HashSet<Punkt>();
        foreach (var b in Aktiv)
            if (b.IstSenkrecht && katalog.Gibt(b.MaterialId) && katalog[b.MaterialId].QuerschnittFuer(b.Art) is { BiegungKNm: 0 })
                mauerPunkte.UnionWith(_punkte[b.Id]);

        foreach (var b in AufLinien)
        {
            var material = katalog[b.MaterialId];
            var q = material.QuerschnittFuer(b.Art)
                ?? throw new InvalidOperationException($"keine Statikwerte für {Bauteil.ArtName(b.Art)} aus {material.Name}");
            var liste = _punkte[b.Id];
            if (b.IstSenkrecht) liste.Sort((p, r) => p.Y.CompareTo(r.Y));
            else liste.Sort((p, r) => p.X.CompareTo(r.X));
            double last = Statikrechnung.LastJeMeterKN(b, katalog, pauschaleNutzlast);
            var eigene = new List<Stab>();
            for (int i = 0; i + 1 < liste.Count; i++)
            {
                var a = liste[i];
                var e = liste[i + 1];
                if (a == e) continue; // doppelt gefundener Punkt
                double dx = e.XMeter - a.XMeter, dy = e.YMeter - a.YMeter;
                double l = Math.Sqrt(dx * dx + dy * dy);
                var stab = new Stab
                {
                    Teil = b, Q = q, K1 = KnotenVon(a), K2 = KnotenVon(e),
                    X1 = a.XMeter, Y1 = a.YMeter, C = dx / l, S = dy / l, L = l,
                    E = material.EModulGPa * 1e6, Q_kN = last,
                };
                if (!b.IstSenkrecht)
                {
                    stab.Gelenk1 = a == b.Start && mauerPunkte.Contains(a);
                    stab.Gelenk2 = e == b.Ende && mauerPunkte.Contains(e);
                }
                Staebe.Add(stab);
                eigene.Add(stab);
            }
            StaebeJeTeil[b.Id] = eigene;
        }
    }

    private int KnotenVon(Punkt p)
    {
        if (!Knoten.TryGetValue(p, out int k))
        {
            k = KnotenOrt.Count;
            Knoten[p] = k;
            KnotenOrt.Add(p);
        }
        return k;
    }
}
