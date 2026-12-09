using System.Diagnostics;

namespace Uprise.Core.Statik;

/// <summary>
/// Ebenes Stabwerk mit 3 Freiheitsgraden je Knoten, K·u = F (Designreferenz 5.2 bis 5.8, Bauplan 0.2).
/// Nur Rechnung, kein Versagen (Leitplanke L6) und keine Godot-Physik (L4). Einheiten: kN, m, kNm.
/// </summary>
public static class Statikrechnung
{
    public const double Erdbeschleunigung = 9.81;

    /// <summary>Platzhalter-Nutzlast auf jeder Decke, solange es keine Raeume gibt (F1, Norman 08.12.2026; Zahlenpaket 4: Zimmer).</summary>
    public const double NutzlastDeckeKgJeM2 = 200;

    /// <summary>Unter dieser Zugkraft (kN) gilt Mauerwerk noch nicht als gerissen (Rechenrauschen).</summary>
    private const double RissSchwelleKN = 0.5;

    /// <summary>Rechnet den Bau durch. Wirft nie (L8): Fehler stehen im Ergebnis.</summary>
    /// <param name="setzung">Wie weit der Boden an jeder Stelle (X in Viertelmetern) eingesunken ist, in Metern nach unten
    /// (Stufe 0.3). null = nichts eingesunken, die Fusspunkte sind fest wie in Stufe 0.2.</param>
    public static Statikergebnis Berechne(IReadOnlyList<Bauteil> bauteile, IReadOnlyList<Testlast> testlasten, Materialkatalog katalog,
        Func<int, double>? setzung = null)
    {
        var uhr = Stopwatch.StartNew();
        try
        {
            return Rechne(bauteile, testlasten, katalog, setzung, uhr);
        }
        catch (Exception ex)
        {
            return Statikergebnis.MitFehler("Die Statik konnte nicht gerechnet werden (" + ex.Message + ").",
                Array.Empty<int>(), uhr.Elapsed.TotalMilliseconds);
        }
    }

    public static Statikergebnis Berechne(IReadOnlyList<Bauteil> bauteile, Materialkatalog katalog) =>
        Berechne(bauteile, Array.Empty<Testlast>(), katalog);

    /// <summary>Last je Meter (kN/m, nach unten) eines Bauteils aus Eigengewicht und Platzhalter-Nutzlast.</summary>
    public static double LastJeMeterKN(Bauteil b, Materialkatalog katalog)
    {
        double kgJeMeter = katalog.Berechne(b.Art, b.MaterialId, 1.0).GewichtKg;
        if (b.Art == BauteilArt.Decke && b.Start.Y > 0)
            kgJeMeter += NutzlastDeckeKgJeM2 * Materialkatalog.GebaeudetiefeMeter;
        return kgJeMeter * Erdbeschleunigung / 1000.0;
    }

    private sealed class Stab
    {
        public required Bauteil Teil;
        public required Querschnitt Q;
        public required int K1, K2;
        public required double X1, Y1, C, S, L, E, Q_kN; // Q_kN: Last je Meter nach unten
        public double[] Kraefte = new double[6]; // Endkraefte lokal
        public double Px, Py; // Last je Meter lokal
        public bool Gelenk1, Gelenk2; // Ende liegt gelenkig auf (kein Moment), z. B. auf Mauerwerk
        public bool HatGelenk => Gelenk1 || Gelenk2;
    }

