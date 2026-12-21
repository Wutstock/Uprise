using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Geld;

/// <summary>Ein Posten der Gewinn- und Verlustrechnung, immer als positiver Betrag.</summary>
public sealed record GuvPosten(string Name, double Euro);

/// <summary>
/// Gewinn- und Verlustrechnung im Buchhaltungsstil (Norman 09.12.2026, R7-2, T-48): links die Erträge, rechts die
/// Aufwendungen, je Buchungsgruppe; darunter das Betriebsergebnis (ohne Bau und Forschung) und das Ergebnis.
/// Kredit aufnehmen und tilgen ist kein Gewinn oder Verlust und steht nicht darin, die Zinsen schon.
/// </summary>
public sealed record Gewinnrechnung(IReadOnlyList<GuvPosten> Ertraege, IReadOnlyList<GuvPosten> Aufwendungen, double Betriebsergebnis)
{
    public double SummeErtraege => Ertraege.Sum(p => p.Euro);
    public double SummeAufwendungen => Aufwendungen.Sum(p => p.Euro);
    public double Ergebnis => SummeErtraege - SummeAufwendungen;

    /// <summary>Gruppen, die nicht zum laufenden Betrieb zaehlen (wie in der Statusleiste, T-24).</summary>
    private static readonly Buchungsgruppe[] Investition = { Buchungsgruppe.Bau, Buchungsgruppe.Forschung };

    public static Gewinnrechnung Erstellen(Kasse kasse, int vonTag, int bisTag)
    {
        var ertraege = new List<GuvPosten>();
        var aufwand = new List<GuvPosten>();
        foreach (var g in Enum.GetValues<Buchungsgruppe>().Where(g => g != Buchungsgruppe.Finanzierung))
        {
            double plus = kasse.Summe(vonTag, bisTag, b => b.Gruppe == g && b.Betrag > 0);
            double minus = -kasse.Summe(vonTag, bisTag, b => b.Gruppe == g && b.Betrag < 0);
            if (g == Buchungsgruppe.Forschung)
            {
                // Normans Test 0.9 Teil 2: Geld für abgebrochene Forschung ist kein Ertrag, es mindert nur die Forschungskosten.
                double netto = plus - minus;
                (plus, minus) = netto >= 0 ? (netto, 0.0) : (0.0, -netto);
            }
            if (plus > 0) ertraege.Add(new GuvPosten(Name(g, true), plus));
            if (minus > 0) aufwand.Add(new GuvPosten(Name(g, false), minus));
        }
        double betrieb = kasse.Summe(vonTag, bisTag, b => b.Gruppe != Buchungsgruppe.Finanzierung && !Investition.Contains(b.Gruppe));
        return new Gewinnrechnung(ertraege, aufwand, betrieb);
    }

    /// <summary>„Zimmererlöse“, „Löhne“ … – Namen wie in einer GuV.</summary>
    internal static string Name(Buchungsgruppe g, bool ertrag) => (g, ertrag) switch
    {
        (Buchungsgruppe.Zimmer, true) => T("Zimmererlöse"),
        (Buchungsgruppe.Imbiss, true) => T("Imbisserlöse"),
        (Buchungsgruppe.Bau, true) => T("Erstattungen aus Abriss"),
        (Buchungsgruppe.Personal, false) => T("Löhne"),
        (Buchungsgruppe.Bau, false) => T("Bau und Reparaturen"),
        (Buchungsgruppe.Kredit, false) => T("Kreditzinsen"),
        (_, true) => T("Sonstige Erträge: {0}", Buchung.GruppenName(g)),
        _ => Buchung.GruppenName(g),
    };
}
