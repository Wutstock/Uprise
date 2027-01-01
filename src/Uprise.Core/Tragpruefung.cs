using static Uprise.Core.Texte.Sprache;
namespace Uprise.Core;

/// <summary>
/// Auflager-Regel (Norman 08.12.2026: „es darf nicht passieren, dass Balken, Träger etc. frei in der Luft hängen“).
/// Sagt nur, ob jedes Teil richtig aufliegt; wie gut es haelt, rechnet die Statik (Stufe 0.2).
/// <list type="bullet">
/// <item>Stuetze und Wand stehen mit ihrem <b>unteren Ende</b> auf dem Boden oder auf einem stehenden Traeger bzw. einer Decke.</item>
/// <item>Traeger und Decke liegen auf dem Boden oder auf <b>mindestens zwei</b> stehenden Stuetzen/Waenden, die unter ihnen
///   enden oder durch sie hindurchlaufen. Ein Ueberstand ueber das aeusserste Auflager ist bis <see cref="KragarmMeter"/> immer erlaubt;
///   laenger nur, wenn die Statik ihn haelt (F2, Norman 08.12.2026; geprueft in <see cref="Bauwerk.Pruefe"/>).</item>
/// <item>Eine Decke traegt auch, wenn stehende Traeger bis 0,5 m darunter sie auf ganzer Laenge tragen; ein Traeger auch, wenn er
///   an einen stehenden Traeger derselben Linie angeschraubt ist (Ueberstand, Bauplan Bauformen Teil A, R47-1). Ob das haelt, rechnet die Statik.</item>
/// </list>
/// Nur Kreuzen ohne Auflager (z. B. eine Stuetze, die unten auf nichts steht) traegt nicht.
/// </summary>
public static class Tragpruefung
{
    /// <summary>Bis zu diesem Ueberstand wird nicht nachgerechnet (F4); darueber entscheidet die Statik (F2, Bauplan 0.2).</summary>
    public const double KragarmMeter = 1.0;

    public static int KragarmViertel => (int)Math.Round(KragarmMeter * Punkt.ViertelJeMeter);

    /// <summary>Kürzere Stützen und Wände sind fast immer verklickt (Norman 30.12.2026: „Stützen, die nur ein paar Pixel hoch sind“).</summary>
    public const int MindesthoeheMeter = 1;

    /// <summary>Senkrechtes Teil unter der Mindesthöhe, das nicht genau zwischen zwei waagerechten Teilen klemmt.</summary>
    public static bool ZuKurz(Bauteil b, IReadOnlyList<Bauteil> liste) =>
        b.IstSenkrecht && b.LaengeViertel < MindesthoeheMeter * Punkt.ViertelJeMeter
        && !(liste.Any(h => h.IstWaagerecht && h.Enthaelt(b.Start)) && liste.Any(h => h.IstWaagerecht && h.Enthaelt(b.Ende)));

    /// <summary>IDs aller Bauteile, die nicht richtig aufliegen.</summary>
    public static IReadOnlySet<int> HaengendeBauteile(IEnumerable<Bauteil> bauteile)
    {
        var liste = bauteile.ToList();
        var stehend = StehendeBauteile(liste);
        return liste.Where(b => !stehend.Contains(b.Id)).Select(b => b.Id).ToHashSet();
    }

