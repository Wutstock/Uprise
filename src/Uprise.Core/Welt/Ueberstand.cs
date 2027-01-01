namespace Uprise.Core.Welt;

/// <summary>
/// Wie weit ein Raum über das Haus hinausragt und wo der Kragträger darunter liegen muss (Paket Bauformen, Teil B, R47-1).
/// „Fest“ ist eine Stütze, deren Last ohne Umweg über den Überstand zum Boden kommt: Sie steht am Boden oder zwischen den
/// festen Stützen des Stockwerks darunter. Alles in Viertelmetern.
/// </summary>
public sealed class Ueberstand
{
    /// <summary>So weit reicht der Kragträger mindestens ins Haus zurück, wenn das Haus breit genug ist (3 m).</summary>
    public const int RueckhaltViertel = 3 * Punkt.ViertelJeMeter;

    private readonly IReadOnlyList<Bauteil> _liste;
    private readonly IReadOnlySet<int> _stehend;
    private readonly Dictionary<int, bool> _fest = new();

    private Ueberstand(IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend)
    {
        _liste = liste;
        _stehend = stehend;
    }

    /// <summary>So weit ragt der Raum links und rechts über die äußerste feste Stütze (0 = gar nicht).</summary>
    public int Links { get; private set; }
    public int Rechts { get; private set; }

    public int Weite => Math.Max(Links, Rechts);

    /// <summary>Strecken, auf denen ein Träger liegen soll: vom Ende des Überstands zurück ins Haus bis zur nächsten festen
    /// Stütze, die mindestens 3 m hinter der Kante steht (mehr bringt fast nichts, gemessen 31.12.2026). Leer, wenn es keine zwei festen Stützen gibt.</summary>
    public IReadOnlyList<(int Von, int Bis)> Traegerstrecken { get; private set; } = Array.Empty<(int, int)>();

    /// <param name="von">Linkes Ende des Raums (Viertelmeter).</param>
    /// <param name="y">Höhe der Decke, auf der er steht oder die ihn abdeckt (schon mit in der Liste).</param>
    public static Ueberstand Messen(int von, int bis, int y, IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend)
    {
        var u = new Ueberstand(liste, stehend);
        var feste = u.FesteStuetzen(von, bis, y);
        if (feste.Count == 0) return u;
        u.Links = Math.Max(0, feste[0] - von);
        u.Rechts = Math.Max(0, bis - feste[^1]);
        if (feste.Count < 2) return u;
        var strecken = new List<(int Von, int Bis)>();
        if (u.Links > 0) strecken.Add((von, feste.Skip(1).FirstOrDefault(x => x - feste[0] >= RueckhaltViertel, feste[^1])));
        if (u.Rechts > 0) strecken.Add((feste.SkipLast(1).LastOrDefault(x => feste[^1] - x >= RueckhaltViertel, feste[0]), bis));
        if (strecken.Count == 2 && strecken[1].Von <= strecken[0].Bis) strecken = new() { (von, bis) };
        u.Traegerstrecken = strecken;
        return u;
    }

    /// <summary>Was von den Strecken noch nicht durch Träger auf dieser Höhe belegt ist.</summary>
    public static IEnumerable<(int Von, int Bis)> Luecken((int Von, int Bis) strecke, int y, IEnumerable<Bauteil> liste)
    {
        int pos = strecke.Von;
        foreach (var t in liste.Where(t => t.Art == BauteilArt.Traeger && t.Start.Y == y && t.Ende.X > strecke.Von && t.Start.X < strecke.Bis)
                     .OrderBy(t => t.Start.X))
        {
            if (t.Start.X > pos) yield return (pos, t.Start.X);
            pos = Math.Max(pos, t.Ende.X);
        }
        if (pos < strecke.Bis) yield return (pos, strecke.Bis);
    }

    private List<int> FesteStuetzen(int von, int bis, int y)
    {
        var (a, e) = Deckenlinie(von, bis, y);
        return _liste.Where(v => v.IstSenkrecht && !v.IstFundament && v.Start.X >= a && v.Start.X <= e && v.Start.Y < y && v.Ende.Y >= y
                && _stehend.Contains(v.Id) && Fest(v))
            .Select(v => v.Start.X).Distinct().OrderBy(x => x).ToList();
    }

    private bool Fest(Bauteil v)
    {
        if (v.Start.Y <= 0) return true;
        if (_fest.TryGetValue(v.Id, out bool schon)) return schon;
        var unten = FesteStuetzen(v.Start.X, v.Start.X, v.Start.Y);
        return _fest[v.Id] = unten.Count > 0 && v.Start.X >= unten[0] && v.Start.X <= unten[^1];
    }

    /// <summary>Zusammenhängende Decken (und Träger) auf dieser Höhe um die Strecke herum.</summary>
    private (int A, int E) Deckenlinie(int von, int bis, int y)
    {
        var decken = _liste.Where(d => d.IstWaagerecht && d.Start.Y == y && _stehend.Contains(d.Id)).OrderBy(d => d.Start.X).ToList();
        for (bool weiter = true; weiter;)
        {
            weiter = false;
            foreach (var d in decken)
                if (d.Start.X <= bis && d.Ende.X >= von && (d.Start.X < von || d.Ende.X > bis))
                {
                    von = Math.Min(von, d.Start.X);
                    bis = Math.Max(bis, d.Ende.X);
                    weiter = true;
                }
        }
        return (von, bis);
    }
}
