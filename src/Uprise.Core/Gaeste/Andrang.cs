using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Wie es an einem Dienst lief (für das Raumfenster): Plätze, Gäste, Ø Wartezeit, aufgegeben, längste Schlange.</summary>
public sealed record Dienstbericht(int RaumId, int Plaetze, int Gaeste, double WarteSchnitt, int Aufgegeben, int LaengsteSchlange);

/// <summary>
/// Ein Gang eines Gasts zu einem Dienst (Bauplan 0.7, Teil D): verlässt sein Zimmer um <paramref name="Los"/>, kommt um
/// <paramref name="Ankunft"/> an, wartet, wird bedient (oder gibt auf) und geht zurück. Minuten im Tag.
/// </summary>
public sealed record Gang(int GastId, int DienstId, int ZimmerId, double Los, double Ankunft, double Wartezeit, double Bedienzeit, bool Aufgegeben)
{
    public double Fertig => Ankunft + Wartezeit + (Aufgegeben ? 0 : Bedienzeit);
}

/// <summary>Ergebnis eines Tages: Abzug an Zufriedenheit je Gast, wer beim Imbiss gegessen hat, Bericht je Dienst, die Gänge.</summary>
public sealed record Andrangstag(IReadOnlyDictionary<int, double> Abzug, IReadOnlySet<int> Gegessen, IReadOnlyList<Dienstbericht> Berichte,
    IReadOnlyList<Gang> Gaenge)
{
    public static readonly Andrangstag Leer = new(new Dictionary<int, double>(), new HashSet<int>(), Array.Empty<Dienstbericht>(), Array.Empty<Gang>());
}

/// <summary>
/// Andrang an Imbiss und Bad über einen Tag (Bauplan 0.7, Teile C und D): Jeder Gast geht zur Stoßzeit (Bad morgens, Imbiss
/// mittags oder abends, mit eigenem Zufallsversatz) zu seinem Dienst, braucht dafür seine Wegzeit, stellt sich an, wird
/// bedient oder gibt auf. Der Plan entsteht um Mitternacht, wer tagsüber ankommt, wird nachgemeldet; abgerechnet wird
/// am Tagesende (Annahme M7). Die Figuren zeigen genau diesen Plan.
/// </summary>
public sealed class Andrang
{
    private readonly Gaesteregeln _regeln;
    private readonly Raumplan _plan;
    private readonly Dictionary<int, List<(Anfrage Anfrage, int ZimmerId, double Los)>> _anfragen = new();
    private Andrangstag? _ergebnis;

    public Andrang(Gaesteregeln regeln, Raumplan plan)
    {
        _regeln = regeln;
        _plan = plan;
    }

    /// <summary>Plätze eines Dienstes nach Breite (ohne Upgrades), mindestens 1; 0 für Räume ohne Dienst.</summary>
    public int Plaetze(Raum dienst) =>
        _regeln.Dienste.TryGetValue(dienst.ArtId, out var d) ? Math.Max(1, (int)Math.Floor(dienst.BreiteM * d.PlaetzeJeMeter + 1e-9)) : 0;

    /// <summary>Neuer Tag: alle Gänge vergessen.</summary>
    public void Leeren()
    {
        _anfragen.Clear();
        _ergebnis = null;
    }

    /// <summary>
    /// Gänge eines Gasts für heute eintragen: Bad (falls zugeteilt) und mit <paramref name="imbissAnteil"/> der Imbiss, nur in
    /// Stoßzeiten zwischen <paramref name="abMinute"/> und <paramref name="bisMinute"/> (Ankunft, Abreise).
    /// </summary>
    public void Eintragen(Gast g, Raum zimmer, Raum? bad, Raum? imbiss, double imbissAnteil, Random zufall, double abMinute = 0,
        double bisMinute = Kalender.MinutenJeTag)
    {
        double geduld = _regeln.Warten.Geduld.GetValueOrDefault(g.KlasseId, 1);
        if (bad is not null) Dazu(bad, zimmer, g.Id, geduld, zufall, abMinute, bisMinute);
        if (imbiss is not null && zufall.NextDouble() < imbissAnteil) Dazu(imbiss, zimmer, g.Id, geduld, zufall, abMinute, bisMinute);
        _ergebnis = null;
    }

