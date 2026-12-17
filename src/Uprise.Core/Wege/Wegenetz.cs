using Uprise.Core.Welt;

namespace Uprise.Core.Wege;

/// <summary>
/// Wege im Haus (Bauplan 0.7, Teil A; Norman R16-1 „Weglänge“): Auf jedem Stockwerk läuft ein gedachter Gang vor den
/// Räumen entlang; eine Lücke ohne Raum unterbricht ihn (Annahme M1). Eine Treppe auf Stockwerk k führt an ihrer Stelle
/// nach k+1, oben muss dort ein Raum stehen (M2). Das Erdgeschoss ist ganz begehbar (Gelände, Straße, linker Rand).
/// Weglänge in Wegmetern: waagerecht 1 je Meter, je Stockwerk auf der Treppe ein fester Wert (Konzept L4).
/// Ein Aufzug (Bauplan 0.9 Teil B) verbindet alle Stockwerke seines Schachts: Wartezeit einmal, dazu je Stockwerk wenig.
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

    /// <summary>Ein Halt eines Aufzugs: Stockwerk und Mitte des Schachtstücks dort.</summary>
    public sealed record Halt(int Stockwerk, double XM);

    /// <summary>Ein Aufzugsschacht: übereinander liegende, fahrbereite Aufzugstücke mit ihren Halten (von unten nach oben).</summary>
    public sealed record Aufzug(IReadOnlyList<Halt> Halte)
    {
        public int VonStockwerk => Halte[0].Stockwerk;
        public int BisStockwerk => Halte[^1].Stockwerk;
    }

    /// <summary>Ein Punkt im Haus: Stockwerk und Stelle in Metern.</summary>
    public readonly record struct Ort(int Stockwerk, double XM);

    private const double Weit = 1e9;
    private readonly List<Abschnitt> _abschnitte = new();
    private readonly List<Treppe> _treppen = new();
    private readonly List<Aufzug> _aufzuege = new();
    private readonly HashSet<Abschnitt> _erreichbar = new();
    private readonly Abschnitt _gelaende = new(0, -Weit, Weit);

    /// <param name="raeume">Alle Räume.</param>
    /// <param name="begehbar">Kann man durch den Raum gehen (nicht eingestürzt)? Baustellen zählen mit.</param>
    /// <param name="verbindetNachOben">Ist der Raum eine fertige Treppe?</param>
    /// <param name="treppeWegmeter">Wegmeter je Stockwerk auf der Treppe.</param>
    public Wegenetz(IEnumerable<Raum> raeume, Func<Raum, bool> begehbar, Func<Raum, bool> verbindetNachOben, double treppeWegmeter)
        : this(raeume, begehbar, verbindetNachOben, treppeWegmeter, _ => false, 0, 0)
    {
    }

    /// <param name="faehrt">Ist der Raum ein fertiges Aufzugstück mit Strom (Bauplan 0.9 Teil A/B)?</param>
    /// <param name="aufzugWarteWegmeter">Warten auf die Kabine, in Wegmetern (einmal je Fahrt).</param>
    /// <param name="aufzugJeStockwerkWegmeter">Fahrt je Stockwerk in Wegmetern.</param>
    public Wegenetz(IEnumerable<Raum> raeume, Func<Raum, bool> begehbar, Func<Raum, bool> verbindetNachOben, double treppeWegmeter,
        Func<Raum, bool> faehrt, double aufzugWarteWegmeter, double aufzugJeStockwerkWegmeter)
    {
        TreppeWegmeter = treppeWegmeter;
        AufzugWarteWegmeter = aufzugWarteWegmeter;
        AufzugJeStockwerkWegmeter = aufzugJeStockwerkWegmeter;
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
        SchaechteBilden(liste.Where(r => begehbar(r) && faehrt(r)).ToList());
        Ausbreiten();
    }

    public double TreppeWegmeter { get; }

    public double AufzugWarteWegmeter { get; }

    public double AufzugJeStockwerkWegmeter { get; }

    /// <summary>Fahrbereite Aufzüge mit mindestens zwei Halten.</summary>
    public IReadOnlyList<Aufzug> Aufzuege => _aufzuege;

    /// <summary>Wegmeter für eine Fahrt im Aufzug über so viele Stockwerke.</summary>
    public double Fahrt(int stockwerke) => AufzugWarteWegmeter + AufzugJeStockwerkWegmeter * Math.Abs(stockwerke);

    /// <summary>
    /// Wegmeter zwischen zwei Punkten des Pfads auf verschiedenen Stockwerken: im Aufzug die Fahrt, sonst die Treppe
    /// (für die Figuren, Bauplan 0.7 Teil D).
    /// </summary>
    public double Uebergang(Ort von, Ort nach) =>
        ImAufzug(von, nach) ? Fahrt(nach.Stockwerk - von.Stockwerk) : TreppeWegmeter * Math.Abs(nach.Stockwerk - von.Stockwerk);

    /// <summary>Der erste Aufzug, mit dem dieser Pfad fährt, oder null (Bauplan 0.9 Prüffall 100: Schlange am Aufzug).</summary>
    public Aufzug? Benutzt(IReadOnlyList<Ort> pfad)
    {
        for (int i = 1; i < pfad.Count; i++)
            if (pfad[i - 1].Stockwerk != pfad[i].Stockwerk)
                foreach (var a in _aufzuege)
                    if (a.Halte.Any(h => h.Stockwerk == pfad[i - 1].Stockwerk && Math.Abs(h.XM - pfad[i - 1].XM) < 1e-6)
                        && a.Halte.Any(h => h.Stockwerk == pfad[i].Stockwerk && Math.Abs(h.XM - pfad[i].XM) < 1e-6))
                        return a;
        return null;
    }

    /// <summary>Liegen beide Punkte an Halten desselben Aufzugs?</summary>
    public bool ImAufzug(Ort von, Ort nach) => _aufzuege.Any(a =>
        a.Halte.Any(h => h.Stockwerk == von.Stockwerk && Math.Abs(h.XM - von.XM) < 1e-6)
        && a.Halte.Any(h => h.Stockwerk == nach.Stockwerk && Math.Abs(h.XM - nach.XM) < 1e-6));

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
        // Aufzüge: jeder Halt ist ein Knoten; Halte desselben Schachts sind mit der Fahrt verbunden.
        var knoten = new List<(Ort Ort, Abschnitt A)> { (von, start), (nach, ziel) };
        var gruppe = new List<int> { -1, -1 };
        int g = 0;
        foreach (var t in _treppen)
        {
            knoten.Add((new Ort(t.Stockwerk, t.XM), AbschnittBei(t.Stockwerk, t.XM)!));
            knoten.Add((new Ort(t.Stockwerk + 1, t.XM), AbschnittBei(t.Stockwerk + 1, t.XM)!));
            gruppe.Add(g);
            gruppe.Add(g++);
        }
        int ersterAufzug = g;
        foreach (var a in _aufzuege)
        {
            foreach (var h in a.Halte)
            {
                knoten.Add((new Ort(h.Stockwerk, h.XM), AbschnittBei(h.Stockwerk, h.XM)!));
                gruppe.Add(g);
            }
            g++;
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
                double kosten = Kante(knoten[u], knoten[v], gruppe[u], gruppe[v], ersterAufzug);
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

    /// <summary>Kosten einer Kante: beide Enden einer Treppe, zwei Halte eines Aufzugs, sonst im selben Gangstück |dx|.</summary>
    private double Kante((Ort Ort, Abschnitt A) a, (Ort Ort, Abschnitt B) b, int ga, int gb, int ersterAufzug)
    {
        if (ga >= 0 && ga == gb)
            return ga < ersterAufzug ? TreppeWegmeter : Fahrt(b.Ort.Stockwerk - a.Ort.Stockwerk);
        return ReferenceEquals(a.A, b.B) ? Math.Abs(a.Ort.XM - b.Ort.XM) : double.PositiveInfinity;
    }

    /// <summary>
    /// Fasst Aufzugstücke zu Schächten zusammen: ein Stück auf Stockwerk k und eins auf k+1, die sich waagerecht
    /// überdecken, gehören zum selben Schacht. Ein Halt zählt nur, wo es einen Gang gibt.
    /// </summary>
    private void SchaechteBilden(IReadOnlyList<Raum> stuecke)
    {
        var frei = stuecke.OrderBy(r => r.Stockwerk).ThenBy(r => r.VonM).ToList();
        while (frei.Count > 0)
        {
            var schacht = new List<Raum> { frei[0] };
            frei.RemoveAt(0);
            while (frei.FirstOrDefault(r => r.Stockwerk == schacht[^1].Stockwerk + 1 && r.VonM < schacht[^1].BisM && r.BisM > schacht[^1].VonM) is { } weiter)
            {
                schacht.Add(weiter);
                frei.Remove(weiter);
            }
            var halte = schacht.Select(r => new Halt(r.Stockwerk, (r.VonM + r.BisM) / 2.0))
                .Where(h => AbschnittBei(h.Stockwerk, h.XM) is not null).ToList();
            if (halte.Count >= 2) _aufzuege.Add(new Aufzug(halte));
        }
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
            foreach (var auf in _aufzuege.Where(x => x.Halte.Any(h => h.Stockwerk == a.Stockwerk && a.Enthaelt(h.XM))))
                foreach (var h in auf.Halte)
                    if (AbschnittBei(h.Stockwerk, h.XM) is { } ziel && _erreichbar.Add(ziel)) offen.Enqueue(ziel);
            // Keller (Bauplan 0.7b): Eine Treppe im Keller führt hinauf ins Erdgeschoss; vom Gelände geht es dort hinunter.
            foreach (var t in _treppen.Where(t => t.Stockwerk + 1 == a.Stockwerk && t.Stockwerk < 0))
                if (AbschnittBei(t.Stockwerk, t.XM) is { } unten && _erreichbar.Add(unten)) offen.Enqueue(unten);
        }
    }
}
