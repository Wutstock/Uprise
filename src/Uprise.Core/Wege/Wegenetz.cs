using Uprise.Core.Welt;

namespace Uprise.Core.Wege;

/// <summary>
/// Wege im Haus (Bauplan 0.7, Teil A; Norman R16-1 „Weglänge“): Auf jedem Stockwerk läuft ein gedachter Gang vor den
/// Räumen entlang; eine Lücke ohne Raum unterbricht ihn (Annahme M1). Eine Treppe auf Stockwerk k führt an ihrer Stelle
/// nach k+1, oben muss dort ein Raum stehen (M2). Das Erdgeschoss ist ganz begehbar (Gelände, Straße, linker Rand).
/// Weglänge in Wegmetern: waagerecht 1 je Meter, je Stockwerk auf der Treppe ein fester Wert (Konzept L4).
/// Wird aus dem Raumplan gebaut und nicht gespeichert.
/// </summary>
public sealed class Wegenetz
{
    /// <summary>Ein zusammenhängendes Stück Gang auf einem Stockwerk.</summary>
    public sealed record Abschnitt(int Stockwerk, double VonM, double BisM)
    {
        public bool Enthaelt(double x) => x >= VonM - 1e-9 && x <= BisM + 1e-9;
        public bool BeruehrtOderUeberlappt(double von, double bis) => von <= BisM + 1e-9 && bis >= VonM - 1e-9;
    }

    /// <summary>Treppe vom Stockwerk <paramref name="Stockwerk"/> nach oben, an der Stelle <paramref name="XM"/>.</summary>
    public sealed record Treppe(int Stockwerk, double XM);

    /// <summary>Ein Punkt im Haus: Stockwerk und Stelle in Metern.</summary>
    public readonly record struct Ort(int Stockwerk, double XM);

    private const double Weit = 1e9;
    private readonly List<Abschnitt> _abschnitte = new();
    private readonly List<Treppe> _treppen = new();
    private readonly HashSet<Abschnitt> _erreichbar = new();
    private readonly Abschnitt _gelaende = new(0, -Weit, Weit);

    /// <param name="raeume">Alle Räume.</param>
    /// <param name="begehbar">Kann man durch den Raum gehen (nicht eingestürzt)? Baustellen zählen mit.</param>
    /// <param name="verbindetNachOben">Ist der Raum eine fertige Treppe?</param>
    /// <param name="treppeWegmeter">Wegmeter je Stockwerk auf der Treppe.</param>
    public Wegenetz(IEnumerable<Raum> raeume, Func<Raum, bool> begehbar, Func<Raum, bool> verbindetNachOben, double treppeWegmeter)
    {
        TreppeWegmeter = treppeWegmeter;
        var liste = raeume.ToList();
        _abschnitte.Add(_gelaende);
        foreach (var stockwerk in liste.Where(r => r.Stockwerk != 0 && begehbar(r)).GroupBy(r => r.Stockwerk))
        {
            Abschnitt? laufend = null;
            foreach (var r in stockwerk.OrderBy(r => r.VonM))
            {
                if (laufend is not null && r.VonM <= laufend.BisM) laufend = laufend with { BisM = Math.Max(laufend.BisM, r.BisM) };
                else
                {
                    if (laufend is not null) _abschnitte.Add(laufend);
                    laufend = new Abschnitt(stockwerk.Key, r.VonM, r.BisM);
                }
            }
            if (laufend is not null) _abschnitte.Add(laufend);
        }
        foreach (var t in liste.Where(r => begehbar(r) && verbindetNachOben(r)))
        {
            var treppe = new Treppe(t.Stockwerk, (t.VonM + t.BisM) / 2.0);
            if (AbschnittBei(treppe.Stockwerk + 1, treppe.XM) is not null) _treppen.Add(treppe);
        }
        Ausbreiten();
    }

    public double TreppeWegmeter { get; }

    public IReadOnlyList<Abschnitt> Abschnitte => _abschnitte;

    /// <summary>Treppen, die wirklich oben ankommen.</summary>
    public IReadOnlyList<Treppe> Treppen => _treppen;

    /// <summary>Gangstück an dieser Stelle oder null (Lücke, kein Raum).</summary>
    public Abschnitt? AbschnittBei(int stockwerk, double x) =>
        stockwerk == 0 ? _gelaende : _abschnitte.FirstOrDefault(a => a.Stockwerk == stockwerk && a.Enthaelt(x));

    /// <summary>Kommt man vom Gelände zu einem Raum auf diesem Stockwerk und an dieser Stelle?</summary>
    public bool Erreichbar(int stockwerk, double vonM, double bisM) =>
        stockwerk == 0 || _erreichbar.Any(a => a.Stockwerk == stockwerk && a.BeruehrtOderUeberlappt(vonM, bisM));

