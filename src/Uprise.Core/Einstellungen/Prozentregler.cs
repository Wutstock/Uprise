namespace Uprise.Core.Einstellungen;

/// <summary>
/// Ein Schieberegler in Prozent mit festem Bereich und Schrittweite (Norman 10.12.2026, Spieltest 0.5, T-65:
/// „Schieberegler in 5-%-Schritten“). Unbekannte Werte (z. B. aus einer alten Datei) werden in den Bereich geholt und auf
/// den nächsten Schritt gerundet.
/// </summary>
public sealed record Prozentregler(int Kleinster, int Groesster, int Standard, int Schritt = 5)
{
    /// <summary>Wert in den Bereich holen und auf den nächsten Schritt runden.</summary>
    public int Gueltig(int prozent)
    {
        int gerundet = (int)Math.Round(prozent / (double)Schritt, MidpointRounding.AwayFromZero) * Schritt;
        return Math.Clamp(gerundet, Kleinster, Groesster);
    }
}
