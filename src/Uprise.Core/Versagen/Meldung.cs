namespace Uprise.Core.Versagen;

public enum Meldungsart
{
    Hinweis,
    Warnung,
    Einsturz,
    Schraeglage,
}

/// <summary>Eine Meldung an den Spieler, mit Stelle zum Hinspringen (Meter).</summary>
public sealed record Meldung(Meldungsart Art, string Text, double? XM = null, double? YM = null)
{
    /// <summary>Bremst das Spieltempo auf 1× (OF-050): Warnungen und Einstuerze immer, Schraeglage erst ab „gefaehrlich“.</summary>
    public bool Bremst { get; init; } = Art is Meldungsart.Warnung or Meldungsart.Einsturz;
}
