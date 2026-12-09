namespace Uprise.Core.Gaeste;

/// <summary>
/// Wiederholbarer Zufall fuer die Gaeste: aus Startzahl, Tag und Nummer entsteht immer dieselbe Folge. So ergibt ein geladener
/// Spielstand dieselben Gaeste, ohne dass ein Zufallszustand gespeichert werden muss.
/// </summary>
public static class Zufall
{
    public static Random Fuer(int startzahl, int tag, int nummer = 0) => new(Mischen(startzahl, tag, nummer));

    /// <summary>Poisson-verteilte Anzahl mit Mittelwert <paramref name="mittel"/> (fuer Interessenten je Bus).</summary>
    public static int Poisson(Random r, double mittel)
    {
        if (mittel <= 0) return 0;
        double grenze = Math.Exp(-mittel), p = 1;
        int k = 0;
        do { k++; p *= r.NextDouble(); } while (p > grenze);
        return k - 1;
    }

    // Feste Mischung (nicht HashCode.Combine, das je Programmstart anders gesaet ist).
    private static int Mischen(int a, int b, int c)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (int x in new[] { a, b, c }) { h ^= (uint)x; h *= 16777619; h ^= h >> 13; }
            return (int)(h & 0x7fffffff);
        }
    }
}
