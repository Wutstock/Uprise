namespace Uprise.Core.Welt;

/// <summary>Eine Raumart mit ihren Zahlen (Bauplan 0.4, Abschnitt 7.1; Werte in <c>Daten/raumarten.json</c>).</summary>
public sealed record Raumart(
    string Id,
    string Name,
    string Gruppe,
    int MinBreiteM,
    double AusbauEuro,
    double FensterEuro,
    double AusbauStunden,
    double NutzlastKgM2,
    bool BrauchtFenster,
    string Farbe)
{
    public bool IstTreppe => Id == "treppe";

    public bool IstZimmer => Gruppe == "zimmer";

    /// <summary>Treppe, Flur (später Aufzug): steht im Baumenü unter „Wege“, nicht bei den Räumen (Norman 09.12.2026).</summary>
    public bool IstWeg => Gruppe == "wege";
}