    /// <summary>Was aus den eingetragenen Gängen wird (gemerkt, bis neue dazukommen).</summary>
    public Andrangstag Ergebnis() => _ergebnis ??= Rechnen();

    /// <summary>Ein ganzer Tag auf einmal (Tests, Teil C).</summary>
    public Andrangstag Tag(IReadOnlyList<Gast> gaeste, IReadOnlyDictionary<int, int> bad, Func<Raum, Raum?> imbissFuer,
        double imbissAnteil, Random zufall)
    {
        Leeren();
        foreach (var g in gaeste.OrderBy(g => g.Id))
        {
            if (_plan.Finde(g.ZimmerId) is not { } zimmer) continue;
            var b = bad.TryGetValue(zimmer.Id, out int badId) ? _plan.Finde(badId) : null;
            Eintragen(g, zimmer, b, imbissFuer(zimmer), imbissAnteil, zufall);
        }
        return Ergebnis();
    }

    private Andrangstag Rechnen()
    {
        var abzug = new Dictionary<int, double>();
        var gegessen = new HashSet<int>();
        var berichte = new List<Dienstbericht>();
        var gaenge = new List<Gang>();
        foreach (var (raumId, liste) in _anfragen.OrderBy(a => a.Key))
        {
            if (_plan.Finde(raumId) is not { } raum || !_regeln.Dienste.TryGetValue(raum.ArtId, out var dienst)) continue;
            int plaetze = Plaetze(raum);
            var ablauf = Dienststelle.Ablauf(plaetze, dienst.BedienMinuten, liste.Select(l => l.Anfrage), _regeln.Warten.AufgebenMinuten);
            foreach (var b in ablauf)
            {
                var (anfrage, zimmerId, los) = liste.First(l => l.Anfrage.GastId == b.GastId && Math.Abs(l.Anfrage.Minute - b.Minute) < 1e-9);
                double minus = b.Aufgegeben ? _regeln.Warten.AufgegebenAbzug : _regeln.Warten.Abzug(b.Wartezeit / anfrage.Geduld);
                if (minus > 0) abzug[b.GastId] = abzug.GetValueOrDefault(b.GastId) + minus;
                if (raum.ArtId == "imbiss" && !b.Aufgegeben) gegessen.Add(b.GastId);
                gaenge.Add(new Gang(b.GastId, raumId, zimmerId, los, b.Minute, b.Wartezeit, dienst.BedienMinuten, b.Aufgegeben));
            }
            berichte.Add(new Dienstbericht(raumId, plaetze, ablauf.Count, ablauf.Count == 0 ? 0 : ablauf.Average(b => b.Wartezeit),
                ablauf.Count(b => b.Aufgegeben), Dienststelle.LaengsteSchlange(ablauf)));
        }
        return new Andrangstag(abzug, gegessen, berichte, gaenge);
    }

    private void Dazu(Raum dienst, Raum zimmer, int gastId, double geduld, Random zufall, double ab, double bis)
    {
        if (!_regeln.Dienste.TryGetValue(dienst.ArtId, out var d)) return;
        var fenster = d.Zeiten.Where(f => f[1] * 60 > ab && f[0] * 60 < bis).ToList();
        if (fenster.Count == 0) return;
        var f = fenster[zufall.Next(fenster.Count)];
        double von = Math.Max(f[0] * 60, ab), bisM = Math.Min(f[1] * 60, bis);
        double los = von + zufall.NextDouble() * Math.Max(0, bisM - von);
        double weg = (_plan.Wegmeter(zimmer, dienst) ?? 0) * _regeln.Warten.MinutenJeWegmeter;
        if (!_anfragen.TryGetValue(dienst.Id, out var liste)) _anfragen[dienst.Id] = liste = new();
        liste.Add((new Anfrage(gastId, los + weg, geduld), zimmer.Id, los));
    }
}
