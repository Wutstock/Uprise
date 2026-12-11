using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Komfort;

/// <summary>Lärm, der in einem Zimmer ankommt: Stärke (nachts schon doppelt) und woher er kommt.</summary>
public sealed record Laerm(double Wert, string? Quelle)
{
    public double Ruhe => Math.Clamp(100 - Wert, 0, 100);

    /// <summary>Grob in drei Stufen (Norman F3, 11.12.2026): ruhig ab 70, mittel ab 40, darunter laut.</summary>
    public Laermstufe Stufe => Ruhe >= 70 ? Laermstufe.Ruhig : Ruhe >= 40 ? Laermstufe.Mittel : Laermstufe.Laut;
}

public enum Laermstufe { Ruhig, Mittel, Laut }

/// <summary>
/// Lärm einfach gerechnet (Bauplan 0.6, Teil G; Annahme B7): Quellen sind Räume (Imbiss, Rezeption, Treppe, Bad,
/// Baustellen), Rucksackgäste am Abend und die Straße im Erdgeschoss. Jede Wand dazwischen und die Decke zum Stockwerk
/// darüber/darunter dämpfen nach Material, im selben Stockwerk −5 je Meter Abstand. Ruhe = 100 − lautester Lärm,
/// nachts zählt Lärm doppelt. Nichts davon wird gespeichert.
/// </summary>
public sealed class Laermkarte
{
    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;
    private readonly Func<IReadOnlySet<int>> _rucksackZimmer;
    private readonly Dictionary<int, Laerm> _tag = new();
    private int _stand = -1;
    private int _version;

    public Laermkarte(Laermregeln regeln, Bauwerk bauwerk, Raumplan plan, Func<IReadOnlySet<int>> rucksackZimmer)
    {
        Regeln = regeln;
        _bw = bauwerk;
        _plan = plan;
        _rucksackZimmer = rucksackZimmer;
        bauwerk.Geaendert += () => _version++;
        plan.Geaendert += () => _version++;
    }

    public Laermregeln Regeln { get; }

    /// <summary>Lärm im Raum zu dieser Uhrzeit (Stunde 0–24).</summary>
    public Laerm Am(Raum zimmer, double stunde) => Am(zimmer, stunde, _rucksackZimmer());

    private Laerm Am(Raum zimmer, double stunde, IReadOnlySet<int> rucksack)
    {
        double lautest = 0;
        string? quelle = null;
        void Pruefe(double wert, string name)
        {
            if (wert > lautest) (lautest, quelle) = (wert, name);
        }

        if (zimmer.Stockwerk == 0 && Regeln.Strasse.LautUm(stunde)) Pruefe(Regeln.Strasse.Laut, T("Straße"));
        foreach (var r in _plan.Raeume)
        {
            if (r.Id == zimmer.Id || Math.Abs(r.Stockwerk - zimmer.Stockwerk) > 1) continue;
            foreach (var (laut, name) in Quellen(r, stunde, rucksack))
            {
                double an = laut - Daempfung(r, zimmer);
                if (an > 0) Pruefe(an, name);
            }
        }
        if (Regeln.Nacht(stunde)) lautest *= Regeln.NachtFaktor;
        return new Laerm(Math.Round(lautest, 2), quelle);
    }

    /// <summary>Was dieser Raum jetzt an Lärm macht.</summary>
    private IEnumerable<(double Laut, string Name)> Quellen(Raum r, double stunde, IReadOnlySet<int> rucksack)
    {
        if (r.ImBau)
        {
            yield return (Regeln.Baustelle, T("Baustelle"));
            yield break;
        }
        if (!r.Benutzbar) yield break;
        if (Regeln.Quellen.TryGetValue(r.ArtId, out var q) && q.LautUm(stunde)) yield return (q.Laut, _plan.Katalog[r.ArtId].Name);
        if (rucksack.Contains(r.Id) && Regeln.RucksackGast.LautUm(stunde)) yield return (Regeln.RucksackGast.Laut, T("Rucksackgast nebenan"));
    }

    /// <summary>Wie viel zwischen zwei Räumen verloren geht: Wände bzw. Decke nach Material, im selben Stockwerk −5 je Meter.</summary>
    public double Daempfung(Raum quelle, Raum ziel)
    {
        int abstand = Math.Max(0, Math.Max(quelle.VonM - ziel.BisM, ziel.VonM - quelle.BisM));
        double d = Regeln.JeMeter * abstand;
        if (quelle.Stockwerk == ziel.Stockwerk) return d + Waende(quelle, ziel);
        return d + Decke(Math.Max(quelle.Stockwerk, ziel.Stockwerk), Math.Max(quelle.VonM, ziel.VonM), Math.Min(quelle.BisM, ziel.BisM));
    }

    private double Waende(Raum a, Raum b)
    {
        var (links, rechts) = a.VonM <= b.VonM ? (a, b) : (b, a);
        int h = _plan.Katalog.RaumhoeheM;
        int mitte = (links.BodenM(h) * 2 + h) * Punkt.ViertelJeMeter / 2;
        int von = links.BisM * Punkt.ViertelJeMeter - 2, bis = rechts.VonM * Punkt.ViertelJeMeter + 2;
        return _bw.Bauteile.Where(t => t.Art is BauteilArt.Wand or BauteilArt.Installationswand && t.Start.X == t.Ende.X
                && t.Start.X >= von && t.Start.X <= bis && t.Start.Y <= mitte && t.Ende.Y >= mitte)
            .Sum(t => Regeln.DaempfungVon(t.MaterialId));
    }

    /// <summary>Decke unter dem Stockwerk <paramref name="oben"/> im Bereich von–bis (ohne Überlappung: die nächste Decke dort).</summary>
    private double Decke(int oben, int vonM, int bisM)
    {
        int y = oben * _plan.Katalog.RaumhoeheM * Punkt.ViertelJeMeter;
        int a = Math.Min(vonM, bisM) * Punkt.ViertelJeMeter, e = Math.Max(vonM, bisM) * Punkt.ViertelJeMeter;
        var decken = _bw.Bauteile.Where(t => t.Art == BauteilArt.Decke && t.Start.Y == y).ToList();
        var treffer = decken.Where(t => Math.Min(t.Start.X, t.Ende.X) <= e && Math.Max(t.Start.X, t.Ende.X) >= a).ToList();
        if (treffer.Count == 0) return 0;
        return treffer.Max(t => Regeln.DaempfungVon(t.MaterialId));
    }

    /// <summary>Lautester Moment des Tages (für die Zufriedenheit): stündlich gerechnet, nachts doppelt. Zwischengespeichert,
    /// bis sich Bau, Räume oder die Rucksackgäste ändern.</summary>
    public Laerm Tag(Raum zimmer)
    {
        var rucksack = _rucksackZimmer();
        int stand = HashCode.Combine(_version, rucksack.Count, rucksack.Sum());
        if (stand != _stand)
        {
            _tag.Clear();
            _stand = stand;
        }
        if (_tag.TryGetValue(zimmer.Id, out var l)) return l;
        var schlimmst = Enumerable.Range(0, 24).Select(h => Am(zimmer, h + 0.5, rucksack)).MaxBy(x => x.Wert)!;
        _tag[zimmer.Id] = schlimmst;
        return schlimmst;
    }
}
