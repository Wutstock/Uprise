namespace Uprise.Core.Versorgung;

/// <summary>Ein Raum, der aus dem Netz versorgt werden will: wo er anschliessen kann und wie viel er braucht.</summary>
public sealed record Verbraucher(int Id, IReadOnlyList<Anschluss> Anschlusspunkte, double Bedarf);

/// <summary>
/// Ein Startpunkt des Netzes: der Hausanschluss oder ein Raum, der selbst einspeist wie die Trafostation (Paket Stromnetz).
/// Laeuft an keinem seiner Anschluesse eine Leitung, zaehlt er nicht.
/// </summary>
public sealed record Startpunkt(IReadOnlyList<Anschluss> Anschlusspunkte)
{
    public static Startpunkt Haus(Punkt ort) => new(new[] { new Anschluss(ort, 0) });

    /// <summary>Die Leitungen, die hier beginnen oder vorbeilaufen.</summary>
    internal IEnumerable<Leitung> Leitungen(Leitungsnetz netz) => Anschlusspunkte.SelectMany(a => a.LeitungId == 0
        ? netz.Leitungen.Where(l => l.Enthaelt(a.Punkt)) : netz.Finde(a.LeitungId) is { } l ? new[] { l } : Array.Empty<Leitung>());

    internal IEnumerable<Knoten> Knoten(Leitungsnetz netz) => Leitungen(netz).Any() ? Anschlusspunkte.Select(netz.KnotenVon) : Array.Empty<Knoten>();
}

/// <summary>
/// Last je Leitung und Versorgung je Raum fuer ein Medium (Bauplan 0.5, Abschnitte 5.4 und 5.5).
/// Last eines Stuecks = Summe aller Raeume dahinter; Auslastung = Last / Kapazitaet; der Hausanschluss zaehlt mit.
/// </summary>
public sealed class Lastergebnis
{
    /// <summary>Kennung des Hausanschlusses in <see cref="Ueberlastet"/> und bei Sicherungen.</summary>
    public const int HausanschlussId = 0;

    public required IReadOnlyDictionary<int, double> Last { get; init; }
    public required IReadOnlyDictionary<int, double> Auslastung { get; init; }
    public required double HausanschlussLast { get; init; }
    public required double HausanschlussAuslastung { get; init; }
    /// <summary>Je Raum 0–1: wie viel von seinem Bedarf ankommt (0 = nicht angeschlossen oder Sicherung raus).</summary>
    public required IReadOnlyDictionary<int, double> Anteil { get; init; }
    internal Wegbaum Baum { get; init; } = null!;
    /// <summary>Je angeschlossenem Raum sein Anschlusspunkt im Netz.</summary>
    internal IReadOnlyDictionary<int, Knoten> Knoten { get; init; } = new Dictionary<int, Knoten>();
    /// <summary>Leitungen (und <see cref="HausanschlussId"/>) mit mehr als 100 %, gerechnet ohne ausgeloeste Sicherungen.</summary>
    public required IReadOnlySet<int> Ueberlastet { get; init; }

    public bool Angeschlossen(int raumId) => Knoten.ContainsKey(raumId);

    /// <summary>
    /// Fertige Leitungen, die mit dem Hausanschluss verbunden sind (Normans Test 0.8, T-189). Alle anderen liegen „tot“ da:
    /// kein Strom/Wasser darin, auch wenn sie bis an einen Raum reichen. Die Ansicht zeigt sie blass mit Lücke.
    /// </summary>
    public IReadOnlySet<int> AmNetz { get; init; } = new HashSet<int>();

    public int AnzahlAngeschlossen => Knoten.Count;

    /// <summary>Wo der Raum am Netz hängt (Punkt auf der Leitung), für die Stichleitung in der Ansicht (T-81).</summary>
    public Punkt? Anschluss(int raumId) => Knoten.TryGetValue(raumId, out var k) ? k.Punkt : null;

    /// <summary>Die Leitungen auf dem Weg des Raums zum Hausanschluss (leer, wenn nicht angeschlossen).</summary>
    public IReadOnlyList<int> Weg(int raumId) => _teile.Count > 0
        ? _teile.FirstOrDefault(t => t.Angeschlossen(raumId))?.Weg(raumId) ?? Array.Empty<int>() : Knoten.TryGetValue(raumId, out var k)
        ? Baum.Weg(k).Select(s => s.LeitungId).Distinct().ToList() : Array.Empty<int>();

    private IReadOnlyList<Lastergebnis> _teile = Array.Empty<Lastergebnis>();

