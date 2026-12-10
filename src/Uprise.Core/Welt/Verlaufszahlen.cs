using Uprise.Core.Belegschaft;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Ein Wert je Spieltag fuer ein Liniendiagramm.</summary>
public sealed record Tagespunkt(int Tag, double Wert);

/// <summary>Eine Linie im Diagramm: Name fuer die Legende und die Punkte, nach Tag sortiert.</summary>
public sealed record Datenreihe(string Name, IReadOnlyList<Tagespunkt> Punkte);

/// <summary>Ein Stueck im Kuchendiagramm (immer positiv). Farbe = feste Nummer der Sache (Buchungsgruppe, Rolle), damit
/// eine Sache immer dieselbe Farbe hat, egal wie gross sie gerade ist; -1 = „Sonstiges“ (grau).</summary>
public sealed record Anteil(string Name, double Wert, int Farbe = -1);

/// <summary>
/// Zahlen fuer die Grafiken der Verwaltung (Norman 10.12.2026, R13-1, T-92): Einnahmen und Ausgaben je Tag,
/// wofuer das Geld weggeht, Belegung und Zufriedenheit je Tag, Lohnkosten je Aufgabe.
/// Rechnet nur aus vorhandenen Daten; zeichnen tut die Oberflaeche.
/// </summary>
public static class Verlaufszahlen
{
    /// <summary>So viele abgeschlossene Tage zeigen die Verlaufsgrafiken.</summary>
    public const int Tage = 14;

    /// <summary>Im Kuchen hoechstens so viele Stuecke; der Rest wird „Sonstiges“.</summary>
    public const int HoechstensStuecke = 6;

    /// <summary>Zeitraum: die letzten <see cref="Tage"/> fertigen Tage vor heute (heute laeuft noch).</summary>
    public static (int Von, int Bis) Zeitraum(int heute) => (Math.Max(1, heute - Tage), heute - 1);

    /// <summary>Einnahmen und Ausgaben je Tag, beide positiv. Kredit aufnehmen und tilgen zaehlt nicht (wie in der GuV).</summary>
    public static (Datenreihe Einnahmen, Datenreihe Ausgaben) GeldJeTag(Kasse kasse, int von, int bis)
    {
        var rein = new List<Tagespunkt>();
        var raus = new List<Tagespunkt>();
        for (int tag = von; tag <= bis; tag++)
        {
            rein.Add(new Tagespunkt(tag, kasse.Summe(tag, tag, b => b.Gruppe != Buchungsgruppe.Finanzierung && b.Betrag > 0)));
            raus.Add(new Tagespunkt(tag, -kasse.Summe(tag, tag, b => b.Gruppe != Buchungsgruppe.Finanzierung && b.Betrag < 0)));
        }
        return (new Datenreihe(T("Einnahmen"), rein), new Datenreihe(T("Ausgaben"), raus));
    }

    /// <summary>Wofuer das Geld weggeht: die Aufwendungen der GuV, groesste zuerst.</summary>
    public static IReadOnlyList<Anteil> Ausgabenanteile(Kasse kasse, int von, int bis) =>
        Zusammenfassen(Ausgabengruppen.Select((g, i) =>
            new Anteil(Gewinnrechnung.Name(g, false), -kasse.Summe(von, bis, b => b.Gruppe == g && b.Betrag < 0), i)));

    /// <summary>Alle Gruppen ausser Kredit aufnehmen/tilgen, in fester Reihenfolge (= Farbnummer).</summary>
    private static readonly Buchungsgruppe[] Ausgabengruppen =
        Enum.GetValues<Buchungsgruppe>().Where(g => g != Buchungsgruppe.Finanzierung).ToArray();

    /// <summary>Belegung je Tag in Prozent (belegte Zimmer in der Nacht / vorhandene Zimmer). Tage ohne Zimmer fehlen.</summary>
    public static Datenreihe BelegungJeTag(IEnumerable<Belegungstag> belegung, int von, int bis) =>
        new(T("Belegung"), belegung.Where(b => b.Tag >= von && b.Tag <= bis && b.Zimmer > 0)
            .OrderBy(b => b.Tag).Select(b => new Tagespunkt(b.Tag, 100.0 * b.Belegt / b.Zimmer)).ToList());

    /// <summary>Durchschnittliche Zufriedenheit (0–100) der Gaeste, die an dem Tag abgereist sind. Tage ohne Abreise fehlen.</summary>
    public static Datenreihe ZufriedenheitJeTag(IEnumerable<Stimme> stimmen, int von, int bis) =>
        new(T("Zufriedenheit"), stimmen.Where(s => s.Tag >= von && s.Tag <= bis).GroupBy(s => s.Tag).OrderBy(g => g.Key)
            .Select(g => new Tagespunkt(g.Key, g.Average(s => s.Zufriedenheit))).ToList());

    /// <summary>Lohnkosten je Tag, nach Aufgabe (Rolle) zusammengezaehlt.</summary>
    public static IReadOnlyList<Anteil> LohnJeAufgabe(IEnumerable<Mitarbeiter> team, Personalregeln regeln) =>
        Zusammenfassen(team.GroupBy(m => m.Rolle).Select(g => new Anteil(regeln.Rolle(g.Key).Name, g.Sum(m => m.LohnJeTag),
            regeln.Rollen.ToList().FindIndex(r => r.Id == g.Key))));

    /// <summary>Groesste zuerst; ab dem <see cref="HoechstensStuecke"/>. Stueck wird alles zu „Sonstiges“. Nullen fallen weg.</summary>
    public static IReadOnlyList<Anteil> Zusammenfassen(IEnumerable<Anteil> anteile)
    {
        var sortiert = anteile.Where(a => a.Wert > 0).OrderByDescending(a => a.Wert).ToList();
        if (sortiert.Count <= HoechstensStuecke) return sortiert;
        var vorne = sortiert.Take(HoechstensStuecke - 1).ToList();
        vorne.Add(new Anteil(T("Sonstiges"), sortiert.Skip(HoechstensStuecke - 1).Sum(a => a.Wert)));
        return vorne;
    }
}
