namespace Uprise.Core;

/// <summary>Truemmerhaufen eines eingestuerzten Teils auf der Bodenlinie (Bauplan 0.3, Abschnitt 3).</summary>
public sealed record Truemmer(int Id, double XVonM, double XBisM, string MaterialId, double Tonnen);
