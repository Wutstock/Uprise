namespace Uprise.Core;

/// <summary>
/// Auflager-Regel (Norman 08.12.2026: „es darf nicht passieren, dass Balken, Träger etc. frei in der Luft hängen“).
/// Noch keine Kraefte (die kommen in Stufe 0.2), nur: liegt jedes Teil richtig auf?
/// <list type="bullet">
/// <item>Stuetze und Wand stehen mit ihrem <b>unteren Ende</b> auf dem Boden oder auf einem stehenden Traeger bzw. einer Decke.</item>
/// <item>Traeger und Decke liegen auf dem Boden oder auf <b>mindestens zwei</b> stehenden Stuetzen/Waenden, die unter ihnen
///   enden oder durch sie hindurchlaufen. Ueber das aeusserste Auflager darf ein Ende hoechstens <see cref="KragarmMeter"/> hinausragen.</item>
/// </list>
/// Nur Kreuzen ohne Auflager (z. B. eine Stuetze, die unten auf nichts steht) traegt nicht.
/// </summary>
public static class Tragpruefung
{
    /// <summary>Wie weit ein Traeger/eine Decke ueber das letzte Auflager hinausragen darf (Vorschlag, Frage F4).</summary>
    public const double KragarmMeter = 1.0;

    public static int KragarmViertel => (int)Math.Round(KragarmMeter * Punkt.ViertelJeMeter);

    /// <summary>IDs aller Bauteile, die nicht richtig aufliegen.</summary>
    public static IReadOnlySet<int> HaengendeBauteile(IEnumerable<Bauteil> bauteile)
    {
        var liste = bauteile.ToList();
        var stehend = StehendeBauteile(liste);
        return liste.Where(b => !stehend.Contains(b.Id)).Select(b => b.Id).ToHashSet();
    }

    /// <summary>Stehende Teile, schrittweise vom Boden nach oben ermittelt.</summary>
    public static HashSet<int> StehendeBauteile(IReadOnlyList<Bauteil> liste)
    {
        var stehend = new HashSet<int>();
        bool geaendert = true;
        while (geaendert)
        {
            geaendert = false;
            foreach (var b in liste)
            {
                if (stehend.Contains(b.Id) || !Steht(b, liste, stehend, out _)) continue;
                stehend.Add(b.Id);
                geaendert = true;
            }
        }
        return stehend;
    }

    /// <summary>Steht das Teil auf den bereits stehenden Teilen? Grund in Alltagssprache, wenn nicht.</summary>
    public static bool Steht(Bauteil b, IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend, out string? grund)
    {
        grund = null;
        if (b.Start.Y == 0) return true; // auf dem Boden
        if (b.IstSenkrecht)
        {
            bool aufgelegt = liste.Any(h => !h.IstSenkrecht && stehend.Contains(h.Id) && h.Enthaelt(b.Start));
            if (!aufgelegt) grund = $"Die {Bauteil.ArtName(b.Art)} braucht unten den Boden oder einen Träger bzw. eine Decke.";
            return aufgelegt;
        }

        var auflager = Auflager(b, liste, stehend);
        if (auflager.Count < 2)
        {
            grund = $"{ArtMitArtikel(b.Art)} muss auf mindestens zwei Stützen oder Wänden liegen"
                + (auflager.Count == 1 ? " (bisher nur auf einer)." : ".");
            return false;
        }
        int links = auflager.Min() - b.Start.X;
        int rechts = b.Ende.X - auflager.Max();
        if (links > KragarmViertel || rechts > KragarmViertel)
        {
            grund = $"{ArtMitArtikel(b.Art)} ragt mehr als {KragarmMeter:0.#} m über die letzte Stütze hinaus.";
            return false;
        }
        return true;
    }

    /// <summary>X-Positionen (Viertelmeter) der stehenden senkrechten Teile, auf denen ein waagerechtes Teil aufliegt.</summary>
    public static SortedSet<int> Auflager(Bauteil h, IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend)
    {
        var xs = new SortedSet<int>();
        foreach (var v in liste)
        {
            if (!v.IstSenkrecht || !stehend.Contains(v.Id)) continue;
            // Traegt nur, was unter dem Traeger ankommt: Ende oben am Traeger oder durchlaufend (unten tiefer).
            bool imBereich = v.Start.X >= h.Start.X && v.Start.X <= h.Ende.X;
            bool reichtHin = v.Start.Y < h.Start.Y && v.Ende.Y >= h.Start.Y;
            if (imBereich && reichtHin) xs.Add(v.Start.X);
        }
        return xs;
    }

    /// <summary>Bauteile, die nur noch wegen dieses Teils stehen (fuer den Abriss).</summary>
    public static IReadOnlyList<Bauteil> GetragenVon(int id, IReadOnlyList<Bauteil> liste)
    {
        var vorher = StehendeBauteile(liste);
        var ohne = liste.Where(b => b.Id != id).ToList();
        var nachher = StehendeBauteile(ohne);
        return ohne.Where(b => vorher.Contains(b.Id) && !nachher.Contains(b.Id)).ToList();
    }

    private static string ArtMitArtikel(BauteilArt art) => art == BauteilArt.Decke ? "Die Decke" : "Der Träger";
}
