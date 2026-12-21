using Uprise.Core.Welt;

namespace Uprise.Core.Geld;

/// <summary>
/// Gewinn oder Verlust je Raum und Tag fuer die Geld-Ansicht (Bauplan 0.4, Abschnitt 14): Mittel der letzten bis zu 7 ganzen
/// Tage aus den Buchungen mit diesem Raum, ohne Bau und Reparatur (Gruppe Bau). Am ersten Tag gibt es noch nichts Gebuchtes; dann zaehlen die
/// voraussichtlichen Kosten.
/// </summary>
public static class Raumbilanz
{
    public const int Tage = 7;

    public static IReadOnlyDictionary<int, double> JeTag(Kasse kasse, Betriebskosten kosten, IEnumerable<Raum> raeume, int heute)
    {
        // R28-1: Tag 1 beginnt erst um 8 Uhr und ist nur zum Teil gebucht → zählt nur, solange es keinen ganzen Tag gibt.
        int bis = heute - 1, von = Math.Max(bis >= 2 ? 2 : 1, bis - Tage + 1), anzahl = bis - von + 1;
        var ergebnis = new Dictionary<int, double>();
        foreach (var r in raeume.Where(r => !r.ImBau))
            ergebnis[r.Id] = anzahl <= 0
                ? -kosten.Raumkosten(r)
                : kasse.Summe(von, bis, b => b.RaumId == r.Id && b.Gruppe != Buchungsgruppe.Bau) / anzahl;
        return ergebnis;
    }

    /// <summary>
    /// Hochrechnung fuer heute je Raum, nach derselben Rechnung wie die Kopfleiste (Normans Test 0.6, 11.12.2026, T-103):
    /// was die Gaeste in diesem Zimmer je Nacht zahlen, minus laufende Kosten und Kosten der belegten Nacht.
    /// </summary>
    public static IReadOnlyDictionary<int, double> Heute(Spielwelt w)
    {
        var belegt = w.Gaeste.BelegteZimmer;
        var ergebnis = new Dictionary<int, double>();
        foreach (var r in w.Raumplan.Raeume.Where(r => !r.ImBau))
        {
            double ein = w.Gaeste.Gaeste.Where(g => g.ZimmerId == r.Id).Sum(g => g.PreisJeNacht);
            double nacht = belegt.Contains(r.Id) ? w.Betriebskosten.Nachtkosten(new[] { r }).Where(p => p.RaumId == r.Id).Sum(p => p.Betrag) : 0;
            ergebnis[r.Id] = ein - w.Betriebskosten.Raumkosten(r) - nacht;
        }
        return ergebnis;
    }
}
