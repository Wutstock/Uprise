namespace Uprise.Core;

/// <summary>
/// Stufe 0.1 (F1, Norman 08.12.2026): Steht ein Bauteil, oder haengt es in der Luft?
/// Ein Bauteil steht, wenn es die Bodenlinie beruehrt oder ueber andere Bauteile mit ihr verbunden ist.
/// Gewicht, Spannweite und Material spielen noch keine Rolle; das ist Vorstufe, nicht Statik (die kommt in 0.2).
/// </summary>
public static class Verbindungspruefung
{
    /// <summary>IDs aller Bauteile, die in der Luft haengen.</summary>
    public static IReadOnlySet<int> HaengendeBauteile(IEnumerable<Bauteil> bauteile)
    {
        var liste = bauteile.ToList();
        var stehend = new HashSet<int>();
        var offen = new Queue<Bauteil>();
        foreach (var b in liste.Where(BeruehrtBoden))
        {
            stehend.Add(b.Id);
            offen.Enqueue(b);
        }
        while (offen.Count > 0)
        {
            var aktuell = offen.Dequeue();
            foreach (var anderes in liste)
            {
                if (stehend.Contains(anderes.Id) || !Beruehren(aktuell, anderes)) continue;
                stehend.Add(anderes.Id);
                offen.Enqueue(anderes);
            }
        }
        return liste.Where(b => !stehend.Contains(b.Id)).Select(b => b.Id).ToHashSet();
    }

    public static bool BeruehrtBoden(Bauteil b) => b.Start.Y == 0;

    /// <summary>Zwei Bauteile sind verbunden, wenn sie sich beruehren oder kreuzen.</summary>
    public static bool Beruehren(Bauteil a, Bauteil b)
    {
        if (a.IstSenkrecht == b.IstSenkrecht)
        {
            return a.IstSenkrecht
                ? a.Start.X == b.Start.X && a.Start.Y <= b.Ende.Y && b.Start.Y <= a.Ende.Y
                : a.Start.Y == b.Start.Y && a.Start.X <= b.Ende.X && b.Start.X <= a.Ende.X;
        }
        var (senkrecht, waagerecht) = a.IstSenkrecht ? (a, b) : (b, a);
        return senkrecht.Start.X >= waagerecht.Start.X && senkrecht.Start.X <= waagerecht.Ende.X
            && waagerecht.Start.Y >= senkrecht.Start.Y && waagerecht.Start.Y <= senkrecht.Ende.Y;
    }
}
