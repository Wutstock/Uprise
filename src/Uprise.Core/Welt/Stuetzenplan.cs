using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>
/// Wo die Stuetzen eines neuen Raums stehen (UI-Konzept 3.3, „Stuetzen ziehen · + Stuetze“; Bauplan 0.4, 7.3 Punkt 3).
/// Standard: an beiden Ecken. Positionen in ganzen Metern innerhalb des Raums, mindestens zwei, keine doppelt.
/// Unveraenderlich: jede Aenderung liefert einen neuen Plan.
/// </summary>
public sealed class Stuetzenplan
{
    public const int MindestensStuetzen = 2;

    public int VonM { get; }
    public int BisM { get; }
    public IReadOnlyList<int> Positionen { get; }

    private Stuetzenplan(int vonM, int bisM, IEnumerable<int> positionen)
    {
        VonM = vonM;
        BisM = bisM;
        Positionen = positionen.Select(x => Math.Clamp(x, vonM, bisM)).Distinct().OrderBy(x => x).ToList();
    }

    public static Stuetzenplan Standard(int vonM, int bisM) => new(vonM, bisM, new[] { vonM, bisM });

    /// <summary>Plan mit diesen Positionen; was ausserhalb liegt, rueckt an den Rand, Doppelte fallen weg.</summary>
    public static Stuetzenplan Mit(int vonM, int bisM, IEnumerable<int> positionen) => new(vonM, bisM, positionen);

    public bool IstStandard => Positionen.SequenceEqual(new[] { VonM, BisM });

    /// <summary>Warum dieser Plan nicht geht (zu wenige Stuetzen), sonst null.</summary>
    public string? Grund => Positionen.Count < MindestensStuetzen ? T("Ein Raum braucht mindestens 2 Stützen.") : null;

    /// <summary>Neue Stuetze in die Mitte der groessten Luecke; null, wenn keine Luecke 2 m oder breiter ist.</summary>
    public Stuetzenplan? Dazu()
    {
        var luecken = Positionen.Zip(Positionen.Skip(1), (a, b) => (A: a, B: b)).Where(l => l.B - l.A >= 2).ToList();
        if (luecken.Count == 0) return null;
        var groesste = luecken.OrderByDescending(l => l.B - l.A).ThenBy(l => l.A).First();
        return new Stuetzenplan(VonM, BisM, Positionen.Append((groesste.A + groesste.B) / 2));
    }

    /// <summary>Stuetze Nummer <paramref name="index"/> um <paramref name="meter"/> verschieben; null, wenn sie dann den Raum
    /// verliesse oder auf einer anderen stuende.</summary>
    public Stuetzenplan? Verschieben(int index, int meter)
    {
        if (index < 0 || index >= Positionen.Count) return null;
        int ziel = Positionen[index] + meter;
        if (ziel < VonM || ziel > BisM || Positionen.Where((_, i) => i != index).Contains(ziel)) return null;
        return new Stuetzenplan(VonM, BisM, Positionen.Select((x, i) => i == index ? ziel : x));
    }

    /// <summary>Stuetze wegnehmen; null, wenn dann zu wenige blieben.</summary>
    public Stuetzenplan? Entfernen(int index) =>
        index < 0 || index >= Positionen.Count || Positionen.Count <= MindestensStuetzen ? null
            : new Stuetzenplan(VonM, BisM, Positionen.Where((_, i) => i != index));
}