    private static Statikergebnis Rechne(IReadOnlyList<Bauteil> bauteile, IReadOnlyList<Testlast> testlasten,
        Materialkatalog katalog, Func<int, double>? setzung, Stopwatch uhr)
    {
        var stehend = Tragpruefung.StehendeBauteile(bauteile);
        var teileErgebnis = new Dictionary<int, TeilErgebnis>();
        var aktiv = new List<Bauteil>();
        foreach (var b in bauteile)
        {
            if (!stehend.Contains(b.Id)) continue;
            if (b.IstFundament || (!b.IstSenkrecht && b.Start.Y == 0))
            {
                teileErgebnis[b.Id] = new TeilErgebnis(b.Id, 0, 0, 0, 0, false, true);
                continue;
            }
            aktiv.Add(b);
        }
        if (aktiv.Count == 0)
            return new Statikergebnis(null, Array.Empty<int>(), teileErgebnis, Array.Empty<Bodenkraft>(),
                new Dictionary<int, List<Abschnitt>>(), 0, 0, uhr.Elapsed.TotalMilliseconds);

        // 1. Punkte je Bauteil: Endpunkte, Kreuzungen, Testlasten.
        var waagerecht = new Dictionary<int, List<Bauteil>>(); // je Hoehe, sortiert nach X
        var senkrecht = new Dictionary<int, List<Bauteil>>(); // je X, sortiert nach Y
        foreach (var b in aktiv)
        {
            var tabelle = b.IstSenkrecht ? senkrecht : waagerecht;
            int schluessel = b.IstSenkrecht ? b.Start.X : b.Start.Y;
            if (!tabelle.TryGetValue(schluessel, out var liste)) tabelle[schluessel] = liste = new List<Bauteil>();
            liste.Add(b);
        }
        foreach (var l in waagerecht.Values) l.Sort((a, b) => a.Start.X.CompareTo(b.Start.X));
        foreach (var l in senkrecht.Values) l.Sort((a, b) => a.Start.Y.CompareTo(b.Start.Y));
        var hoehen = waagerecht.Keys.OrderBy(y => y).ToArray();

        var punkte = new Dictionary<int, List<Punkt>>();
        foreach (var b in aktiv) punkte[b.Id] = new List<Punkt>();

        bool Verteile(Punkt p)
        {
            bool gefunden = false;
            if (waagerecht.TryGetValue(p.Y, out var hl)) gefunden |= Anhaengen(hl, p.X, false, p, punkte);
            if (senkrecht.TryGetValue(p.X, out var vl)) gefunden |= Anhaengen(vl, p.Y, true, p, punkte);
            return gefunden;
        }

        foreach (var b in aktiv)
        {
            Verteile(b.Start);
            Verteile(b.Ende);
        }
        foreach (var v in aktiv.Where(b => b.IstSenkrecht))
        {
            int von = Array.BinarySearch(hoehen, v.Start.Y + 1);
            if (von < 0) von = ~von;
            for (int k = von; k < hoehen.Length && hoehen[k] < v.Ende.Y; k++)
            {
                var p = new Punkt(v.Start.X, hoehen[k]);
                if (Anhaengen(waagerecht[hoehen[k]], v.Start.X, false, p, punkte)) punkte[v.Id].Add(p);
            }
        }
        var lastpunkte = new List<(Punkt Ort, double KN)>();
        foreach (var t in testlasten)
        {
            if (t.Ort.Y == 0) continue; // steht auf dem Boden
            if (Verteile(t.Ort))
                lastpunkte.Add((t.Ort, t.Tonnen * Erdbeschleunigung));
        }

        // Decken und Traeger liegen auf Mauerwerk gelenkig auf (Bauplan 0.2, Schritt 7): Mauerwerk nimmt kein Biegemoment auf.
        var mauerPunkte = new HashSet<Punkt>();
        foreach (var b in aktiv)
            if (b.IstSenkrecht && katalog.Gibt(b.MaterialId) && katalog[b.MaterialId].QuerschnittFuer(b.Art) is { BiegungKNm: 0 })
                mauerPunkte.UnionWith(punkte[b.Id]);

        // 2. Knoten und Staebe.
        var knoten = new Dictionary<Punkt, int>();
        var knotenOrt = new List<Punkt>();
        int KnotenVon(Punkt p)
        {
            if (!knoten.TryGetValue(p, out int k))
            {
                k = knotenOrt.Count;
                knoten[p] = k;
                knotenOrt.Add(p);
            }
            return k;
        }

        var staebe = new List<Stab>();
        var stabeJeTeil = new Dictionary<int, List<Stab>>();
        foreach (var b in aktiv)
        {
            var material = katalog[b.MaterialId];
            var q = material.QuerschnittFuer(b.Art)
                ?? throw new InvalidOperationException($"keine Statikwerte für {Bauteil.ArtName(b.Art)} aus {material.Name}");
            var liste = punkte[b.Id];
            if (b.IstSenkrecht) liste.Sort((p, q) => p.Y.CompareTo(q.Y));
            else liste.Sort((p, q) => p.X.CompareTo(q.X));
            double last = LastJeMeterKN(b, katalog);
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
                staebe.Add(stab);
                eigene.Add(stab);
            }
            stabeJeTeil[b.Id] = eigene;
        }