    /// <summary>
    /// Stehende Teile, vom Boden nach oben ermittelt. Ein senkrechtes Teil haengt nur von waagerechten Teilen auf seiner
    /// Fusshoehe ab, ein waagerechtes nur von senkrechten, die tiefer beginnen. Darum reicht ein Durchgang nach Hoehe:
    /// je Hoehe erst die waagerechten, dann die senkrechten Teile.
    /// </summary>
    public static HashSet<int> StehendeBauteile(IReadOnlyList<Bauteil> liste)
    {
        var stehend = new HashSet<int>();
        // Stehende senkrechte Teile je X, und stehende waagerechte je Hoehe (fuer schnelle Suche).
        var senkrechtJeX = new SortedDictionary<int, List<Bauteil>>();
        var waagerechtJeY = new Dictionary<int, List<Bauteil>>();
        var ordnung = liste.Where(b => !b.IstWindverband).ToArray();
        var hoehen = new int[ordnung.Length];
        for (int i = 0; i < ordnung.Length; i++) hoehen[i] = ordnung[i].Start.Y * 2 + (ordnung[i].IstSenkrecht ? 1 : 0);
        Array.Sort(hoehen, ordnung); // je Hoehe erst waagerecht (gerade), dann senkrecht (ungerade)
        var ohneAuflager = new List<Bauteil>(); // Traeger dieser Hoehe, die vielleicht an einem anderen haengen
        for (int i = 0; i < ordnung.Length; i++)
        {
            if (i > 0 && hoehen[i] != hoehen[i - 1]) TraegerAnschliessen(ohneAuflager, waagerechtJeY, stehend);
            var b = ordnung[i];
            int y = b.Start.Y;
            if (!b.IstSenkrecht)
            {
                if (y != 0 && ZaehleAuflager(b, senkrechtJeX, 2) < 2 && !AufTraegern(b, d => waagerechtJeY.GetValueOrDefault(y - d)))
                {
                    if (b.Art == BauteilArt.Traeger) ohneAuflager.Add(b);
                    continue;
                }
                stehend.Add(b.Id);
                if (!waagerechtJeY.TryGetValue(y, out var l)) waagerechtJeY[y] = l = new List<Bauteil>();
                l.Add(b);
            }
            else
            {
                if (y != 0 && !(waagerechtJeY.TryGetValue(y, out var l) && l.Exists(h => h.Enthaelt(b.Start)))) continue;
                stehend.Add(b.Id);
                if (!senkrechtJeX.TryGetValue(b.Start.X, out var s)) senkrechtJeX[b.Start.X] = s = new List<Bauteil>();
                s.Add(b);
            }
        }
        TraegerAnschliessen(ohneAuflager, waagerechtJeY, stehend);
        // Windverbände tragen nichts, sie hängen nur an ihren zwei Stützen: ganz zum Schluss.
        foreach (var v in liste)
            if (v.IstWindverband && Gehalten(v, v.Start.X) && Gehalten(v, v.Ende.X)) stehend.Add(v.Id);

        bool Gehalten(Bauteil v, int x) => senkrechtJeX.TryGetValue(x, out var s) && HaeltWindverband(v, x, s);
        return stehend;
    }

    /// <summary>Läuft an der Stelle eins der senkrechten Teile über die ganze Höhe des Windverbands?</summary>
    private static bool HaeltWindverband(Bauteil v, int x, IEnumerable<Bauteil> senkrechte) =>
        senkrechte.Any(s => s.IstSenkrecht && s.Start.X == x && s.Start.Y <= v.Start.Y && s.Ende.Y >= v.Ende.Y);

    private static int ZaehleAuflager(Bauteil h, SortedDictionary<int, List<Bauteil>> senkrechtJeX, int genug)
    {
        int anzahl = 0;
        foreach (var (x, liste) in senkrechtJeX)
        {
            if (x < h.Start.X) continue;
            if (x > h.Ende.X) break;
            // Die Liste ist nach Fusshoehe sortiert (Durchgang von unten nach oben) und Teile ueberlappen nicht:
            // nur das letzte Teil, das unterhalb beginnt, kann bis zum Traeger reichen.
            int lo = 0, hi = liste.Count - 1, treffer = -1;
            while (lo <= hi)
            {
                int mitte = (lo + hi) / 2;
                if (liste[mitte].Start.Y < h.Start.Y) { treffer = mitte; lo = mitte + 1; }
                else hi = mitte - 1;
            }
            if (treffer >= 0 && liste[treffer].Ende.Y >= h.Start.Y && ++anzahl >= genug) return anzahl;
        }
        return anzahl;
    }

