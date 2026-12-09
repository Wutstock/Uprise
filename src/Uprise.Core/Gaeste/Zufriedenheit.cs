using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Was ein Gast bei der Abreise bewertet, je Beduerfnis 0–100 (Zahlenpaket 9.2).</summary>
public sealed record Erfuellung(double Komfort, double Ruhe, double Anbindung, double Internet, double Soziales, double Freizeit,
    double Gesundheit, double PreisLeistung);

/// <summary>
/// Zufriedenheit eines Aufenthalts (Bauplan 0.4, Abschnitt 11.3): gewichteter Durchschnitt nach Gaesteklasse. In 0.4 zaehlen
/// Komfort (Zimmerstufe, Groesse, Zustand), Anbindung, Soziales (Imbiss) und Preis-Leistung; Ruhe, Internet, Freizeit und
/// Gesundheit neutral 50. Ohne Bad hoechstens 30.
/// </summary>
public sealed class Zufriedenheit
{
    private readonly Gaesteregeln _regeln;

    public Zufriedenheit(Gaesteregeln regeln) => _regeln = regeln;

    public Erfuellung Erfuellung(Raum zimmer, int extraMeter, double preis, double bereitschaft, int haltestelleStufe, int stellplaetze, bool imbiss)
    {
        double n = _regeln.Neutral;
        var typ = _regeln.ZimmerVon(zimmer.ArtId)!;
        double komfort = Math.Clamp(typ.Komfort + _regeln.KomfortJeMeter * extraMeter, 0, 100) * (0.5 + 0.5 * zimmer.Zustand);
        var a = _regeln.Anbindung;
        double anbindung = Math.Min(100, (haltestelleStufe switch { 0 => a.Ohne, 1 => a.Haltestelle, _ => a.HaltestelleStufe2 })
            + (stellplaetze > 0 ? a.Parkplatz : 0));
        double soziales = imbiss ? _regeln.Soziales.MitImbiss : _regeln.Soziales.OhneImbiss;
        double pl = bereitschaft <= 0 ? 0 : Math.Clamp(50 + 100 * (bereitschaft - preis) / bereitschaft, 0, 100);
        return new Erfuellung(komfort, n, anbindung, n, soziales, n, n, pl);
    }

    /// <param name="ansprueche">Schwierigkeit: Was unter 50 liegt, zieht × so viel ab (Zahlenpaket 12).</param>
    public double Wert(Gaesteklasse klasse, Erfuellung e, bool mangelhaft, double ansprueche = 1)
    {
        double n = _regeln.Neutral;
        double A(double x) => x < n ? Math.Max(0, n - (n - x) * ansprueche) : x;
        e = new Erfuellung(A(e.Komfort), A(e.Ruhe), A(e.Anbindung), A(e.Internet), A(e.Soziales), A(e.Freizeit), A(e.Gesundheit), A(e.PreisLeistung));
        var g = klasse.Gewichte;
        double summe = g.Komfort + g.Ruhe + g.Anbindung + g.Internet + g.Soziales + g.Freizeit + g.Gesundheit + g.PreisLeistung;
        double wert = (g.Komfort * e.Komfort + g.Ruhe * e.Ruhe + g.Anbindung * e.Anbindung + g.Internet * e.Internet + g.Soziales * e.Soziales
            + g.Freizeit * e.Freizeit + g.Gesundheit * e.Gesundheit + g.PreisLeistung * e.PreisLeistung) / Math.Max(1, summe);
        return mangelhaft ? Math.Min(wert, _regeln.MangelhaftHoechstens) : wert;
    }
}
