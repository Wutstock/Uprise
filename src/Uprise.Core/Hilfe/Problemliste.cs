using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Hilfe;

/// <summary>Ein Problem fuer die Uebersicht; mit Ort (Meter), wenn es eine Stelle im Turm gibt.</summary>
public sealed record Problem(string Text, double? XMeter = null, double? YMeter = null);

/// <summary>
/// Die dringendsten Probleme fuer die Uebersicht der Verwaltung (Bauplan 0.4, Abschnitt 14; UI-Konzept 8), mit Sprung-Knopf.
/// Reihenfolge nach Gefahr: Einsturz, Pleite, kaputte und unerreichbare Raeume, weggeschickte Gaeste, fehlende Baeder,
/// Abnutzung (Annahme H-A8). Jede Art kommt hoechstens einmal vor, damit drei verschiedene Dinge oben stehen.
/// </summary>
public static class Problemliste
{
    public const int Anzahl = 3;
    public const double AbnutzungAb = 0.4;

    public static IReadOnlyList<Problem> Dringendste(Spielwelt w, int anzahl = Anzahl) => Alle(w).Take(anzahl).ToList();

    private static IEnumerable<Problem> Alle(Spielwelt w)
    {
        var plan = w.Raumplan;
        int h = plan.Katalog.RaumhoeheM;
        Problem An(Raum r, string text) => new(text, (r.VonM + r.BisM) / 2.0, r.BodenM(h) + h / 2.0);

        if (w.Zeit.Gewarnt.Select(w.Bauwerk.Finde).OfType<Bauteil>().FirstOrDefault() is { } teil)
            yield return new Problem(T("{0} Nr. {1} ist überlastet und hält nicht mehr lange.", Bauteil.ArtName(teil.Art), teil.Id),
                (teil.Start.XMeter + teil.Ende.XMeter) / 2, (teil.Start.YMeter + teil.Ende.YMeter) / 2);
        if (w.Art != Spielart.Motel) yield break;
        if (w.Kasse.ImMinus)
            yield return new Problem(T("Das Konto ist im Minus. Noch {0} Tage, dann ist das Motel pleite.", w.Pleite.RestTage));
        if (plan.Raeume.FirstOrDefault(r => r.Kaputt) is { } kaputt)
            yield return An(kaputt, T("{0} ist kaputt und bringt nichts. Reparieren lohnt sich.", plan.Katalog[kaputt.ArtId].Name));
        if (plan.Raeume.FirstOrDefault(r => r.Benutzbar && !plan.Erreichbar(r)) is { } weg)
            yield return An(weg, T("{0} ist nicht erreichbar: Es fehlt eine Treppe darunter.", plan.Katalog[weg.ArtId].Name));
        if (w.Gaeste.Weitergezogen.Values.Sum() is > 0 and var n)
            yield return new Problem(T("Heute {0} Gäste weitergezogen, meist wegen: {1}.", n,
                w.Gaeste.Weitergezogen.OrderByDescending(x => x.Value).First().Key));
        var mitBad = w.Gaeste.Markt.MitBad();
        var ohneBad = w.Gaeste.Markt.Zimmer.Where(z => !mitBad.Contains(z.Id)).ToList();
        if (ohneBad.Count > 0)
            yield return An(ohneBad[0], T("{0} Zimmer ohne Bad in der Nähe: nur Tiefstpreis.", ohneBad.Count));
        if (plan.Raeume.Where(r => !r.Kaputt && !r.ImBau && r.Zustand < AbnutzungAb).OrderBy(r => r.Zustand).FirstOrDefault() is { } alt)
            yield return An(alt, T("{0} ist abgenutzt ({1:0} %). Bald reparieren.", plan.Katalog[alt.ArtId].Name, alt.Zustand * 100));
    }
}