    /// <summary>Steht das Teil auf den bereits stehenden Teilen? Grund in Alltagssprache, wenn nicht.</summary>
    public static bool Steht(Bauteil b, IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend, out string? grund)
    {
        grund = null;
        if (b.IstWindverband)
        {
            var senkrechte = liste.Where(s => stehend.Contains(s.Id)).ToList();
            if (HaeltWindverband(b, b.Start.X, senkrechte) && HaeltWindverband(b, b.Ende.X, senkrechte)) return true;
            grund = T("Ein Windverband braucht links und rechts eine Stütze oder Wand über die ganze Höhe.");
            return false;
        }
        if (b.Start.Y == 0) return true; // auf dem Boden
        if (b.IstSenkrecht)
        {
            bool aufgelegt = liste.Any(h => h.IstWaagerecht && stehend.Contains(h.Id) && h.Enthaelt(b.Start));
            if (!aufgelegt) grund = T("Die {0} braucht unten den Boden oder einen Träger bzw. eine Decke.", Bauteil.ArtName(b.Art));
            return aufgelegt;
        }

        var auflager = Auflager(b, liste, stehend);
        if (auflager.Count < 2 && !AufTraegern(b, d => liste.Where(t => t.Start.Y == b.Start.Y - d && stehend.Contains(t.Id)))
            && !liste.Any(t => stehend.Contains(t.Id) && Angeschraubt(b, t)))
        {
            grund = auflager.Count == 1
                ? T("{0} muss auf mindestens zwei Stützen oder Wänden liegen (bisher nur auf einer).", ArtMitArtikel(b.Art))
                : T("{0} muss auf mindestens zwei Stützen oder Wänden liegen.", ArtMitArtikel(b.Art));
            return false;
        }
        return true;
    }

    /// <summary>Tragen stehende Traeger bis 0,5 m unter der Decke sie auf ganzer Laenge (Bauplan Bauformen, Teil A)?</summary>
    /// <param name="stehendeDarunter">Stehende waagerechte Teile so viele Viertelmeter unter der Decke.</param>
    private static bool AufTraegern(Bauteil decke, Func<int, IEnumerable<Bauteil>?> stehendeDarunter)
    {
        if (decke.Art != BauteilArt.Decke) return false;
        for (int d = 1; d <= Deckenanschluss.DickeViertel; d++)
        {
            int bis = decke.Start.X;
            foreach (var t in (stehendeDarunter(d) ?? Array.Empty<Bauteil>()).Where(t => t.Art == BauteilArt.Traeger).OrderBy(t => t.Start.X))
                if (t.Start.X <= bis) bis = Math.Max(bis, t.Ende.X);
            if (bis >= decke.Ende.X) return true;
        }
        return false;
    }

    /// <summary>Zwei Traeger derselben Linie, die Ende an Ende liegen, sind verschraubt und wirken als einer.</summary>
    private static bool Angeschraubt(Bauteil a, Bauteil b) =>
        a.Art == BauteilArt.Traeger && b.Art == BauteilArt.Traeger && a.Id != b.Id && a.Start.Y == b.Start.Y
        && (a.Ende.X == b.Start.X || a.Start.X == b.Ende.X);

    /// <summary>Traeger ohne eigene zwei Auflager, die an einem stehenden haengen (auch ueber mehrere Stuecke), stehen mit.</summary>
    private static void TraegerAnschliessen(List<Bauteil> offen, Dictionary<int, List<Bauteil>> waagerechtJeY, HashSet<int> stehend)
    {
        while (offen.Find(t => waagerechtJeY.TryGetValue(t.Start.Y, out var l) && l.Exists(s => Angeschraubt(t, s))) is { } dran)
        {
            offen.Remove(dran);
            stehend.Add(dran.Id);
            waagerechtJeY[dran.Start.Y].Add(dran);
        }
        offen.Clear();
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

    /// <summary>Groesster Ueberstand (Viertelmeter) eines waagerechten Teils ueber sein aeusserstes Auflager.</summary>
    public static int UeberstandViertel(Bauteil h, IReadOnlyList<Bauteil> liste, IReadOnlySet<int> stehend)
    {
        if (!h.IstWaagerecht || h.Start.Y == 0) return 0;
        var auflager = Auflager(h, liste, stehend);
        if (auflager.Count == 0) return h.LaengeViertel;
        return Math.Max(auflager.Min() - h.Start.X, h.Ende.X - auflager.Max());
    }

    /// <summary>Bauteile, die nur noch wegen dieses Teils stehen (fuer den Abriss).</summary>
    public static IReadOnlyList<Bauteil> GetragenVon(int id, IReadOnlyList<Bauteil> liste)
    {
        var vorher = StehendeBauteile(liste);
        var ohne = liste.Where(b => b.Id != id).ToList();
        var nachher = StehendeBauteile(ohne);
        return ohne.Where(b => vorher.Contains(b.Id) && !nachher.Contains(b.Id)).ToList();
    }

    private static string ArtMitArtikel(BauteilArt art) => art == BauteilArt.Decke ? T("Die Decke") : T("Der Träger");
}
