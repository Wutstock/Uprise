namespace Uprise.Core.Statik;

/// <summary>
/// Nummerierung der Unbekannten: 3 je freiem Knoten (waagerecht, senkrecht, Drehung), feste Knoten bekommen keine.
/// Reihenfolge nach Reverse Cuthill-McKee, damit die Skyline-Matrix schmal bleibt (Leistungsziel Bauplan 0.2).
/// </summary>
internal sealed class Freiheitsgrade
{
    private readonly int[] _nummer;

    /// <summary>Freie Knoten in Rechenreihenfolge.</summary>
    public List<int> Reihenfolge { get; }

    public int Anzahl => Reihenfolge.Count * 3;

    /// <summary>Je Freiheitsgrad die erste Zeile, die in seiner Spalte belegt ist (Skyline-Profil).</summary>
    public int[] Erste { get; }

    /// <summary>Je Stab die 6 Freiheitsgrade seiner beiden Enden; −1 = fester Knoten.</summary>
    public int[][] JeStab { get; }

    private Freiheitsgrade(Stabwerk w)
    {
        int n = w.AnzahlKnoten;
        var nachbarn = new List<int>[n];
        for (int k = 0; k < n; k++) nachbarn[k] = new List<int>();
        foreach (var s in w.Staebe)
        {
            nachbarn[s.K1].Add(s.K2);
            nachbarn[s.K2].Add(s.K1);
        }
        Reihenfolge = ReverseCuthillMcKee(nachbarn, w.Fest);
        _nummer = new int[n];
        Array.Fill(_nummer, -1);
        for (int i = 0; i < Reihenfolge.Count; i++) _nummer[Reihenfolge[i]] = i;

        Erste = new int[Anzahl];
        for (int j = 0; j < Erste.Length; j++) Erste[j] = j;
        JeStab = new int[w.Staebe.Count][];
        for (int si = 0; si < w.Staebe.Count; si++)
        {
            var s = w.Staebe[si];
            var f = new[] { Fg(s.K1, 0), Fg(s.K1, 1), Fg(s.K1, 2), Fg(s.K2, 0), Fg(s.K2, 1), Fg(s.K2, 2) };
            JeStab[si] = f;
            int min = int.MaxValue;
            foreach (int d in f) if (d >= 0) min = Math.Min(min, d);
            foreach (int d in f) if (d >= 0) Erste[d] = Math.Min(Erste[d], min);
        }
    }

    public static Freiheitsgrade Nummerieren(Stabwerk w) => new(w);

    /// <summary>Freiheitsgrad eines Knotens in Richtung 0, 1 oder 2; −1 bei festem Knoten.</summary>
    public int Fg(int knoten, int richtung) => _nummer[knoten] < 0 ? -1 : _nummer[knoten] * 3 + richtung;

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
