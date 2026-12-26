using Uprise.Core.Welt;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Rechnet die Zentralheizung durch (Paket Heizarten, Norman 26.12.2026). Anders als Strom und Wasser beginnt das Netz nicht am
/// Hausanschluss, sondern an jedem laufenden Kessel. Getrennte Rohrnetze mit eigenem Kessel zählen je für sich; hängen mehrere
/// Kessel an einem Netz, addiert sich ihre Leistung. Reicht sie nicht, bleiben die hintersten Heizkörper kalt.
/// </summary>
public static class Waermenetz
{
    /// <param name="kessel">Laufende Kesselräume mit ihrer Leistung in kW.</param>
    /// <param name="heizkoerper">Räume mit Heizkörper am Rohr und ihrem Bedarf in kW.</param>
    /// <param name="rohre">Fertige Heizungsrohre.</param>
    /// <returns>Das zusammengefasste Ergebnis aller Netze und die Leistung der angeschlossenen Kessel.</returns>
    public static (Lastergebnis Ergebnis, double LeistungKw) Rechne(IReadOnlyList<(Raum Raum, double Kw)> kessel,
        IReadOnlyList<(Raum Raum, double Kw)> heizkoerper, IReadOnlyList<Leitung> rohre, Func<Leitung, double> kapazitaet, int raumhoeheM)
    {
        var verbraucher = heizkoerper.Concat(kessel.Select(k => (k.Raum, Kw: 0.0)))
            .Select(v => new Verbraucher(v.Raum.Id, Anschlusspruefung.Anschlusspunkte(v.Raum, raumhoeheM, rohre), v.Kw)).ToList();
        var netze = new List<Lastergebnis>();
        double leistung = 0;
        foreach (var (raum, kw) in kessel)
        {
            if (netze.Any(n => n.Angeschlossen(raum.Id))) continue; // hängt schon an einem gerechneten Netz
            var wurzel = Wurzel(raum, kw, verbraucher, rohre, kapazitaet);
            if (wurzel is not { } ort) continue;
            var allein = Rechnen(ort, kw);
            double gesamt = kessel.Where(k => allein.Angeschlossen(k.Raum.Id)).Sum(k => k.Kw);
            netze.Add(gesamt > kw ? Rechnen(ort, gesamt) : allein);
            leistung += gesamt;
        }
        return (Lastergebnis.Zusammen(netze, rohre.Select(l => l.Id), verbraucher.Select(v => v.Id)), leistung);

        Lastergebnis Rechnen(Punkt ort, double kw) => Lastrechnung.Rechne(Medium.Waerme, rohre, ort, kw, kapazitaet, verbraucher);
    }

    /// <summary>Wo der Kessel ins Rohrnetz geht: der Anschluss, über den er die meisten Räume erreicht.</summary>
    private static Punkt? Wurzel(Raum raum, double kw, IReadOnlyList<Verbraucher> verbraucher, IReadOnlyList<Leitung> rohre, Func<Leitung, double> kapazitaet)
    {
        var orte = verbraucher.First(v => v.Id == raum.Id && v.Bedarf <= 0).Anschlusspunkte.Select(a => a.Punkt).Distinct().ToList();
        if (orte.Count <= 1) return orte.Count == 0 ? null : orte[0];
        return orte.MaxBy(o => Lastrechnung.Rechne(Medium.Waerme, rohre, o, kw, kapazitaet, verbraucher).AnzahlAngeschlossen);
    }
}
