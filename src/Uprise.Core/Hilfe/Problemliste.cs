using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Hilfe;

/// <summary>Ein Problem fuer die Uebersicht; mit Ort (Meter), wenn es eine Stelle im Turm gibt. Der Schluessel bleibt gleich,
/// solange es dasselbe Problem ist (zum Ausblenden in der <see cref="Warnliste"/>).</summary>
public sealed record Problem(string Text, double? XMeter = null, double? YMeter = null, string Schluessel = "");

/// <summary>
/// Die dringendsten Probleme fuer die Uebersicht der Verwaltung (Bauplan 0.4, Abschnitt 14; UI-Konzept 8), mit Sprung-Knopf.
/// Reihenfolge nach Gefahr: Einsturz, Pleite, Rezeption ohne Personal, kaputte und unerreichbare Raeume, weggeschickte Gaeste, fehlende Baeder,
/// Abnutzung (Annahme H-A8). Jede Art kommt hoechstens einmal vor, damit drei verschiedene Dinge oben stehen.
/// </summary>
public static class Problemliste
{
    public const int Anzahl = 3;
    public const double AbnutzungAb = 0.4;

    public static IReadOnlyList<Problem> Dringendste(Spielwelt w, int anzahl = Anzahl) => Alle(w).Take(anzahl).ToList();

    /// <summary>Alle Probleme nach Dringlichkeit, je Art hoechstens eines (fuer das Warnsymbol oben, T-45).</summary>
    public static IEnumerable<Problem> Alle(Spielwelt w)
    {
        var plan = w.Raumplan;
        int h = plan.Katalog.RaumhoeheM;
        Problem An(Raum r, string text, string art) => new(text, (r.VonM + r.BisM) / 2.0, r.BodenM(h) + h / 2.0, $"{art}:{r.Id}");

        if (w.Zeit.Gewarnt.Select(w.Bauwerk.Finde).OfType<Bauteil>().FirstOrDefault() is { } teil)
            yield return new Problem(T("{0} Nr. {1} ist überlastet und hält nicht mehr lange.", Bauteil.ArtName(teil.Art), teil.Id),
                (teil.Start.XMeter + teil.Ende.XMeter) / 2, (teil.Start.YMeter + teil.Ende.YMeter) / 2, $"ueberlastet:{teil.Id}");
        if (w.Art != Spielart.Motel) yield break;
        if (w.Kasse.ImMinus)
            yield return new Problem(T("Das Konto ist im Minus. Noch {0} Tage, dann ist das Motel pleite.", w.Pleite.RestTage), Schluessel: "minus");
        if (!w.Gaeste.RezeptionDa)
            yield return new Problem(T("Es gibt keine benutzbare Rezeption: Neue Gäste können nicht einchecken."), Schluessel: "rezeption");
        else if (w.Gaeste.Rezeptionskraefte == 0)
            yield return new Problem(T("Niemand arbeitet an der Rezeption: In der Verwaltung unter „Personal“ jemanden einstellen."), Schluessel: "rezeption");
        if (plan.Raeume.FirstOrDefault(r => r.Kaputt) is { } kaputt)
            yield return An(kaputt, T("{0} ist kaputt und bringt nichts. Reparieren lohnt sich.", plan.Katalog[kaputt.ArtId].Name), "kaputt");
        if (plan.Raeume.FirstOrDefault(r => r.Benutzbar && !plan.Erreichbar(r)) is { } weg)
            yield return An(weg, T("{0} ist nicht erreichbar. {1}", plan.Katalog[weg.ArtId].Name, plan.Wegproblem(weg) ?? ""), "unerreichbar");
        // Weitergezogene Gäste sind keine Dauerwarnung mehr, sondern eine kurze Meldung unter ℹ (Norman 10.12.2026, T-94).
        // Steht die Rezeption nachts leer, sagt das die Liste aber weiter, damit man eine zweite Kraft einstellt (T-98).
        if (w.Gaeste.Weitergezogen.GetValueOrDefault(w.Gaeste.RezeptionZuGrund) is > 0 and var nachts)
            yield return new Problem(nachts == 1
                ? T("Heute ist 1 Gast nachts an der leeren Rezeption weitergezogen. Eine zweite Kraft arbeitet nachts.")
                : T("Heute sind {0} Gäste nachts an der leeren Rezeption weitergezogen. Eine zweite Kraft arbeitet nachts.", nachts), Schluessel: "nachts");
        var j = w.Kalender.Jahreszeit;
        if (w.Muell.Ueberlauf(j) > 0 && w.Muell.Stellen.FirstOrDefault() is { } stelle)
            yield return An(stelle, T("Die Sammelstelle ist voll: {0:0} Säcke stehen daneben und stinken. Abstellraum vergrößern oder die Müllabfuhr öfter kommen lassen.",
                Math.Ceiling(w.Muell.Ueberlauf(j))), "muell");
        if (w.Personal.Team.Where(m => w.Stimmungsfolgen.TageVon(m.Id) >= w.Stimmungsfolgen.Regeln.WarnungAbTag)
                .OrderByDescending(m => w.Stimmungsfolgen.TageVon(m.Id)).FirstOrDefault() is { } muede)
            yield return new Problem(T("{0} ist seit {1} Tagen überlastet und kündigt nach {2} Tagen. Eine zweite Kraft würde helfen.", muede.Name,
                w.Stimmungsfolgen.TageVon(muede.Id), w.Stimmungsfolgen.Regeln.KuendigungAbTag), Schluessel: "ueberlastet");
        var mitBad = w.Gaeste.Markt.MitBad();
        var ohneBad = w.Gaeste.Markt.Zimmer.Where(z => !mitBad.Contains(z.Id)).ToList();
        if (ohneBad.Count > 0)
            yield return An(ohneBad[0], T("{0} Zimmer ohne Bad in der Nähe: nur Tiefstpreis.", ohneBad.Count), "ohneBad");
        if (plan.Raeume.Where(r => !r.Kaputt && !r.ImBau && r.Zustand < AbnutzungAb).OrderBy(r => r.Zustand).FirstOrDefault() is { } alt)
            yield return An(alt, T("{0} ist abgenutzt ({1:0} %). Bald reparieren.", plan.Katalog[alt.ArtId].Name, alt.Zustand * 100), "abgenutzt");
    }
}
