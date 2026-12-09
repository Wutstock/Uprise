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
        int bis = heute - 1, von = Math.Max(1, bis - Tage + 1), anzahl = bis - von + 1;
        var ergebnis = new Dictionary<int, double>();
        foreach (var r in raeume.Where(r => !r.ImBau))
            ergebnis[r.Id] = anzahl <= 0
                ? -kosten.Raumkosten(r)
                : kasse.Summe(von, bis, b => b.RaumId == r.Id && b.Gruppe != Buchungsgruppe.Bau) / anzahl;
        return ergebnis;
    }
}
