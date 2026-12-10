namespace Uprise.Core.Versorgung;

/// <summary>
/// Die fertigen Leitungen eines Mediums als Netz (Bauplan 0.5, Abschnitt 5.4): Knoten sind Enden, Abzweige und die
/// Anschlusspunkte; zwei Leitungen sind nur verbunden, wo eine an der anderen endet (einrastet), nicht wo sie sich kreuzen.
/// Wege vom Hausanschluss ueber den kuerzesten Weg (A7: Ringe erlaubt, ohne Vorteil).
/// </summary>
public sealed class Leitungsnetz
{
    private readonly List<Leitung> _leitungen;
    private readonly Dictionary<Punkt, List<(Punkt Nach, int LeitungId, int Laenge)>> _kanten = new();

    /// <param name="zusatzpunkte">Weitere Knoten (Hausanschluss, Anschlusspunkte von Raeumen), die Leitungen teilen.</param>
    public Leitungsnetz(IEnumerable<Leitung> leitungen, IEnumerable<Punkt> zusatzpunkte)
    {
        _leitungen = leitungen.Where(l => l.Fertig).ToList();
        var punkte = _leitungen.SelectMany(l => new[] { l.Start, l.Ende }).Concat(zusatzpunkte).ToHashSet();
        // Nach Zeile und Spalte sortiert, damit jede Leitung nur ihre eigene Linie durchsucht (Pruefung 59: schnell).
        var jeZeile = new Dictionary<int, List<Punkt>>();
        var jeSpalte = new Dictionary<int, List<Punkt>>();
        foreach (var p in punkte)
        {
            if (!jeZeile.TryGetValue(p.Y, out var z)) jeZeile[p.Y] = z = new();
            z.Add(p);
            if (!jeSpalte.TryGetValue(p.X, out var sp)) jeSpalte[p.X] = sp = new();
            sp.Add(p);
        }
        foreach (var l in _leitungen)
        {
            var linie = l.IstSenkrecht ? jeSpalte[l.Start.X] : jeZeile[l.Start.Y];
            var auf = new List<Punkt>();
            foreach (var p in linie) if (l.Enthaelt(p)) auf.Add(p);
            if (l.IstSenkrecht) auf.Sort((a, b) => a.Y.CompareTo(b.Y));
            else auf.Sort((a, b) => a.X.CompareTo(b.X));
            for (int i = 1; i < auf.Count; i++)
            {
                int laenge = Math.Abs(auf[i].X - auf[i - 1].X) + Math.Abs(auf[i].Y - auf[i - 1].Y);
                Kante(auf[i - 1], auf[i], l.Id, laenge);
                Kante(auf[i], auf[i - 1], l.Id, laenge);
            }
        }
    }

    public IReadOnlyList<Leitung> Leitungen => _leitungen;

    private void Kante(Punkt von, Punkt nach, int id, int laenge)
    {
        if (!_kanten.TryGetValue(von, out var liste)) _kanten[von] = liste = new();
        liste.Add((nach, id, laenge));
    }

    /// <summary>Kuerzeste Wege von <paramref name="quelle"/>: je erreichbarem Knoten Entfernung und Vorgaenger (mit Leitung).</summary>
    public Wegbaum Wege(Punkt quelle)
    {
        var abstand = new Dictionary<Punkt, int> { [quelle] = 0 };
        var vorher = new Dictionary<Punkt, (Punkt Von, int LeitungId)>();
        var offen = new PriorityQueue<Punkt, int>();
        offen.Enqueue(quelle, 0);
        while (offen.TryDequeue(out var p, out int d))
        {
            if (d > abstand[p]) continue;
            if (!_kanten.TryGetValue(p, out var nachbarn)) continue;
            foreach (var (nach, id, laenge) in nachbarn)
            {
                int neu = d + laenge;
                if (abstand.TryGetValue(nach, out int alt) && alt <= neu) continue;
                abstand[nach] = neu;
                vorher[nach] = (p, id);
                offen.Enqueue(nach, neu);
            }
        }
        return new Wegbaum(abstand, vorher);
    }
}

/// <summary>Ergebnis der Wegsuche: Entfernung je Knoten und die Leitungen auf dem Weg zurueck zur Quelle.</summary>
public sealed class Wegbaum
{
    private readonly Dictionary<Punkt, int> _abstand;
    private readonly Dictionary<Punkt, (Punkt Von, int LeitungId)> _vorher;

    internal Wegbaum(Dictionary<Punkt, int> abstand, Dictionary<Punkt, (Punkt Von, int LeitungId)> vorher)
    {
        _abstand = abstand;
        _vorher = vorher;
    }

    public bool Erreichbar(Punkt p) => _abstand.ContainsKey(p);

    /// <summary>Alle erreichbaren Knoten, naechste zuerst (Quelle vorn).</summary>
    public IEnumerable<Punkt> NachAbstand() => _abstand.OrderBy(x => x.Value).Select(x => x.Key);

    /// <summary>Vorgaenger eines Knotens und die Leitung dazwischen; null an der Quelle.</summary>
    public (Punkt Von, int LeitungId)? Vorgaenger(Punkt p) => _vorher.TryGetValue(p, out var v) ? v : null;

    public int Abstand(Punkt p) => _abstand.TryGetValue(p, out int d) ? d : int.MaxValue;

    /// <summary>Teilstuecke (Leitung, von, nach) vom Knoten zurueck zur Quelle.</summary>
    public IEnumerable<(int LeitungId, Punkt Von, Punkt Nach)> Weg(Punkt p)
    {
        while (_vorher.TryGetValue(p, out var v))
        {
            yield return (v.LeitungId, v.Von, p);
            p = v.Von;
        }
    }
}
