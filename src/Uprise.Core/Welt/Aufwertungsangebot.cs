namespace Uprise.Core.Welt;

/// <summary>
/// Angebot des Upgrade-Werkzeugs (Normans Test 0.9, T-195): ein stehendes Bauteil in einem anderen Material neu bauen.
/// </summary>
/// <param name="Teil">Das stehende Teil; null, wenn dort keins ist.</param>
/// <param name="PreisEuro">Neues Teil minus 50 % Erstattung für das alte (wie beim Abbruch).</param>
/// <param name="AuslastungVorher">Auslastung des Teils jetzt (1,0 = 100 %).</param>
/// <param name="AuslastungNachher">Auslastung des Teils im neuen Material, nach neuer Statik.</param>
/// <param name="Grund">Warum es nicht geht (Alltagssprache); null = geht.</param>
public sealed record Aufwertungsangebot(Bauteil? Teil, string MaterialId, double PreisEuro, double Stunden,
    double AuslastungVorher, double AuslastungNachher, string? Grund)
{
    public bool Erlaubt => Grund is null;
}
