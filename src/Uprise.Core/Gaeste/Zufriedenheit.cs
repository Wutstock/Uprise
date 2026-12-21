using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Gaeste;

/// <summary>Was ein Gast bei der Abreise bewertet, je Beduerfnis 0–100 (Zahlenpaket 9.2).</summary>
/// <param name="RuheBerechnet">Ab Stufe 0.6 kommt Ruhe aus dem Lärm (Teil G) statt neutral 50.</param>
/// <param name="GesundheitBerechnet">Ab Stufe 0.6 kommt Gesundheit aus Sauberkeit, Gestank und Raumklima (Teil I).</param>
public sealed record Erfuellung(double Komfort, double Ruhe, double Anbindung, double Internet, double Soziales, double Freizeit,
    double Gesundheit, double PreisLeistung, bool RuheBerechnet = false, bool GesundheitBerechnet = false);

/// <summary>Ein Beduerfnis im Reiter „Zufriedenheit“ (T-47): Wert 0–100, Gewicht der Gaesteklasse, fehlt unter 50;
/// Id fest (komfort, anbindung …) fuer Tipps; <paramref name="ImSpiel"/> false = steht noch neutral auf 50, weil es erst in einer spaeteren Stufe kommt.</summary>
public sealed record Beduerfnisstand(string Id, string Name, double Wert, double Gewicht, bool ImSpiel)
{
    public bool Fehlt => ImSpiel && Wert < 50;
}

/// <summary>
/// Zufriedenheit eines Aufenthalts (Bauplan 0.4, Abschnitt 11.3): gewichteter Durchschnitt nach Gaesteklasse. In 0.4 zaehlen
/// Komfort (Zimmerstufe, Groesse, Zustand), Anbindung, Soziales (Imbiss) und Preis-Leistung; Ruhe, Internet, Freizeit und
/// Gesundheit neutral 50. Ohne Bad hoechstens 30.
/// </summary>
public sealed class Zufriedenheit
{
    private readonly Gaesteregeln _regeln;

    public Zufriedenheit(Gaesteregeln regeln) => _regeln = regeln;

    /// <param name="tiefgarage">Es gibt Stellplätze in einer Tiefgarage (Teil E): zählt bei der Anbindung mehr als der Parkplatz.</param>
    public Erfuellung Erfuellung(Raum zimmer, int extraMeter, double preis, double bereitschaft, int haltestelleStufe, int stellplaetze, bool imbiss,
        bool restaurant = false, bool tiefgarage = false)
    {
        double n = _regeln.Neutral;
        var typ = _regeln.ZimmerVon(zimmer.ArtId)!;
        double komfort = Math.Clamp(typ.Komfort + _regeln.KomfortJeMeter * extraMeter, 0, 100) * (0.5 + 0.5 * zimmer.Zustand);
        var a = _regeln.Anbindung;
        double anbindung = Math.Min(100, (haltestelleStufe switch { 0 => a.Ohne, 1 => a.Haltestelle, _ => a.HaltestelleStufe2 })
            + (tiefgarage ? a.Tiefgarage : stellplaetze > 0 ? a.Parkplatz : 0));
        double soziales = restaurant ? _regeln.Soziales.MitRestaurant : imbiss ? _regeln.Soziales.MitImbiss : _regeln.Soziales.OhneImbiss;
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

    /// <summary>
    /// Die Beduerfnisse einzeln fuer den Reiter „Zufriedenheit“ (Norman 09.12.2026, T-47): wichtigste zuerst (Gewicht der
    /// Gaesteklasse), ohne Klasse in fester Reihenfolge. Ruhe, Internet, Freizeit und Gesundheit kommen erst spaeter.
    /// </summary>
    public static IReadOnlyList<Beduerfnisstand> Punkte(Erfuellung e, Gaesteklasse? klasse = null, bool mitPreisLeistung = true)
    {
        var g = klasse?.Gewichte;
        var liste = new List<Beduerfnisstand>
        {
            new("komfort", T("Komfort"), e.Komfort, g?.Komfort ?? 0, true),
            new("anbindung", T("Anbindung"), e.Anbindung, g?.Anbindung ?? 0, true),
            new("soziales", T("Soziales"), e.Soziales, g?.Soziales ?? 0, true),
            new("ruhe", T("Ruhe"), e.Ruhe, g?.Ruhe ?? 0, e.RuheBerechnet),
            new("internet", T("Internet"), e.Internet, g?.Internet ?? 0, false),
            new("freizeit", T("Freizeit"), e.Freizeit, g?.Freizeit ?? 0, false),
            new("gesundheit", T("Gesundheit"), e.Gesundheit, g?.Gesundheit ?? 0, e.GesundheitBerechnet),
        };
        if (mitPreisLeistung) liste.Insert(3, new("preisleistung", T("Preis-Leistung"), e.PreisLeistung, g?.PreisLeistung ?? 0, true));
        return klasse is null ? liste : liste.OrderByDescending(p => p.ImSpiel).ThenByDescending(p => p.Gewicht).ToList();
    }

    /// <summary>Was dem Gast am meisten fehlt: groesster gewichteter Abstand unter 50 (T-50), sonst null.</summary>
    public static Beduerfnisstand? Dringendstes(IEnumerable<Beduerfnisstand> punkte) =>
        punkte.Where(p => p.Fehlt).OrderByDescending(p => Math.Max(p.Gewicht, 1) * (50 - p.Wert)).FirstOrDefault();
}
