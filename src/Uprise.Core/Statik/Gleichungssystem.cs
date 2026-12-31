namespace Uprise.Core.Statik;

/// <summary>Setzt K·u = F aus allen Staeben, Testlasten und vorgegebenen Fussverschiebungen zusammen (Bauplan 0.2, Schritt 4).</summary>
internal static class Gleichungssystem
{
    public static (Skyline Matrix, double[] Rechts) Aufstellen(Stabwerk w, Freiheitsgrade fg, Bodenneigung boden, Gelenkmatrizen gelenk)
    {
        var matrix = new Skyline(fg.Erste);
        var rechts = new double[fg.Anzahl];
        var kg = new double[6, 6];
        var peq = new double[6];
        for (int si = 0; si < w.Staebe.Count; si++)
        {
            var s = w.Staebe[si];
            if (s.HatGelenk)
            {
                gelenk.Berechne(s);
                gelenk.Global(s, kg, peq);
            }
            else
            {
                Stabmatrizen.GlobaleSteifigkeit(s, kg);
                Stabmatrizen.AequivalenteLasten(s, peq, global: true);
            }
            var f = fg.JeStab[si];
            bool vorgegeben = !boden.OhneVorgabe && (boden.HatVorgabe(s.K1) || boden.HatVorgabe(s.K2));
            for (int a = 0; a < 6; a++)
            {
                if (f[a] < 0) continue;
                rechts[f[a]] += peq[a];
                for (int b = a; b < 6; b++)
                    if (f[b] >= 0) matrix.Addiere(f[a], f[b], kg[a, b]);
                if (!vorgegeben) continue;
                // Vorgegebene Verschiebung eines festen Knotens als Ersatzlast: −K_fs · u_s.
                for (int b = 0; b < 6; b++)
                    if (f[b] < 0) rechts[f[a]] -= kg[a, b] * boden.Vorgabe(b < 3 ? s.K1 : s.K2, b % 3);
            }
        }
        foreach (var (ort, kn) in w.Lastpunkte)
        {
            int k = w.Knoten[ort];
            double theta = boden.NeigungAm(k);
            int dx = fg.Fg(k, 0), dy = fg.Fg(k, 1);
            if (dx >= 0) rechts[dx] -= kn * Math.Sin(theta);
            if (dy >= 0) rechts[dy] -= kn * Math.Cos(theta);
        }
        foreach (var (ort, kn) in w.Windpunkte)
        {
            int k = w.Knoten[ort];
            double theta = boden.NeigungAm(k);
            int dx = fg.Fg(k, 0), dy = fg.Fg(k, 1);
            if (dx >= 0) rechts[dx] += kn * Math.Cos(theta);
            if (dy >= 0) rechts[dy] -= kn * Math.Sin(theta);
        }
        return (matrix, rechts);
    }
}
