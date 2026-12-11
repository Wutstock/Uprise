using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Wie es an einem Dienst gestern lief (für das Raumfenster): Plätze, Gäste, Ø Wartezeit, aufgegeben, längste Schlange.</summary>
public sealed record Dienstbericht(int RaumId, int Plaetze, int Gaeste, double WarteSchnitt, int Aufgegeben, int LaengsteSchlange);

/// <summary>Ergebnis eines Tages: Abzug an Zufriedenheit je Gast, wer beim Imbiss gegessen hat, Bericht je Dienst.</summary>
public sealed record Andrangstag(IReadOnlyDictionary<int, double> Abzug, IReadOnlySet<int> Gegessen, IReadOnlyList<Dienstbericht> Berichte)
{
    public static readonly Andrangstag Leer = new(new Dictionary<int, double>(), new HashSet<int>(), Array.Empty<Dienstbericht>());
}

/// <summary>
/// Andrang an Imbiss und Bad über einen Tag (Bauplan 0.7, Teil C): Jeder Gast geht zur Stoßzeit (Bad morgens, Imbiss
/// mittags oder abends, mit eigenem Zufallsversatz) zu seinem Dienst, braucht dafür seine Wegzeit, stellt sich an, wird
/// bedient oder gibt auf. Gerechnet am Tagesende; die Tagesabrechnung bleibt wie bisher (Annahme M7).
/// </summary>
public sealed class Andrang
{
    private readonly Gaesteregeln _regeln;
    private readonly Raumplan _plan;

    public Andrang(Gaesteregeln regeln, Raumplan plan)
    {
        _regeln = regeln;
        _plan = plan;
    }

    /// <summary>Plätze eines Dienstes nach Breite (ohne Upgrades), mindestens 1.</summary>
    public int Plaetze(Raum dienst) =>
        _regeln.Dienste.TryGetValue(dienst.ArtId, out var d) ? Math.Max(1, (int)Math.Floor(dienst.BreiteM * d.PlaetzeJeMeter + 1e-9)) : 0;

    /// <param name="gaeste">Gäste im Haus.</param>
    /// <param name="bad">Zimmer → Bad.</param>
    /// <param name="imbissFuer">Zimmer → offener Imbiss in Reichweite oder null.</param>
    /// <param name="imbissAnteil">Wie viele Gäste essen gehen (schon mit Arbeitsfaktor der Imbisskraft).</param>
    public Andrangstag Tag(IReadOnlyList<Gast> gaeste, IReadOnlyDictionary<int, int> bad, Func<Raum, Raum?> imbissFuer,
        double imbissAnteil, Random zufall)
    {
        var anfragen = new Dictionary<int, List<Anfrage>>();
        foreach (var g in gaeste.OrderBy(g => g.Id))
        {
            if (_plan.Finde(g.ZimmerId) is not { } zimmer) continue;
            double geduld = _regeln.Warten.Geduld.GetValueOrDefault(g.KlasseId, 1);
            if (bad.TryGetValue(zimmer.Id, out int badId) && _plan.Finde(badId) is { } b)
                Dazu(anfragen, b, zimmer, g.Id, geduld, zufall);
            if (imbissFuer(zimmer) is { } imbiss && zufall.NextDouble() < imbissAnteil)
                Dazu(anfragen, imbiss, zimmer, g.Id, geduld, zufall);
        }
        var abzug = new Dictionary<int, double>();
        var gegessen = new HashSet<int>();
        var berichte = new List<Dienstbericht>();
        foreach (var (raumId, liste) in anfragen.OrderBy(a => a.Key))
        {
            var raum = _plan.Finde(raumId)!;
            var dienst = _regeln.Dienste[raum.ArtId];
            int plaetze = Plaetze(raum);
            var ablauf = Dienststelle.Ablauf(plaetze, dienst.BedienMinuten, liste, _regeln.Warten.AufgebenMinuten);
            foreach (var b in ablauf)
            {
                double geduld = liste.First(a => a.GastId == b.GastId).Geduld;
                double minus = b.Aufgegeben ? _regeln.Warten.AufgegebenAbzug : _regeln.Warten.Abzug(b.Wartezeit / geduld);
                if (minus > 0) abzug[b.GastId] = abzug.GetValueOrDefault(b.GastId) + minus;
                if (raum.ArtId == "imbiss" && !b.Aufgegeben) gegessen.Add(b.GastId);
            }
            berichte.Add(new Dienstbericht(raumId, plaetze, ablauf.Count, ablauf.Count == 0 ? 0 : ablauf.Average(b => b.Wartezeit),
                ablauf.Count(b => b.Aufgegeben), Dienststelle.LaengsteSchlange(ablauf)));
        }
        return new Andrangstag(abzug, gegessen, berichte);
    }

    private void Dazu(Dictionary<int, List<Anfrage>> anfragen, Raum dienst, Raum zimmer, int gastId, double geduld, Random zufall)
    {
        if (!_regeln.Dienste.TryGetValue(dienst.ArtId, out var d) || d.Zeiten.Count == 0) return;
        var fenster = d.Zeiten[zufall.Next(d.Zeiten.Count)];
        double minute = (fenster[0] + zufall.NextDouble() * (fenster[1] - fenster[0])) * 60;
        double weg = (_plan.Wegmeter(zimmer, dienst) ?? 0) * _regeln.Warten.MinutenJeWegmeter;
        if (!anfragen.TryGetValue(dienst.Id, out var liste)) anfragen[dienst.Id] = liste = new List<Anfrage>();
        liste.Add(new Anfrage(gastId, minute + weg, geduld));
    }
}
