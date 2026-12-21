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
    string Farbe,
    bool Keller = false,
    bool OhneZugang = false,
    string? Forschung = null)
{
    /// <summary>Nur unter der Erde (Tiefgarage, Paket Welt und Untergrund Teil E).</summary>
    public bool NurKeller { get; init; }

    /// <summary>Braucht einen Weg für Gäste und Personal? Technikräume laufen von selbst (Normans Test 0.7b, N8).</summary>
    public bool BrauchtZugang => !OhneZugang;

    /// <summary>Darf in den Keller (Stockwerk −1, Bauplan 0.7b Annahme N2): Technikraum, Abstellraum, Treppe, Flur.</summary>
    public bool KellerErlaubt => Keller;

    public bool IstTreppe => Id == "treppe";

    /// <summary>Ein Stück Aufzugsschacht auf einem Stockwerk (Bauplan 0.9 Teil A).</summary>
    public bool IstAufzug => Id == "aufzug";

    public bool IstZimmer => Gruppe == "zimmer";

    /// <summary>Treppe, Flur (später Aufzug): steht im Baumenü unter „Wege“, nicht bei den Räumen (Norman 09.12.2026).</summary>
    public bool IstWeg => Gruppe == "wege";
}
