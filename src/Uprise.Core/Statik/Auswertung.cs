namespace Uprise.Core.Statik;

/// <summary>
/// Aus den Verschiebungen: Endkraefte je Stab, Bodenkraefte, Verlauf je Abschnitt und Auslastung je Bauteil
/// (Bauplan 0.2, Schritt 6; Designreferenz 5.3).
/// </summary>
internal static class Auswertung
{
    /// <summary>Unter dieser Zugkraft (kN) gilt Mauerwerk noch nicht als gerissen (Rechenrauschen).</summary>
    private const double RissSchwelleKN = 0.5;

    public static Statikergebnis Auswerten(Stabwerk w, Freiheitsgrade fg, Bodenneigung boden, double[] loesung,
        Gelenkmatrizen gelenk, Func<int, double>? tragfaktor, double rechenzeitMs)
    {
        var verschiebung = new double[6];
        var lokal = new double[6];
        var kl = new double[6, 6];
        var peq = new double[6];
        var reaktion = new Dictionary<int, double>();
        var abschnitte = new Dictionary<int, List<Abschnitt>>();
        for (int si = 0; si < w.Staebe.Count; si++)
        {
            var s = w.Staebe[si];
            var f = fg.JeStab[si];
            for (int a = 0; a < 6; a++) verschiebung[a] = f[a] >= 0 ? loesung[f[a]] : boden.Vorgabe(a < 3 ? s.K1 : s.K2, a % 3);
            // lokal = T · global
            lokal[0] = s.C * verschiebung[0] + s.S * verschiebung[1];
            lokal[1] = -s.S * verschiebung[0] + s.C * verschiebung[1];
            lokal[2] = verschiebung[2];
            lokal[3] = s.C * verschiebung[3] + s.S * verschiebung[4];
            lokal[4] = -s.S * verschiebung[3] + s.C * verschiebung[4];
            lokal[5] = verschiebung[5];
            Endkraefte(s, lokal, kl, peq, gelenk);
            // Reaktionen an festen Knoten: senkrechte Komponente der Endkraefte in Weltrichtung.
            if (w.Fest[s.K1]) Addiere(reaktion, s.K1, s.S * s.Kraefte[0] + s.C * s.Kraefte[1]);
            if (w.Fest[s.K2]) Addiere(reaktion, s.K2, s.S * s.Kraefte[3] + s.C * s.Kraefte[4]);

            if (s.Kontakt) continue; // Verschraubung, nichts zum Zeichnen oder Auswerten
            if (!abschnitte.TryGetValue(s.Teil.Id, out var liste)) abschnitte[s.Teil.Id] = liste = new List<Abschnitt>();
            liste.Add(new Abschnitt(s.X1, s.Y1, s.C, s.S, s.L, s.E * s.Q.TraegheitM4,
                lokal[0], lokal[1], lokal[2], lokal[3], lokal[4], lokal[5], s.Px, s.Py,
                s.Kraefte[0], s.Kraefte[1], s.Kraefte[2]));
        }

        var auflager = Auflagerknoten(w);
        var teile = new Dictionary<int, TeilErgebnis>(w.Feststehend);
        foreach (var (id, eigene) in w.StaebeJeTeil)
            teile[id] = Werte(w, eigene, abschnitte.GetValueOrDefault(id), tragfaktor?.Invoke(id) ?? 1.0, auflager);

        var bodenkraefte = reaktion
            .Select(kv => new Bodenkraft(w.KnotenOrt[kv.Key], kv.Value))
            .OrderBy(b => b.Ort.X)
            .ToList();

        return new Statikergebnis(null, Array.Empty<int>(), teile, bodenkraefte, abschnitte,
            w.AnzahlKnoten, w.Staebe.Count, rechenzeitMs) { Neigungen = boden.Neigungen };
    }

    private static void Endkraefte(Stab s, double[] lokal, double[,] kl, double[] peq, Gelenkmatrizen gelenk)
    {
        if (s.HatGelenk)
        {
            gelenk.Berechne(s);
            gelenk.Endkraefte(lokal, s.Kraefte); // setzt auch die Drehung am Gelenk
            return;
        }
        Stabmatrizen.LokaleSteifigkeit(s, kl);
        Stabmatrizen.AequivalenteLasten(s, peq, global: false);
        for (int a = 0; a < 6; a++)
        {
            double summe = 0;
            for (int b = 0; b < 6; b++) summe += kl[a, b] * lokal[b];
            s.Kraefte[a] = summe - peq[a];
        }
    }

    private static void Addiere(Dictionary<int, double> tabelle, int schluessel, double wert) =>
        tabelle[schluessel] = tabelle.GetValueOrDefault(schluessel) + wert;

