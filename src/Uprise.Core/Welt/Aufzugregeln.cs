namespace Uprise.Core.Welt;

/// <summary>
/// Zahlen für den Aufzug (Bauplan 0.9 Teil A/B, Annahme Q1; Werte in <c>Daten/raumarten.json</c> „aufzug“):
/// Grundpreis für Antrieb und Kabine am Schachtfuß (dazu je Stockwerk der Ausbaupreis der Raumart), Wegmeter fürs Warten
/// und je Stockwerk der Fahrt, Fahrgäste je Fahrt und Minuten je Fahrt.
/// </summary>
public sealed record Aufzugregeln(double GrundEuro, double WarteWegmeter, double JeStockwerkWegmeter, int PersonenJeFahrt, double MinutenJeFahrt)
{
    public static readonly Aufzugregeln Standard = new(900, 4, 1, 4, 2);
}
