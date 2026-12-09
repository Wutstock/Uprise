using Uprise.Core.Welt;

namespace Uprise.Core.Geld;

/// <summary>
/// Bericht einer Jahreszeit oder eines Jahres (<see cref="Jahreszeit"/> null = Jahresabschluss; Bauplan 0.4, Abschnitt 10).
/// Summen je Gruppe; Belegung und Bewertung kommen mit Teil E dazu.
/// </summary>
public sealed record Bericht(
    int Jahr,
    Jahreszeit? Jahreszeit,
    int VonTag,
    int BisTag,
    IReadOnlyDictionary<Buchungsgruppe, double> Summen,
    double Kontostand,
    double Schuld)
{
    public double Einnahmen => Summen.Where(s => s.Key != Buchungsgruppe.Finanzierung && s.Value > 0).Sum(s => s.Value);

    public double Ausgaben => -Summen.Where(s => s.Key != Buchungsgruppe.Finanzierung && s.Value < 0).Sum(s => s.Value);

    public double Gewinn => Einnahmen - Ausgaben;
}
