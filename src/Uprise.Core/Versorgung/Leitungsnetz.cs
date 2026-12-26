namespace Uprise.Core.Versorgung;

/// <summary>Ein Knoten im Netz: ein Punkt, entweder geteilt (<see cref="Leitung"/> = 0: Ende, Abzweig, Hausanschluss) oder nur
/// auf einer Leitung (Anschlusspunkt eines Raums mitten auf einem Kabel, das dort mit keinem anderen verbunden ist).</summary>
public readonly record struct Knoten(Punkt Punkt, int Leitung = 0);

/// <summary>Wo ein Raum anschliesst: Punkt auf einer bestimmten Leitung (0 = an einem geteilten Knoten).</summary>
public readonly record struct Anschluss(Punkt Punkt, int LeitungId);

/// <summary>
/// Die fertigen Leitungen eines Mediums als Netz (Bauplan 0.5, Abschnitt 5.4). Zwei Leitungen sind nur verbunden, wo eine
/// an der anderen endet: quer (Abzweig) oder in Verlaengerung. Kreuzen sie sich nur, oder liegen zwei Kabel nebeneinander in
/// derselben Decke, sind sie getrennt. Wege von den Startpunkten ueber den kuerzesten Weg (A7: Ringe erlaubt, ohne Vorteil).
/// </summary>
public sealed class Leitungsnetz
{
    private readonly List<Leitung> _leitungen;
    private readonly Dictionary<int, Leitung> _nachId;
    private readonly HashSet<Punkt> _enden;
    private readonly Punkt _hausanschluss;
    private readonly Dictionary<Knoten, List<(Knoten Nach, int LeitungId, int Laenge)>> _kanten = new();

    /// <param name="anschluesse">Anschlusspunkte der Raeume; sie teilen ihre Leitung in Stuecke.</param>
    public Leitungsnetz(IEnumerable<Leitung> leitungen, Punkt hausanschluss, IEnumerable<Anschluss> anschluesse)
    {
        _leitungen = leitungen.Where(l => l.Fertig).ToList();
        _nachId = _leitungen.ToDictionary(l => l.Id);
        _hausanschluss = hausanschluss;
        _enden = _leitungen.SelectMany(l => new[] { l.Start, l.Ende }).ToHashSet();
        // Je Leitung die Punkte darauf; nach Zeile und Spalte sortiert, damit jede Leitung nur ihre Linie durchsucht (Fall 59).
        var punkte = new HashSet<Punkt>(_enden) { hausanschluss };
        var jeLeitung = new Dictionary<int, List<Punkt>>();
        foreach (var a in anschluesse)
        {
            if (a.LeitungId == 0) punkte.Add(a.Punkt);
            else if (_nachId.ContainsKey(a.LeitungId))
            {
                if (!jeLeitung.TryGetValue(a.LeitungId, out var eigene)) jeLeitung[a.LeitungId] = eigene = new();
                eigene.Add(a.Punkt);
            }
        }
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
            var auf = new List<Punkt>();
            foreach (var p in l.IstSenkrecht ? jeSpalte[l.Start.X] : jeZeile[l.Start.Y]) if (l.Enthaelt(p)) auf.Add(p);
            if (jeLeitung.TryGetValue(l.Id, out var eigene)) auf.AddRange(eigene.Where(l.Enthaelt));
            auf = auf.Distinct().ToList();
            if (l.IstSenkrecht) auf.Sort((a, b) => a.Y.CompareTo(b.Y));
            else auf.Sort((a, b) => a.X.CompareTo(b.X));
            for (int i = 1; i < auf.Count; i++)
            {
                var von = KnotenAuf(l, auf[i - 1]);
                var nach = KnotenAuf(l, auf[i]);
                int laenge = Math.Abs(auf[i].X - auf[i - 1].X) + Math.Abs(auf[i].Y - auf[i - 1].Y);
                Kante(von, nach, l.Id, laenge);
                Kante(nach, von, l.Id, laenge);
            }
        }
    }

    public IReadOnlyList<Leitung> Leitungen => _leitungen;

    public Leitung? Finde(int id) => _nachId.GetValueOrDefault(id);

    /// <summary>
    /// Der Knoten einer Leitung an diesem Punkt: geteilt am Hausanschluss, an ihren eigenen Enden und wo eine andere Leitung
    /// quer auf ihr endet; sonst nur ihr eigener (ein Kabel daneben in derselben Decke ist nicht verbunden).
    /// </summary>
    public Knoten KnotenAuf(Leitung l, Punkt p)
    {
        if (p == _hausanschluss || p == l.Start || p == l.Ende) return new Knoten(p);
        if (_enden.Contains(p) && _leitungen.Any(m => m.Id != l.Id && (m.Start == p || m.Ende == p) && m.IstSenkrecht != l.IstSenkrecht))
            return new Knoten(p);
        return new Knoten(p, l.Id);
    }

    /// <summary>Der Knoten fuer einen Raumanschluss.</summary>
    public Knoten KnotenVon(Anschluss a) => a.LeitungId != 0 && _nachId.TryGetValue(a.LeitungId, out var l)
        ? KnotenAuf(l, a.Punkt) : new Knoten(a.Punkt);

    private void Kante(Knoten von, Knoten nach, int id, int laenge)
    {
        if (!_kanten.TryGetValue(von, out var liste)) _kanten[von] = liste = new();
        liste.Add((nach, id, laenge));
    }

    /// <summary>
    /// Kuerzeste Wege von den Startpunkten (Hausanschluss, Trafostation): je erreichbarem Knoten Entfernung zum naechsten
    /// Startpunkt und Vorgaenger (mit Leitung).
    /// </summary>
    public Wegbaum Wege(IEnumerable<Knoten> startpunkte)
    {
        var abstand = new Dictionary<Knoten, int>();
        var vorher = new Dictionary<Knoten, (Knoten Von, int LeitungId)>();
        var offen = new PriorityQueue<Knoten, int>();
        foreach (var start in startpunkte)
            if (abstand.TryAdd(start, 0)) offen.Enqueue(start, 0);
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
    private readonly Dictionary<Knoten, int> _abstand;
    private readonly Dictionary<Knoten, (Knoten Von, int LeitungId)> _vorher;

    internal Wegbaum(Dictionary<Knoten, int> abstand, Dictionary<Knoten, (Knoten Von, int LeitungId)> vorher)
    {
        _abstand = abstand;
        _vorher = vorher;
    }

    public bool Erreichbar(Knoten p) => _abstand.ContainsKey(p);

    /// <summary>Alle erreichbaren Knoten, naechste zuerst (Quelle vorn).</summary>
    public IEnumerable<Knoten> NachAbstand() => _abstand.OrderBy(x => x.Value).Select(x => x.Key);

    /// <summary>Vorgaenger eines Knotens und die Leitung dazwischen; null an der Quelle.</summary>
    public (Knoten Von, int LeitungId)? Vorgaenger(Knoten p) => _vorher.TryGetValue(p, out var v) ? v : null;

    public int Abstand(Knoten p) => _abstand.TryGetValue(p, out int d) ? d : int.MaxValue;

    /// <summary>Teilstuecke (Leitung, von, nach) vom Knoten zurueck zur Quelle.</summary>
    public IEnumerable<(int LeitungId, Knoten Von, Knoten Nach)> Weg(Knoten p)
    {
        while (_vorher.TryGetValue(p, out var v))
        {
            yield return (v.LeitungId, v.Von, p);
            p = v.Von;
        }
    }
}
