namespace Uprise.Core.Welt;

/// <summary>
/// Keller (Bauplan 0.7b Teil B, Norman R18 13.12.2026): Aushub je Meter Raumbreite mal Faktor der Bodenart, Bauzeit-Aufschlag.
/// Werte in <c>Daten/raumarten.json</c> („keller“).
/// </summary>
public sealed record Kellerregeln(double AushubJeMeter, double BauzeitFaktor, IReadOnlyDictionary<string, double> Boden)
{
    /// <summary>Kellerraum-Tiefe, in der die Bodenart zählt (Mitte des Raums).</summary>
    public const double TiefeM = 1.5;

    public double Bodenfaktor(string bodenartId) => Boden.TryGetValue(bodenartId, out double f) ? f : 1;
}