        // 3. Freiheitsgrade: Knoten auf dem Boden sind eingespannt. Reihenfolge nach Reverse Cuthill-McKee.
        int n = knotenOrt.Count;
        var fest = new bool[n];
        for (int k = 0; k < n; k++) fest[k] = knotenOrt[k].Y == 0;
        var nachbarn = new List<int>[n];
        for (int k = 0; k < n; k++) nachbarn[k] = new List<int>();
        foreach (var s in staebe)
        {
            nachbarn[s.K1].Add(s.K2);
            nachbarn[s.K2].Add(s.K1);
        }
        // 3a. Eingesunkener Boden (Stufe 0.3): Je zusammenhaengendem Tragwerk eine Neigung aus der Ausgleichsgeraden der
        // Setzungen. Fusspunkte bekommen senkrecht -Setzung und diese Drehung vorgegeben; die Schwerkraft wirkt im
        // geneigten Bau schraeg (Schieflast). Starres Einsinken erzeugt so keine Kraefte.
        var gruppe = Gruppen(n, staebe);
        var neigungJeGruppe = new Dictionary<int, double>();
        var vorgabe = new Dictionary<int, (double V, double T)>();
        var neigungen = new List<Gebaeudeneigung>();
        if (setzung is not null)
        {
            var fuesseJeGruppe = new Dictionary<int, List<(double X, double V)>>();
            for (int k = 0; k < n; k++)
            {
                if (!fest[k]) continue;
                double v = -setzung(knotenOrt[k].X);
                if (!fuesseJeGruppe.TryGetValue(gruppe[k], out var l)) fuesseJeGruppe[gruppe[k]] = l = new List<(double, double)>();
                l.Add((knotenOrt[k].XMeter, v));
            }
            foreach (var (g, fuesse) in fuesseJeGruppe)
            {
                double theta = 0;
                if (fuesse.Exists(f => f.V != 0) && fuesse.Select(f => f.X).Distinct().Count() >= 2)
                {
                    double mx = fuesse.Average(f => f.X), mv = fuesse.Average(f => f.V);
                    double zaehler = fuesse.Sum(f => (f.X - mx) * (f.V - mv));
                    double nenner = fuesse.Sum(f => (f.X - mx) * (f.X - mx));
                    theta = zaehler / nenner;
                }
                neigungJeGruppe[g] = theta;
            }
            for (int k = 0; k < n; k++)
            {
                if (!fest[k]) continue;
                double v = -setzung(knotenOrt[k].X);
                double t = neigungJeGruppe.GetValueOrDefault(gruppe[k]);
                if (v != 0 || t != 0) vorgabe[k] = (v, t);
            }
            var teileJeGruppe = new Dictionary<int, HashSet<int>>();
            foreach (var st in staebe)
            {
                if (!teileJeGruppe.TryGetValue(gruppe[st.K1], out var h)) teileJeGruppe[gruppe[st.K1]] = h = new HashSet<int>();
                h.Add(st.Teil.Id);
            }
            foreach (var (g, theta) in neigungJeGruppe)
            {
                if (!teileJeGruppe.TryGetValue(g, out var ids)) continue;
                var liste = aktiv.Where(b => ids.Contains(b.Id)).ToList();
                neigungen.Add(new Gebaeudeneigung(ids.OrderBy(i => i).ToList(), theta,
                    liste.Min(b => b.Start.XMeter), liste.Max(b => b.Ende.XMeter), liste.Max(b => b.Ende.YMeter)));
            }
        }
        foreach (var st in staebe)
        {
            // Schwerkraft im (moeglicherweise geneigten) Bau: global (-sin θ, -cos θ) · q, lokal gedreht.
            double theta = neigungJeGruppe.GetValueOrDefault(gruppe[st.K1]);
            double gx = -Math.Sin(theta), gy = -Math.Cos(theta);
            st.Px = (st.C * gx + st.S * gy) * st.Q_kN;
            st.Py = (-st.S * gx + st.C * gy) * st.Q_kN;
        }
        double Vorgabe(int knotenIndex, int richtung) =>
            richtung == 0 || !vorgabe.TryGetValue(knotenIndex, out var w) ? 0 : richtung == 1 ? w.V : w.T;