    private readonly Dictionary<(Ort, Ort), (double Laenge, IReadOnlyList<Ort> Punkte)?> _gemerkt = new();

    /// <summary>Kürzester Weg in Wegmetern zwischen zwei Orten, null wenn es keinen gibt (gemerkt, bis der Bau sich ändert).</summary>
    public double? Wegmeter(Ort von, Ort nach) => Weg(von, nach)?.Laenge;

    /// <summary>
    /// Die Punkte des kürzesten Wegs (Start, Treppe unten, Treppe oben, …, Ziel), leer ohne Weg (Bauplan 0.7, Teil D:
    /// Figuren folgen dem Weg).
    /// </summary>
    public IReadOnlyList<Ort> Pfad(Ort von, Ort nach) => Weg(von, nach)?.Punkte ?? Array.Empty<Ort>();

    private (double Laenge, IReadOnlyList<Ort> Punkte)? Weg(Ort von, Ort nach)
    {
        if (_gemerkt.TryGetValue((von, nach), out var bekannt)) return bekannt;
        var weg = Suchen(von, nach);
        _gemerkt[(von, nach)] = weg;
        return weg;
    }

    private (double Laenge, IReadOnlyList<Ort> Punkte)? Suchen(Ort von, Ort nach)
    {
        var start = AbschnittBei(von.Stockwerk, von.XM);
        var ziel = AbschnittBei(nach.Stockwerk, nach.XM);
        if (start is null || ziel is null) return null;
        // Knoten: Start, Ziel und beide Enden jeder Treppe. Kanten: im selben Abschnitt |dx|, auf der Treppe fester Wert.
        var knoten = new List<(Ort Ort, Abschnitt A)> { (von, start), (nach, ziel) };
        foreach (var t in _treppen)
        {
            knoten.Add((new Ort(t.Stockwerk, t.XM), AbschnittBei(t.Stockwerk, t.XM)!));
            knoten.Add((new Ort(t.Stockwerk + 1, t.XM), AbschnittBei(t.Stockwerk + 1, t.XM)!));
        }
        var dist = Enumerable.Repeat(double.PositiveInfinity, knoten.Count).ToArray();
        var vorher = Enumerable.Repeat(-1, knoten.Count).ToArray();
        var fertig = new bool[knoten.Count];
        dist[0] = 0;
        for (int runde = 0; runde < knoten.Count; runde++)
        {
            int u = -1;
            for (int i = 0; i < knoten.Count; i++)
                if (!fertig[i] && (u < 0 || dist[i] < dist[u])) u = i;
            if (u < 0 || double.IsPositiveInfinity(dist[u])) break;
            if (u == 1) break;
            fertig[u] = true;
            for (int v = 0; v < knoten.Count; v++)
            {
                if (fertig[v]) continue;
                double kosten = Kante(knoten[u], knoten[v], u, v);
                if (dist[u] + kosten < dist[v])
                {
                    dist[v] = dist[u] + kosten;
                    vorher[v] = u;
                }
            }
        }
        if (double.IsPositiveInfinity(dist[1])) return null;
        var punkte = new List<Ort>();
        for (int i = 1; i >= 0; i = vorher[i]) punkte.Add(knoten[i].Ort);
        punkte.Reverse();
        return (dist[1], punkte);
    }

    /// <summary>Kosten einer Kante; Treppenenden liegen ab Index 2 paarweise (unten, oben).</summary>
    private double Kante((Ort Ort, Abschnitt A) a, (Ort Ort, Abschnitt B) b, int ia, int ib)
    {
        if (ia >= 2 && ib >= 2 && (ia - 2) / 2 == (ib - 2) / 2) return TreppeWegmeter;
        return ReferenceEquals(a.A, b.B) ? Math.Abs(a.Ort.XM - b.Ort.XM) : double.PositiveInfinity;
    }

    private void Ausbreiten()
    {
        var offen = new Queue<Abschnitt>();
        _erreichbar.Add(_gelaende);
        offen.Enqueue(_gelaende);
        while (offen.Count > 0)
        {
            var a = offen.Dequeue();
            foreach (var t in _treppen.Where(t => t.Stockwerk == a.Stockwerk && a.Enthaelt(t.XM)))
            {
                var oben = AbschnittBei(t.Stockwerk + 1, t.XM)!;
                if (_erreichbar.Add(oben)) offen.Enqueue(oben);
            }
            // Keller (Bauplan 0.7b): Eine Treppe im Keller führt hinauf ins Erdgeschoss; vom Gelände geht es dort hinunter.
            foreach (var t in _treppen.Where(t => t.Stockwerk + 1 == a.Stockwerk && t.Stockwerk < 0))
                if (AbschnittBei(t.Stockwerk, t.XM) is { } unten && _erreichbar.Add(unten)) offen.Enqueue(unten);
        }
    }
}
