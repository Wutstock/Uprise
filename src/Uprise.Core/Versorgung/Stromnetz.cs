namespace Uprise.Core.Versorgung;

/// <summary>
/// Strom mit mehreren Startpunkten (Paket Stromnetz, Norman 26.12.2026 N-1): der Hausanschluss und jede Trafostation. Sind sie
/// durch Kabel verbunden, liefern sie gemeinsam, und jeder Raum hängt am nächsten Startpunkt. Sonst zählt jedes Netz für sich.
/// Eine Trafostation verbindet alle Kabel, die an ihr vorbeilaufen. Ohne Trafostation ändert sich nichts.
/// </summary>
public sealed class Stromnetz
{
    private readonly IReadOnlyList<Leitung> _kabel;
    private readonly Func<Leitung, double> _kapazitaet;
    private readonly IReadOnlyList<Verbraucher> _raeume;
    private readonly Punkt _haus;

    /// <param name="raeume">Alle Räume am Strom, auch die Erzeuger (mit Bedarf 0).</param>
    public Stromnetz(Punkt hausanschluss, IReadOnlyList<Leitung> kabel, Func<Leitung, double> kapazitaet, IReadOnlyList<Verbraucher> raeume)
    {
        _haus = hausanschluss;
        _kabel = kabel;
        _kapazitaet = kapazitaet;
        _raeume = raeume;
    }

    /// <param name="hausKw">Was der Hausanschluss liefert.</param>
    /// <param name="erzeugerKw">Je einspeisendem Raum seine Leistung (Generator, Trafostation).</param>
    /// <param name="stationen">Welche dieser Räume eigene Startpunkte sind (Trafostationen).</param>
    /// <returns>Das Ergebnis aller Netze und die Leistung der angeschlossenen Erzeuger.</returns>
    public (Lastergebnis Ergebnis, double ErzeugerKw) Rechne(double hausKw, IReadOnlyDictionary<int, double> erzeugerKw, IReadOnlySet<int> stationen,
        IReadOnlySet<int> sicherungenRaus)
    {
        var netze = new List<Lastergebnis>();
        var offen = _raeume;
        double dazu = 0;
        // Eigene Netze der Stationen zuerst: Räume, die beide Netze berühren, entlasten so den Hausanschluss.
        foreach (var (startpunkte, mitHaus) in Gruppen(stationen).OrderBy(g => g.MitHaus))
        {
            double haus = mitHaus ? hausKw : 0;
            var e = Rechne(startpunkte, haus, offen, sicherungenRaus);
            double mehr = erzeugerKw.Where(x => e.Angeschlossen(x.Key)).Sum(x => x.Value);
            if (mehr > 0) e = Rechne(startpunkte, haus + mehr, offen, sicherungenRaus);
            dazu += mehr;
            netze.Add(e);
            offen = offen.Where(v => !e.Angeschlossen(v.Id) || e.Anteil[v.Id] <= 0).ToList();
        }
        return (netze.Count == 1 ? netze[0] : Lastergebnis.Zusammen(netze, _kabel.Select(l => l.Id), _raeume.Select(v => v.Id)), dazu);
    }

    private Lastergebnis Rechne(IReadOnlyList<Startpunkt> startpunkte, double kw, IReadOnlyList<Verbraucher> raeume, IReadOnlySet<int> raus) =>
        Lastrechnung.Rechne(Medium.Strom, _kabel, _haus, startpunkte, kw, _kapazitaet, raeume, raus);

    /// <summary>Welche Startpunkte hängen zusammen? Das Netz mit dem Hausanschluss gibt es immer.</summary>
    private IEnumerable<(IReadOnlyList<Startpunkt> Startpunkte, bool MitHaus)> Gruppen(IReadOnlySet<int> stationen)
    {
        var offen = _raeume.Where(v => stationen.Contains(v.Id) && v.Anschlusspunkte.Count > 0).Select(v => new Startpunkt(v.Anschlusspunkte)).ToList();
        if (offen.Count == 0) return new[] { ((IReadOnlyList<Startpunkt>)new[] { Startpunkt.Haus(_haus) }, true) };
        var netz = new Leitungsnetz(_kabel, _haus, _raeume.SelectMany(v => v.Anschlusspunkte));
        var gruppen = new List<(IReadOnlyList<Startpunkt>, bool)> { (Sammeln(Startpunkt.Haus(_haus), offen, netz), true) };
        while (offen.Count > 0)
        {
            var erste = offen[0];
            offen.RemoveAt(0);
            gruppen.Add((Sammeln(erste, offen, netz), false));
        }
        return gruppen;
    }

    /// <summary>Nimmt aus <paramref name="offen"/> alle Stationen, die von hier aus über Kabel (auch über andere Stationen) erreichbar sind.</summary>
    private static IReadOnlyList<Startpunkt> Sammeln(Startpunkt erster, List<Startpunkt> offen, Leitungsnetz netz)
    {
        var gruppe = new List<Startpunkt> { erster };
        while (true)
        {
            var baum = netz.Wege(gruppe.SelectMany(s => s.Knoten(netz)));
            var neu = offen.Where(s => s.Knoten(netz).Any(baum.Erreichbar)).ToList();
            if (neu.Count == 0) return gruppe;
            gruppe.AddRange(neu);
            offen.RemoveAll(neu.Contains);
        }
    }
}
