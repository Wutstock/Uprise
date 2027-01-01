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

    /// <summary>Erst ab diesem Stockwerk (Skylobby: 4, Norman R32).</summary>
    public int AbStockwerk { get; init; } = int.MinValue;

    /// <summary>Höchstens bis zu diesem Stockwerk (Trafostation: Erdgeschoss, Paket Stromnetz).</summary>
    public int BisStockwerk { get; init; } = int.MaxValue;

    /// <summary>Gefährliches Lager (Öltank): nicht neben, über oder unter Gästezimmern (Designreferenz 3.4).</summary>
    public bool Gefahr { get; init; }

    /// <summary>Nur einmal im Turm (Skylobby, Norman R32).</summary>
    public bool Einmalig { get; init; }

    /// <summary>Beim Planen muss auf der Etage schon ein Aufzug halten (Skylobby).</summary>
    public bool BrauchtAufzug { get; init; }

    /// <summary>Aufschlag je Meter über der Mindestbreite (Skylobby R32: +150 €/m über 8 m); 0 = fester Preis.</summary>
    public double EuroJeMeterMehr { get; init; }

    /// <summary>Höchstens so breit (Terrasse: 4 m, Paket Bauformen).</summary>
    public int MaxBreiteM { get; init; } = int.MaxValue;

    /// <summary>Terrasse (Paket Bauformen, Norman R47-1): offene Fläche neben einem Zimmer, ohne Stützen, Wände und Decke; darüber
    /// bleibt es frei. Sie zählt nicht als Nachbarraum und nimmt niemandem das Fenster.</summary>
    public bool IstTerrasse { get; init; }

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
