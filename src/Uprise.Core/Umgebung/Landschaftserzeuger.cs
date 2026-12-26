using Uprise.Core.Gaeste;

namespace Uprise.Core.Umgebung;

/// <summary>
/// Erzeugt die Landschaft aus der Startzahl (DR 2.3, Runde 17: jedes Spiel anders). Dieselbe Startzahl ergibt dieselbe Karte.
/// Reihenfolge: Gelände, Orte, Straßen. Ein Dorf liegt immer nah am Haus, damit jedes Spiel fair beginnt.
/// </summary>
public static class Landschaftserzeuger
{
    /// <summary>Eigene Nummer für den Zufall, damit Wetter, Gäste und Boden unverändert bleiben.</summary>
    private const int Zufallsnummer = -43;

    public static Landschaft Erzeugen(Umgebungsregeln regeln, int startzahl)
    {
        int n = regeln.FelderJeSeite;
        var hoehe = Rauschen(n, Zufall.Fuer(startzahl, 1, Zufallsnummer));
        var feuchte = Rauschen(n, Zufall.Fuer(startzahl, 2, Zufallsnummer));
        var gelaende = Gelaendekarte(regeln, hoehe, feuchte);
        var orte = OrteSetzen(regeln, gelaende, Zufall.Fuer(startzahl, 3, Zufallsnummer));
        return new Landschaft(gelaende, Strassennetz(regeln, gelaende, orte), orte, regeln.FeldKm);
    }

    // ---------- Gelände ----------

