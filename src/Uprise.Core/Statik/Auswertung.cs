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

            if (!abschnitte.TryGetValue(s.Teil.Id, out var liste)) abschnitte[s.Teil.Id] = liste = new List<Abschnitt>();
            liste.Add(new Abschnitt(s.X1, s.Y1, s.C, s.S, s.L, s.E * s.Q.TraegheitM4,
                lokal[0], lokal[1], lokal[2], lokal[3], lokal[4], lokal[5], s.Px, s.Py,
                s.Kraefte[0], s.Kraefte[1], s.Kraefte[2]));
        }

        var teile = new Dictionary<int, TeilErgebnis>(w.Feststehend);
        foreach (var (id, eigene) in w.StaebeJeTeil)
            teile[id] = Werte(eigene, abschnitte.GetValueOrDefault(id), tragfaktor?.Invoke(id) ?? 1.0);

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
    private static TeilErgebnis Werte(List<Stab> eigene, List<Abschnitt>? abschnitte, double tragfaktor)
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
                auslastung = Math.Max(auslastung, Anteil(q, nx, mx, druckTragkraft, ref riss));
            }
        }
        return new TeilErgebnis(teil.Id, auslastung / Math.Max(0.01, tragfaktor), normal, moment, Durchbiegung(abschnitte), riss, false);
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