        var reihenfolge = ReverseCuthillMcKee(nachbarn, fest);
        var nummer = new int[n];
        Array.Fill(nummer, -1);
        for (int i = 0; i < reihenfolge.Count; i++) nummer[reihenfolge[i]] = i;
        int fg = reihenfolge.Count * 3;

        int Fg(int knotenIndex, int richtung) => nummer[knotenIndex] < 0 ? -1 : nummer[knotenIndex] * 3 + richtung;

        var erste = new int[fg];
        for (int j = 0; j < fg; j++) erste[j] = j;
        var stabFg = new int[staebe.Count][];
        for (int si = 0; si < staebe.Count; si++)
        {
            var s = staebe[si];
            var f = new[] { Fg(s.K1, 0), Fg(s.K1, 1), Fg(s.K1, 2), Fg(s.K2, 0), Fg(s.K2, 1), Fg(s.K2, 2) };
            stabFg[si] = f;
            int min = int.MaxValue;
            foreach (int d in f) if (d >= 0) min = Math.Min(min, d);
            foreach (int d in f) if (d >= 0) erste[d] = Math.Min(erste[d], min);
        }

        // 4. Steifigkeit und Lasten zusammensetzen.
        var matrix = new Skyline(erste);
        var rechts = new double[fg];
        var kg = new double[6, 6];
        var peq = new double[6];
        var gelenk = new Gelenkmatrizen();
        for (int si = 0; si < staebe.Count; si++)
        {
            var s = staebe[si];
            if (s.HatGelenk)
            {
                gelenk.Berechne(s);
                gelenk.Global(s, kg, peq);
            }
            else
            {
                GlobaleSteifigkeit(s, kg);
                AequivalenteLasten(s, peq, global: true);
            }
            var f = stabFg[si];
            bool vorgegeben = vorgabe.Count > 0 && (vorgabe.ContainsKey(s.K1) || vorgabe.ContainsKey(s.K2));
            for (int a = 0; a < 6; a++)
            {
                if (f[a] < 0) continue;
                rechts[f[a]] += peq[a];
                for (int b = a; b < 6; b++)
                    if (f[b] >= 0) matrix.Addiere(f[a], f[b], kg[a, b]);
                if (!vorgegeben) continue;
                // Vorgegebene Verschiebung eines festen Knotens als Ersatzlast: -K_fs · u_s.
                for (int b = 0; b < 6; b++)
                    if (f[b] < 0) rechts[f[a]] -= kg[a, b] * Vorgabe(b < 3 ? s.K1 : s.K2, b % 3);
            }
        }
        foreach (var (ort, kn) in lastpunkte)
        {
            int k = knoten[ort];
            double theta = neigungJeGruppe.GetValueOrDefault(gruppe[k]);
            int dx = Fg(k, 0), dy = Fg(k, 1);
            if (dx >= 0) rechts[dx] -= kn * Math.Sin(theta);
            if (dy >= 0) rechts[dy] -= kn * Math.Cos(theta);
        }

        // 5. Loesen.
        if (fg > 0)
        {
            if (!matrix.Zerlege(out int spalte))
            {
                int k = reihenfolge[spalte / 3];
                var betroffen = staebe.Where(s => s.K1 == k || s.K2 == k).Select(s => s.Teil.Id).Distinct().ToList();
                return Statikergebnis.MitFehler(
                    "Dieser Bau ist beweglich und lässt sich nicht berechnen. Er braucht mehr Halt.",
                    betroffen, uhr.Elapsed.TotalMilliseconds);
            }
            matrix.Loese(rechts);
        }