    /// <summary>Mehrere getrennte Netze (Zentralheizung: je Kessel eins, Strom: Trafostation ohne Kabel zum Haus) zu einem Ergebnis für Ansicht und Auskunft.</summary>
    internal static Lastergebnis Zusammen(IReadOnlyList<Lastergebnis> netze, IEnumerable<int> leitungen, IEnumerable<int> raeume)
    {
        var ids = leitungen.ToList();
        return new Lastergebnis
        {
            _teile = netze,
            Last = ids.ToDictionary(id => id, id => netze.Select(n => n.Last.GetValueOrDefault(id)).DefaultIfEmpty(0).Max()),
            Auslastung = ids.ToDictionary(id => id, id => netze.Select(n => n.Auslastung.GetValueOrDefault(id)).DefaultIfEmpty(0).Max()),
            HausanschlussLast = netze.Sum(n => n.HausanschlussLast),
            HausanschlussAuslastung = netze.Select(n => n.HausanschlussAuslastung).DefaultIfEmpty(0).Max(),
            Anteil = raeume.Distinct().ToDictionary(id => id, id => netze.Select(n => n.Anteil.GetValueOrDefault(id)).DefaultIfEmpty(0).Max()),
            Knoten = netze.SelectMany(n => n.Knoten).GroupBy(k => k.Key).ToDictionary(g => g.Key, g => g.First().Value),
            Ueberlastet = netze.SelectMany(n => n.Ueberlastet).ToHashSet(),
            AmNetz = netze.SelectMany(n => n.AmNetz).ToHashSet(),
        };
    }
}

/// <summary>
/// Rechnet ein Netz durch (Bauplan 0.5, Abschnitt 5.4/5.5; Ziel unter 5 ms bei 1.000 Stuecken). Strom: hinter einer
/// ausgeloesten Sicherung kommt nichts an. Wasser: hinter einem ueberlasteten Stueck „troepfelt“ es (Kapazitaet / Last).
/// Wird nur gerechnet, wenn sich Netz oder Raeume aendern (Aufrufer entscheidet).
/// </summary>
public static class Lastrechnung
{
    public static Lastergebnis Rechne(Medium medium, IEnumerable<Leitung> leitungen, Punkt hausanschluss, double hausKapazitaet,
        Func<Leitung, double> kapazitaet, IReadOnlyList<Verbraucher> verbraucher, IReadOnlySet<int>? sicherungenRaus = null) =>
        Rechne(medium, leitungen, hausanschluss, new[] { Startpunkt.Haus(hausanschluss) }, hausKapazitaet, kapazitaet, verbraucher, sicherungenRaus);