    /// <summary>Auslastung, Kraefte und Durchbiegung eines Bauteils aus seinen Staeben.</summary>
    /// <param name="tragfaktor">Anteil der Tragkraft nach Zustand; die Auslastung steigt entsprechend.</param>
    private static TeilErgebnis Werte(Stabwerk w, List<Stab> eigene, List<Abschnitt>? abschnitte, double tragfaktor,
        HashSet<int> auflager)
    {
        var teil = eigene[0].Teil;
        double auslastung = 0, normal = 0, moment = 0;
        bool riss = false;
        bool felderTeilen = teil.Art is BauteilArt.Decke or BauteilArt.Traeger;
        // Je Feld: groesster Wert im Inneren; je Stuetze dazwischen: der Wert genau ueber der Stuetze.
        var innen = new List<double> { 0 };
        var ueberStuetze = new List<double>();
        var grenzen = new List<double>();
        Span<double> stellen = stackalloc double[6];
        foreach (var s in felderTeilen ? eigene.OrderBy(s => Math.Min(s.X1, s.X1 + s.C * s.L)) : (IEnumerable<Stab>)eigene)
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
            int links = s.C >= 0 ? s.K1 : s.K2, rechts = s.C >= 0 ? s.K2 : s.K1;
            bool stuetzeLinks = felderTeilen && auflager.Contains(links) && w.KnotenOrt[links].X > teil.Start.X;
            bool stuetzeRechts = felderTeilen && auflager.Contains(rechts) && w.KnotenOrt[rechts].X < teil.Ende.X;
            for (int i = 0; i < anzahl; i++)
            {
                double x = stellen[i];
                double nx = -s.Kraefte[0] - s.Px * x; // Zug positiv
                double mx = Math.Abs(-s.Kraefte[2] + s.Kraefte[1] * x + s.Py * x * x / 2);
                if (Math.Abs(nx) > Math.Abs(normal)) normal = nx;
                moment = Math.Max(moment, mx);
                double anteil = Anteil(q, nx, mx, druckTragkraft, ref riss);
                auslastung = Math.Max(auslastung, anteil);
                if (!felderTeilen) continue;
                bool amLinkenEnde = s.C >= 0 ? i == 0 : i == 4;
                bool amRechtenEnde = s.C >= 0 ? i == 4 : i == 0;
                if (amLinkenEnde && stuetzeLinks) ueberStuetze[^1] = Math.Max(ueberStuetze[^1], anteil);
                else if (amRechtenEnde && stuetzeRechts) { /* nach der Schleife */ }
                else innen[^1] = Math.Max(innen[^1], anteil);
            }
            if (stuetzeRechts)
            {
                double xr = s.C >= 0 ? s.L : 0;
                double nr = -s.Kraefte[0] - s.Px * xr;
                double mr = Math.Abs(-s.Kraefte[2] + s.Kraefte[1] * xr + s.Py * xr * xr / 2);
                ueberStuetze.Add(Anteil(q, nr, mr, druckTragkraft, ref riss));
                grenzen.Add(w.KnotenOrt[rechts].XMeter);
                innen.Add(0);
            }
        }
        double faktor = Math.Max(0.01, tragfaktor);
        return new TeilErgebnis(teil.Id, auslastung / faktor, normal, moment, Durchbiegung(abschnitte), riss, false)
        {
            Felder = grenzen.Count == 0 ? Array.Empty<Feld>() : Felder(teil, innen, ueberStuetze, grenzen, faktor),
        };
    }

    /// <summary>
    /// Felder zwischen den Stuetzen. Was genau ueber einer Stuetze wirkt, zaehlt zu dem Nachbarfeld, das im Inneren
    /// staerker belastet ist (es verursacht die Biegung dort) – so bricht das Feld mit der Last, nicht sein Nachbar.
    /// </summary>
    private static List<Feld> Felder(Bauteil teil, List<double> innen, List<double> ueberStuetze, List<double> grenzen, double faktor)
    {
        var wert = innen.ToArray();
        for (int g = 0; g < grenzen.Count; g++)
        {
            int feld = innen[g] >= innen[g + 1] ? g : g + 1;
            wert[feld] = Math.Max(wert[feld], ueberStuetze[g]);
        }
        var felder = new List<Feld>();
        double von = teil.Start.XMeter;
        for (int f = 0; f < wert.Length; f++)
        {
            double bis = f < grenzen.Count ? grenzen[f] : teil.Ende.XMeter;
            felder.Add(new Feld(von, bis, wert[f] / faktor));
            von = bis;
        }
        return felder;
    }

    /// <summary>Knoten, auf denen etwas Senkrechtes von unten aufsteht (Stuetze, Wand): dort endet ein Feld.</summary>
    private static HashSet<int> Auflagerknoten(Stabwerk w)
    {
        var knoten = new HashSet<int>();
        foreach (var s in w.Staebe)
        {
            if (s.Kontakt || !s.Teil.IstSenkrecht) continue;
            knoten.Add(w.KnotenOrt[s.K1].Y > w.KnotenOrt[s.K2].Y ? s.K1 : s.K2);
        }
        return knoten;
    }

    /// <summary>Anteil der Tragkraft an einer Stelle: Normalkraft plus Biegung; Mauerwerk reisst statt Zug zu tragen.</summary>
    private static double Anteil(Querschnitt q, double nx, double mx, double druckTragkraft, ref bool riss)
    {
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
        return anteilN + anteilM;
    }

    /// <summary>Groesste Abweichung von der Sehne zwischen den Enden des Bauteils.</summary>
    private static double Durchbiegung(List<Abschnitt>? abschnitte)
    {
        if (abschnitte is not { Count: > 0 }) return 0;
        double durchbiegung = 0;
        var (_, v0) = abschnitte[0].Verschiebung(0);
        var (_, vn) = abschnitte[^1].Verschiebung(abschnitte[^1].L);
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
        return durchbiegung;
    }
}