        // 6. Auswertung je Stab, dann je Bauteil.
        var verschiebung = new double[6];
        var lokal = new double[6];
        var kl = new double[6, 6];
        var reaktion = new Dictionary<int, double>();
        var abschnitte = new Dictionary<int, List<Abschnitt>>();
        for (int si = 0; si < staebe.Count; si++)
        {
            var s = staebe[si];
            var f = stabFg[si];
            for (int a = 0; a < 6; a++) verschiebung[a] = f[a] >= 0 ? rechts[f[a]] : Vorgabe(a < 3 ? s.K1 : s.K2, a % 3);
            // lokal = T · global
            lokal[0] = s.C * verschiebung[0] + s.S * verschiebung[1];
            lokal[1] = -s.S * verschiebung[0] + s.C * verschiebung[1];
            lokal[2] = verschiebung[2];
            lokal[3] = s.C * verschiebung[3] + s.S * verschiebung[4];
            lokal[4] = -s.S * verschiebung[3] + s.C * verschiebung[4];
            lokal[5] = verschiebung[5];
            if (s.HatGelenk)
            {
                gelenk.Berechne(s);
                gelenk.Endkraefte(lokal, s.Kraefte); // setzt auch die Drehung am Gelenk
            }
            else
            {
                LokaleSteifigkeit(s, kl);
                AequivalenteLasten(s, peq, global: false);
                for (int a = 0; a < 6; a++)
                {
                    double summe = 0;
                    for (int b = 0; b < 6; b++) summe += kl[a, b] * lokal[b];
                    s.Kraefte[a] = summe - peq[a];
                }
            }
            // Reaktionen an festen Knoten: senkrechte Komponente der Endkraefte in Weltrichtung.
            if (fest[s.K1]) Addiere(reaktion, s.K1, s.S * s.Kraefte[0] + s.C * s.Kraefte[1]);
            if (fest[s.K2]) Addiere(reaktion, s.K2, s.S * s.Kraefte[3] + s.C * s.Kraefte[4]);

            if (!abschnitte.TryGetValue(s.Teil.Id, out var liste)) abschnitte[s.Teil.Id] = liste = new List<Abschnitt>();
            liste.Add(new Abschnitt(s.X1, s.Y1, s.C, s.S, s.L, s.E * s.Q.TraegheitM4,
                lokal[0], lokal[1], lokal[2], lokal[3], lokal[4], lokal[5], s.Px, s.Py,
                s.Kraefte[0], s.Kraefte[1], s.Kraefte[2]));
        }

        foreach (var (id, eigene) in stabeJeTeil)
            teileErgebnis[id] = Werte(eigene, abschnitte.GetValueOrDefault(id));

        var bodenkraefte = reaktion
            .Select(kv => new Bodenkraft(knotenOrt[kv.Key], kv.Value))
            .OrderBy(b => b.Ort.X)
            .ToList();

