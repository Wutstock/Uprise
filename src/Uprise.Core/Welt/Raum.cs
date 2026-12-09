namespace Uprise.Core.Welt;

/// <summary>
/// Ein Raum im Gebaeude (Bauplan 0.4, Abschnitt 7): von <see cref="VonM"/> bis <see cref="BisM"/> (Meter, Raumraster 1 m)
/// auf einem Stockwerk (0 = Erdgeschoss). Zustand 0 bis 1 (Abschnitt 9); <see cref="Kaputt"/> = nicht benutzbar bis zur Reparatur.
/// <see cref="ImBau"/> = Baustelle der Baufirma (Abschnitt 8): Platz ist belegt, aber noch ohne Last und nicht benutzbar.
/// </summary>
public sealed record Raum(int Id, string ArtId, int VonM, int BisM, int Stockwerk, double Zustand = 1.0, bool Kaputt = false, bool ImBau = false)
{
    public int BreiteM => BisM - VonM;

    /// <summary>Fertig und nicht kaputt.</summary>
    public bool Benutzbar => !ImBau && !Kaputt;

    /// <summary>Hoehe des Fussbodens in Metern.</summary>
    public int BodenM(int raumhoeheM) => Stockwerk * raumhoeheM;

    public bool Ueberlappt(int vonM, int bisM, int stockwerk) => Stockwerk == stockwerk && vonM < BisM && VonM < bisM;
}