    /// <summary>Weiches Rauschen aus drei Lagen: große Formen mit immer feineren Einzelheiten.</summary>
    private static double[,] Rauschen(int n, Random z)
    {
        var summe = new double[n, n];
        double gewicht = 1;
        foreach (int kacheln in new[] { 5, 10, 20 })
        {
            var gitter = new double[kacheln + 2, kacheln + 2];
            for (int x = 0; x < kacheln + 2; x++)
                for (int y = 0; y < kacheln + 2; y++) gitter[x, y] = z.NextDouble();
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++) summe[x, y] += gewicht * Zwischenwert(gitter, (double)x * kacheln / n, (double)y * kacheln / n);
            gewicht /= 2;
        }
        return summe;
    }

    private static double Zwischenwert(double[,] g, double x, double y)
    {
        int a = (int)x, b = (int)y;
        double u = Weich(x - a), v = Weich(y - b);
        return (g[a, b] * (1 - u) + g[a + 1, b] * u) * (1 - v) + (g[a, b + 1] * (1 - u) + g[a + 1, b + 1] * u) * v;
    }

    private static double Weich(double t) => t * t * (3 - 2 * t);

    /// <summary>Die höchsten Felder werden Berge, die tiefsten Seen, die feuchtesten des Rests Wald. So stimmen die Anteile auf jeder Karte.</summary>
    private static Gelaende[,] Gelaendekarte(Umgebungsregeln regeln, double[,] hoehe, double[,] feuchte)
    {
        int n = regeln.FelderJeSeite;
        double bergAb = Schwelle(hoehe, 1 - regeln.Anteile.Berg), wasserBis = Schwelle(hoehe, regeln.Anteile.Wasser),
            waldAb = Schwelle(feuchte, 1 - regeln.Anteile.Wald);
        var karte = new Gelaende[n, n];
        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
                karte[x, y] = Entfernung(regeln, x, y) <= regeln.FreiUmsHausKm ? Gelaende.Wiese
                    : hoehe[x, y] >= bergAb ? Gelaende.Berg
                    : hoehe[x, y] <= wasserBis ? Gelaende.Wasser
                    : feuchte[x, y] >= waldAb ? Gelaende.Wald : Gelaende.Wiese;
        return karte;
    }

    private static double Schwelle(double[,] werte, double anteil)
    {
        var sortiert = werte.Cast<double>().Order().ToArray();
        return sortiert[Math.Clamp((int)(anteil * sortiert.Length), 0, sortiert.Length - 1)];
    }

    private static (double X, double Y) Km(Umgebungsregeln regeln, int x, int y) =>
        ((x + 0.5 - regeln.FelderJeSeite / 2.0) * regeln.FeldKm, (y + 0.5 - regeln.FelderJeSeite / 2.0) * regeln.FeldKm);

    private static double Entfernung(Umgebungsregeln regeln, int x, int y)
    {
        var (a, b) = Km(regeln, x, y);
        return Math.Sqrt(a * a + b * b);
    }

    // ---------- Orte ----------

    private static List<Ort> OrteSetzen(Umgebungsregeln regeln, Gelaende[,] karte, Random z)
    {
        var orte = new List<Ort>();
        var vergeben = new HashSet<string>();
        foreach (var platz in regeln.Orte)
        {
            var (x, y) = PlatzSuchen(regeln, karte, platz, orte, z);
            karte[x, y] = Gelaende.Wiese; // ein Ort steht nie im Wasser oder auf dem Gipfel
            var (xKm, yKm) = Km(regeln, x, y);
            string bild = Bild(karte, platz.Ortsart, x, y);
            string name = platz.Ortsart == Ortsart.Flughafen ? Texte.Sprache.T("Flughafen") : Name(regeln.Namen[bild], vergeben, z);
            orte.Add(new Ort(orte.Count + 1, platz.Ortsart, bild, name, xKm, yKm));
        }
        return orte;
    }

    /// <summary>
    /// Ein freies Feld in der richtigen Entfernung mit Abstand zu den anderen Orten. Ist der Abstand nirgends möglich, zählt das
    /// Feld mit dem größten Abstand; so hat jede Karte alle Orte.
    /// </summary>
    private static (int X, int Y) PlatzSuchen(Umgebungsregeln regeln, Gelaende[,] karte, Ortsplatz platz, List<Ort> orte, Random z)
    {
        int n = regeln.FelderJeSeite;
        var ring = new List<(int X, int Y, double Abstand, bool Land)>();
        for (int x = 1; x < n - 1; x++)
            for (int y = 1; y < n - 1; y++)
            {
                double weit = Entfernung(regeln, x, y);
                if (weit < platz.VonKm || weit > platz.BisKm) continue;
                var (a, b) = Km(regeln, x, y);
                double abstand = orte.Count == 0 ? double.MaxValue : orte.Min(o => Math.Sqrt((o.XKm - a) * (o.XKm - a) + (o.YKm - b) * (o.YKm - b)));
                ring.Add((x, y, abstand, karte[x, y] is Gelaende.Wiese or Gelaende.Wald));
            }
        var gut = ring.Where(f => f.Land && f.Abstand >= regeln.AbstandOrteKm).ToList();
        var wahl = gut.Count > 0 ? gut[z.Next(gut.Count)] : ring.MaxBy(f => f.Abstand);
        return (wahl.X, wahl.Y);
    }

    /// <summary>Ausflugsziele richten sich nach der Gegend: am Wasser ein See, an den Bergen ein Gipfel, sonst eine Ruine.</summary>
    private static string Bild(Gelaende[,] karte, Ortsart art, int x, int y) => art switch
    {
        Ortsart.Dorf => "dorf",
        Ortsart.Stadt => "stadt",
        Ortsart.Flughafen => "flughafen",
        _ => Nahe(karte, x, y, Gelaende.Wasser) ? "see" : Nahe(karte, x, y, Gelaende.Berg) ? "berg" : "ruine",
    };

    private static string Name(List<string> namen, HashSet<string> vergeben, Random z)
    {
        var frei = namen.Where(name => !vergeben.Contains(name)).ToList();
        string gewaehlt = frei[z.Next(frei.Count)];
        vergeben.Add(gewaehlt);
        return gewaehlt;
    }

    private static bool Nahe(Gelaende[,] karte, int x, int y, Gelaende was)
    {
        int n = karte.GetLength(0);
        for (int a = Math.Max(0, x - 2); a <= Math.Min(n - 1, x + 2); a++)
            for (int b = Math.Max(0, y - 2); b <= Math.Min(n - 1, y + 2); b++)
                if (karte[a, b] == was) return true;
        return false;
    }

    // ---------- Straßen ----------

    /// <summary>
    /// Die Landstraße läuft von West nach Ost am Haus vorbei. Jeder Ort bekommt den leichtesten Weg zum Haus; vorhandene Straßen
    /// sind billig, deshalb laufen Wege zusammen.
    /// </summary>
    private static bool[,] Strassennetz(Umgebungsregeln regeln, Gelaende[,] karte, List<Ort> orte)
    {
        int n = regeln.FelderJeSeite, mitte = n / 2;
        var strasse = new bool[n, n];
        strasse[mitte, mitte] = true;
        Verbinden(regeln, karte, strasse, (0, mitte));
        Verbinden(regeln, karte, strasse, (n - 1, mitte));
        foreach (var o in orte.OrderBy(o => o.EntfernungKm))
            Verbinden(regeln, karte, strasse, ((int)(o.XKm / regeln.FeldKm + n / 2.0), (int)(o.YKm / regeln.FeldKm + n / 2.0)));
        return strasse;
    }

    private static void Verbinden(Umgebungsregeln regeln, Gelaende[,] karte, bool[,] strasse, (int X, int Y) start)
    {
        int n = regeln.FelderJeSeite;
        var ziel = (X: n / 2, Y: n / 2);
        var kosten = new Dictionary<(int X, int Y), double> { [start] = 0 };
        var vorher = new Dictionary<(int X, int Y), (int X, int Y)>();
        var offen = new PriorityQueue<(int X, int Y), double>();
        offen.Enqueue(start, 0);
        while (offen.TryDequeue(out var feld, out double bisher))
        {
            if (feld == ziel) break;
            if (bisher > kosten[feld]) continue; // veralteter Eintrag
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var neu = (X: feld.X + dx, Y: feld.Y + dy);
                if (neu.X < 0 || neu.Y < 0 || neu.X >= n || neu.Y >= n) continue;
                double k = bisher + Schritt(regeln.Wegkosten, karte[neu.X, neu.Y], strasse[neu.X, neu.Y]);
                if (kosten.TryGetValue(neu, out double alt) && alt <= k) continue;
                kosten[neu] = k;
                vorher[neu] = feld;
                offen.Enqueue(neu, k);
            }
        }
        for (var f = ziel; ; f = vorher[f])
        {
            strasse[f.X, f.Y] = true;
            if (f == start) return;
        }
    }

    private static double Schritt(Wegkosten w, Gelaende g, bool strasse) => strasse ? w.Strasse : g switch
    {
        Gelaende.Wald => w.Wald,
        Gelaende.Berg => w.Berg,
        Gelaende.Wasser => w.Wasser,
        _ => w.Wiese,
    };
}