    /// <summary>
    /// Dasselbe mit mehreren Startpunkten eines zusammenhaengenden Netzes: Jeder Raum haengt am naechsten Startpunkt, die
    /// Kabel tragen nur die Last bis dorthin. <paramref name="netzKapazitaet"/> ist, was alle Startpunkte zusammen liefern.
    /// </summary>
    public static Lastergebnis Rechne(Medium medium, IEnumerable<Leitung> leitungen, Punkt hausanschluss, IReadOnlyList<Startpunkt> startpunkte,
        double netzKapazitaet, Func<Leitung, double> kapazitaet, IReadOnlyList<Verbraucher> verbraucher, IReadOnlySet<int>? sicherungenRaus = null)
    {
        double hausKapazitaet = netzKapazitaet;
        sicherungenRaus ??= new HashSet<int>();
        var netz = new Leitungsnetz(leitungen, hausanschluss, verbraucher.SelectMany(v => v.Anschlusspunkte));
        var amStart = startpunkte.SelectMany(s => s.Leitungen(netz)).Select(l => l.Id).ToHashSet();
        var baum = netz.Wege(startpunkte.SelectMany(s => s.Knoten(netz)));
        var kap = netz.Leitungen.ToDictionary(l => l.Id, kapazitaet);

        // Je Raum der naechste erreichbare Anschluss; bei Gleichstand das kuerzere Kabel (so teilt sich das Startmotel auf).
        var knotenVon = new Dictionary<int, Knoten>();
        if (amStart.Count > 0)
            foreach (var v in verbraucher)
            {
                Knoten? best = null;
                double bestLaenge = double.MaxValue;
                foreach (var a in v.Anschlusspunkte)
                {
                    var k = netz.KnotenVon(a);
                    if (!baum.Erreichbar(k)) continue;
                    double laenge = netz.Finde(a.LeitungId)?.LaengeMeter ?? 0;
                    int d = baum.Abstand(k), bd = best is { } b0 ? baum.Abstand(b0) : int.MaxValue;
                    if (d < bd || d == bd && laenge < bestLaenge)
                    {
                        best = k;
                        bestLaenge = laenge;
                    }
                }
                if (best is { } b) knotenVon[v.Id] = b;
            }

        // Last: Bedarf am Knoten, dann von aussen nach innen zum Vorgaenger aufsummieren (Teilbaum-Summen).
        var reihenfolge = baum.NachAbstand().ToList();
        var knotenLast = new Dictionary<Knoten, double>();
        foreach (var v in verbraucher)
            if (knotenVon.TryGetValue(v.Id, out var k)) knotenLast[k] = knotenLast.GetValueOrDefault(k) + v.Bedarf;
        var last = netz.Leitungen.ToDictionary(l => l.Id, _ => 0.0);
        for (int i = reihenfolge.Count - 1; i >= 0; i--)
        {
            var knoten = reihenfolge[i];
            if (baum.Vorgaenger(knoten) is not { } vor) continue;
            double l = knotenLast.GetValueOrDefault(knoten);
            if (l <= 0) continue;
            knotenLast[vor.Von] = knotenLast.GetValueOrDefault(vor.Von) + l;
            last[vor.LeitungId] = Math.Max(last[vor.LeitungId], l); // staerkstes Teilstueck der Leitung
        }
        var auslastung = last.ToDictionary(x => x.Key, x => kap[x.Key] <= 0 ? 0 : x.Value / kap[x.Key]);
        double hausLast = verbraucher.Where(v => knotenVon.ContainsKey(v.Id)).Sum(v => v.Bedarf);
        double hausAus = hausKapazitaet <= 0 ? 0 : hausLast / hausKapazitaet;
        var ueber = auslastung.Where(x => x.Value > 1 + 1e-9).Select(x => x.Key).ToHashSet();
        if (hausAus > 1 + 1e-9) ueber.Add(Lastergebnis.HausanschlussId);

        // Was ankommt, von innen nach aussen: Strom 0 hinter einer ausgeloesten Sicherung, Wasser Kapazitaet / Last.
        // Norman 12.12.2026 (R17-2): Reicht der Hausanschluss nicht, fliegt nicht mehr die Hauptsicherung (alles dunkel),
        // sondern nur die Räume am Ende der Leitung bleiben ohne Strom (siehe unten).
        bool hausRaus = false;
        var knotenAnteil = new Dictionary<Knoten, double>();
        foreach (var knoten in reihenfolge)
        {
            if (baum.Vorgaenger(knoten) is not { } vor)
            {
                knotenAnteil[knoten] = hausRaus ? 0 : medium == Medium.Wasser && hausAus > 1 ? 1 / hausAus : 1;
                continue;
            }
            double a = knotenAnteil[vor.Von];
            if (medium != Medium.Wasser) { if (sicherungenRaus.Contains(vor.LeitungId)) a = 0; }
            else
            {
                double l = knotenLast.GetValueOrDefault(knoten);
                if (l > kap[vor.LeitungId]) a = Math.Min(a, kap[vor.LeitungId] / l);
            }
            knotenAnteil[knoten] = a;
        }
        var anteil = verbraucher.ToDictionary(v => v.Id, v => knotenVon.TryGetValue(v.Id, out var k) ? knotenAnteil[k] : 0);
        if (medium != Medium.Wasser && ueber.Count > 0) NahZuerst(verbraucher, knotenVon, baum, hausKapazitaet, kap, anteil);

        return new Lastergebnis
        {
            Last = last,
            Auslastung = auslastung,
            HausanschlussLast = hausLast,
            HausanschlussAuslastung = hausAus,
            Anteil = anteil,
            Baum = baum,
            Knoten = knotenVon,
            Ueberlastet = ueber,
            AmNetz = reihenfolge.Select(k => baum.Vorgaenger(k)?.LeitungId ?? 0).Where(id => id != 0).Concat(amStart).ToHashSet(),
        };
    }

    /// <summary>
    /// Zu wenig Strom (R17-2, Norman 12.12.2026): Statt dass eine Sicherung alles dahinter abschaltet, bekommen die Räume nah
    /// am Hausanschluss zuerst Strom, solange Hausanschluss und jedes Kabel auf ihrem Weg noch reichen; wer dann nicht mehr
    /// passt (meist am Ende der Leitung), bleibt dunkel. Bei gleichem Abstand zuerst der ältere Raum (kleinere Nummer).
    /// </summary>
    private static void NahZuerst(IReadOnlyList<Verbraucher> verbraucher, IReadOnlyDictionary<int, Knoten> knotenVon, Wegbaum baum,
        double hausKapazitaet, IReadOnlyDictionary<int, double> kap, Dictionary<int, double> anteil)
    {
        double hausRest = hausKapazitaet;
        var rest = kap.ToDictionary(x => x.Key, x => x.Value);
        foreach (var v in verbraucher.Where(v => knotenVon.ContainsKey(v.Id)).OrderBy(v => baum.Abstand(knotenVon[v.Id])).ThenBy(v => v.Id))
        {
            if (anteil[v.Id] <= 0) continue;
            var weg = new List<int>();
            var k = knotenVon[v.Id];
            while (baum.Vorgaenger(k) is { } vor)
            {
                weg.Add(vor.LeitungId);
                k = vor.Von;
            }
            if (v.Bedarf <= hausRest + 1e-9 && weg.All(id => v.Bedarf <= rest[id] + 1e-9))
            {
                hausRest -= v.Bedarf;
                foreach (int id in weg.Distinct()) rest[id] -= v.Bedarf;
            }
            else anteil[v.Id] = 0;
        }
    }
}