        return new Statikergebnis(null, Array.Empty<int>(), teileErgebnis, bodenkraefte, abschnitte,
            n, staebe.Count, uhr.Elapsed.TotalMilliseconds) { Neigungen = neigungen };
    }

    /// <summary>Zusammenhaengende Tragwerke: Gruppennummer je Knoten (Vereinigungssuche ueber die Staebe).</summary>
    private static int[] Gruppen(int n, List<Stab> staebe)
    {
        var eltern = new int[n];
        for (int i = 0; i < n; i++) eltern[i] = i;
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        foreach (var s in staebe)
        {
            int a = Wurzel(s.K1), b = Wurzel(s.K2);
            if (a != b) eltern[a] = b;
        }
        var gruppe = new int[n];
        for (int i = 0; i < n; i++) gruppe[i] = Wurzel(i);
        return gruppe;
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

    /// <summary>Haengt den Punkt an alle Teile der Linie, die ihn enthalten (hoechstens zwei). Gibt an, ob eines dabei war.</summary>
    private static bool Anhaengen(List<Bauteil> liste, int stelle, bool senkrecht, Punkt p, Dictionary<int, List<Punkt>> punkte)
    {
        bool gefunden = false;
        for (int i = ErsterTreffer(liste, stelle, senkrecht); i < liste.Count; i++)
        {
            var t = liste[i];
            if ((senkrecht ? t.Start.Y : t.Start.X) > stelle) break;
            punkte[t.Id].Add(p);
            gefunden = true;
        }
        return gefunden;
    }

    private static void Addiere(Dictionary<int, double> tabelle, int schluessel, double wert) =>
        tabelle[schluessel] = tabelle.GetValueOrDefault(schluessel) + wert;

    /// <summary>Auslastung, Kraefte und Durchbiegung eines Bauteils aus seinen Staeben.</summary>
    private static TeilErgebnis Werte(List<Stab> eigene, List<Abschnitt>? abschnitte)
    {
        var teil = eigene[0].Teil;
        double auslastung = 0, normal = 0, moment = 0;
        bool riss = false;
        Span<double> stellen = stackalloc double[6];
        foreach (var s in eigene)
        {
            var q = s.Q;
            double knick = 1.0 / (1.0 + Math.Pow(s.L / q.KnicklaengeM, 2));
            double druckTragkraft = q.DruckKN * knick;
            // Stellen: 0, L/4, L/2, 3L/4, L und der Scheitel der Momentenlinie.
            int anzahl = 0;
            for (int k = 0; k <= 4; k++) stellen[anzahl++] = s.L * k / 4;
            if (Math.Abs(s.Py) > 1e-12)
            {
                double scheitel = -s.Kraefte[1] / s.Py;
                if (scheitel > 0 && scheitel < s.L) stellen[anzahl++] = scheitel;
            }
            for (int i = 0; i < anzahl; i++)
            {
                double x = stellen[i];
                double nx = -s.Kraefte[0] - s.Px * x; // Zug positiv
                double mx = Math.Abs(-s.Kraefte[2] + s.Kraefte[1] * x + s.Py * x * x / 2);
                if (Math.Abs(nx) > Math.Abs(normal)) normal = nx;
                moment = Math.Max(moment, mx);

                double anteilN;
                if (nx < 0) anteilN = -nx / druckTragkraft;
                else if (q.ZugKN > 0) anteilN = nx / q.ZugKN;
                else
                {
                    anteilN = 0;
                    if (nx > RissSchwelleKN) riss = true;
                }

                double anteilM;
                if (q.BiegungKNm > 0) anteilM = mx / q.BiegungKNm;
                else
                {
                    // Kernregel: Ohne Zugfestigkeit darf die Kraft hoechstens um Dicke/6 aus der Mitte wandern.
                    anteilM = 0;
                    double erlaubt = Math.Max(0, -nx) * q.DickeM / 6;
                    if (mx > erlaubt + RissSchwelleKN) riss = true;
                }
                auslastung = Math.Max(auslastung, anteilN + anteilM);
            }
        }

        double durchbiegung = 0;
        if (abschnitte is { Count: > 0 })
        {
            var erster = abschnitte[0];
            var letzter = abschnitte[^1];
            var (_, v0) = erster.Verschiebung(0);
            var (_, vn) = letzter.Verschiebung(letzter.L);
            double gesamt = abschnitte.Sum(a => a.L);
            double weg = 0;
            foreach (var a in abschnitte)
            {
                for (int k = 0; k <= 8; k++)
                {
                    double x = a.L * k / 8;
                    var (_, v) = a.Verschiebung(x);
                    double sehne = v0 + (vn - v0) * (weg + x) / gesamt;
                    durchbiegung = Math.Max(durchbiegung, Math.Abs(v - sehne));
                }
                weg += a.L;
            }
        }
        return new TeilErgebnis(teil.Id, auslastung, normal, moment, durchbiegung, riss, false);
    }

    private static void LokaleSteifigkeit(Stab s, double[,] k)
    {
        double l = s.L, ea = s.E * s.Q.FlaecheM2, ei = s.E * s.Q.TraegheitM4;
        double a = ea / l, b = 12 * ei / (l * l * l), c = 6 * ei / (l * l), d = 4 * ei / l, e = 2 * ei / l;
        Array.Clear(k);
        k[0, 0] = a; k[0, 3] = -a; k[3, 0] = -a; k[3, 3] = a;
        k[1, 1] = b; k[1, 2] = c; k[1, 4] = -b; k[1, 5] = c;
        k[2, 1] = c; k[2, 2] = d; k[2, 4] = -c; k[2, 5] = e;
        k[4, 1] = -b; k[4, 2] = -c; k[4, 4] = b; k[4, 5] = -c;
        k[5, 1] = c; k[5, 2] = e; k[5, 4] = -c; k[5, 5] = d;
    }

    /// <summary>
    /// Stab mit Gelenk an einem oder beiden Enden: Die Drehung dort wird aus der Steifigkeit herausgerechnet
    /// (statische Kondensation). So entsteht am Gelenk kein Moment.
    /// </summary>
    private sealed class Gelenkmatrizen
    {
        private readonly double[,] _k = new double[6, 6];
        private readonly double[] _f0 = new double[6]; // Festeinspannkraefte (lokal)
        private readonly double[] _zeile2 = new double[6], _zeile5 = new double[6];
        private double _f02, _f05;
        private bool _g1, _g2;

        public void Berechne(Stab s)
        {
            LokaleSteifigkeit(s, _k);
            var peq = new double[6];
            AequivalenteLasten(s, peq, global: false);
            for (int i = 0; i < 6; i++) _f0[i] = -peq[i];
            _g1 = s.Gelenk1;
            _g2 = s.Gelenk2;
            if (_g1) Verdichte(2, _zeile2, out _f02);
            if (_g2) Verdichte(5, _zeile5, out _f05);
        }

        private void Verdichte(int r, double[] zeile, out double f0r)
        {
            double krr = _k[r, r];
            for (int j = 0; j < 6; j++) zeile[j] = _k[r, j];
            f0r = _f0[r];
            for (int i = 0; i < 6; i++)
            {
                if (i == r) continue;
                double faktor = _k[i, r] / krr;
                for (int j = 0; j < 6; j++)
                    if (j != r) _k[i, j] -= faktor * zeile[j];
                _f0[i] -= faktor * f0r;
            }
            for (int j = 0; j < 6; j++) { _k[r, j] = 0; _k[j, r] = 0; }
            _f0[r] = 0;
        }

        /// <summary>Steifigkeit und Ersatzlasten in Weltrichtung.</summary>
        public void Global(Stab s, double[,] kg, double[] peq)
        {
            // kg = Tᵀ k T blockweise; R = [c s 0; -s c 0; 0 0 1]
            double c = s.C, sn = s.S;
            double R(int a, int b) => (a % 3, b % 3) switch
            {
                (0, 0) => c, (0, 1) => sn, (1, 0) => -sn, (1, 1) => c, (2, 2) => 1, _ => 0,
            };
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 6; j++)
                {
                    double summe = 0;
                    int bi = i / 3 * 3, bj = j / 3 * 3;
                    for (int a = bi; a < bi + 3; a++)
                        for (int b = bj; b < bj + 3; b++)
                            summe += R(a, i) * _k[a, b] * R(b, j);
                    kg[i, j] = summe;
                }
            for (int o = 0; o < 6; o += 3)
            {
                double u = -_f0[o], v = -_f0[o + 1];
                peq[o] = c * u - sn * v;
                peq[o + 1] = sn * u + c * v;
                peq[o + 2] = -_f0[o + 2];
            }
        }

        /// <summary>Endkraefte lokal; ersetzt in <paramref name="lokal"/> die Drehung am Gelenk durch die des Stabs.</summary>
        public void Endkraefte(double[] lokal, double[] kraefte)
        {
            for (int a = 0; a < 6; a++)
            {
                double summe = _f0[a];
                for (int b = 0; b < 6; b++) summe += _k[a, b] * lokal[b];
                kraefte[a] = summe;
            }
            // Drehung am Gelenk zurueckrechnen (umgekehrte Reihenfolge der Verdichtung).
            if (_g2) lokal[5] = Drehung(5, _zeile5, _f05, lokal);
            if (_g1) lokal[2] = Drehung(2, _zeile2, _f02, lokal);
        }

        private static double Drehung(int r, double[] zeile, double f0r, double[] lokal)
        {
            double summe = f0r;
            for (int j = 0; j < 6; j++) if (j != r) summe += zeile[j] * lokal[j];
            return -summe / zeile[r];
        }
    }

    /// <summary>Steifigkeit in Weltrichtung (Tᵀ·k·T) in geschlossener Form, ohne Zwischenspeicher.</summary>
    private static void GlobaleSteifigkeit(Stab s, double[,] kg)
    {
        double l = s.L, ea = s.E * s.Q.FlaecheM2, ei = s.E * s.Q.TraegheitM4;
        double x = ea / l, y1 = 12 * ei / (l * l * l), y2 = 6 * ei / (l * l), y3 = 4 * ei / l, y4 = 2 * ei / l;
        double c = s.C, sn = s.S;
        double k11 = x * c * c + y1 * sn * sn, k12 = (x - y1) * c * sn, k22 = x * sn * sn + y1 * c * c;
        double k13 = -y2 * sn, k23 = y2 * c;
        double[] zeile0 = { k11, k12, k13, -k11, -k12, k13 };
        double[] zeile1 = { k12, k22, k23, -k12, -k22, k23 };
        double[] zeile2 = { k13, k23, y3, -k13, -k23, y4 };
        double[] zeile3 = { -k11, -k12, -k13, k11, k12, -k13 };
        double[] zeile4 = { -k12, -k22, -k23, k12, k22, -k23 };
        double[] zeile5 = { k13, k23, y4, -k13, -k23, y3 };
        var zeilen = new[] { zeile0, zeile1, zeile2, zeile3, zeile4, zeile5 };
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 6; j++)
                kg[i, j] = zeilen[i][j];
    }

    /// <summary>Ersatzlasten der gleichmaessigen Last an den Stabenden (lokal oder in Weltrichtung).</summary>
    private static void AequivalenteLasten(Stab s, double[] p, bool global)
    {
        double l = s.L;
        p[0] = s.Px * l / 2; p[1] = s.Py * l / 2; p[2] = s.Py * l * l / 12;
        p[3] = s.Px * l / 2; p[4] = s.Py * l / 2; p[5] = -s.Py * l * l / 12;
        if (!global) return;
        for (int o = 0; o < 6; o += 3)
        {
            double u = p[o], v = p[o + 1];
            p[o] = s.C * u - s.S * v;
            p[o + 1] = s.S * u + s.C * v;
        }
    }

    /// <summary>Reverse Cuthill-McKee ueber die freien Knoten; feste Knoten bekommen keine Nummer.</summary>
    private static List<int> ReverseCuthillMcKee(List<int>[] nachbarn, bool[] fest)
    {
        int n = nachbarn.Length;
        var grad = new int[n];
        for (int k = 0; k < n; k++) grad[k] = nachbarn[k].Count(x => !fest[x]);
        var besucht = new bool[n];
        var ergebnis = new List<int>(n);
        var starts = Enumerable.Range(0, n).Where(k => !fest[k]).OrderBy(k => grad[k]).ToList();
        var schlange = new Queue<int>();
        foreach (int start in starts)
        {
            if (besucht[start]) continue;
            besucht[start] = true;
            schlange.Enqueue(start);
            while (schlange.Count > 0)
            {
                int k = schlange.Dequeue();
                ergebnis.Add(k);
                foreach (int x in nachbarn[k].Where(x => !fest[x] && !besucht[x]).Distinct().OrderBy(x => grad[x]))
                {
                    besucht[x] = true;
                    schlange.Enqueue(x);
                }
            }
        }
        ergebnis.Reverse();
        return ergebnis;
    }
}
