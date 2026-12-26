namespace Uprise.Core.Welt;

/// <summary>Womit ein Zimmer ohne Holzofen heizt (Paket Heizarten): am Rohr der Zentralheizung oder elektrisch.</summary>
public enum Heizkoerper { Keiner, Rohr, Strom }

/// <summary>
/// Ein Raum im Gebaeude (Bauplan 0.4, Abschnitt 7): von <see cref="VonM"/> bis <see cref="BisM"/> (Meter, Raumraster 1 m)
/// auf einem Stockwerk (0 = Erdgeschoss). Zustand 0 bis 1 (Abschnitt 9); <see cref="Kaputt"/> = nicht benutzbar bis zur Reparatur.
/// <see cref="Ofen"/> = eigener Holzofen (Stufe 0.5, Abschnitt 7); <see cref="Gesperrt"/> = nach einem Ofenfeuer 1 Tag zu.
/// <see cref="Zwischendecke"/> = abgehaengte Decke fuer Leitungen (Stufe 0.5, Bauplan 4.2), 0,25 m unter der Decke.
/// <see cref="ImBau"/> = Baustelle der Baufirma (Abschnitt 8): Platz ist belegt, aber noch ohne Last und nicht benutzbar.
/// <see cref="Ueberflutet"/> = Keller im Grundwasser, dessen Pumpe keinen Strom hat (Paket Welt und Untergrund, Teil G).
/// </summary>
public sealed record Raum(int Id, string ArtId, int VonM, int BisM, int Stockwerk, double Zustand = 1.0, bool Kaputt = false, bool ImBau = false,
    bool Zwischendecke = false,
    bool Ofen = false,
    bool Gesperrt = false,
    bool Ueberflutet = false,
    Heizkoerper Heizkoerper = Heizkoerper.Keiner)
{
    /// <summary>Stößt der Raum an den anderen: Wand an Wand oder direkt darüber oder darunter?</summary>
    public bool Beruehrt(Raum r) => r.Id != Id && Beruehrt(r.VonM, r.BisM, r.Stockwerk);

    /// <summary>Stößt der Raum an diesen Platz?</summary>
    public bool Beruehrt(int vonM, int bisM, int stockwerk) => Stockwerk == stockwerk && (BisM == vonM || VonM == bisM)
        || Math.Abs(Stockwerk - stockwerk) == 1 && VonM < bisM && vonM < BisM;

    public int BreiteM => BisM - VonM;

    /// <summary>Fertig, nicht kaputt, nicht gesperrt und nicht vollgelaufen (Grundwasser ohne Pumpenstrom, Teil G).</summary>
    public bool Benutzbar => !ImBau && !Kaputt && !Gesperrt && !Ueberflutet;

    /// <summary>Hoehe des Fussbodens in Metern.</summary>
    public int BodenM(int raumhoeheM) => Stockwerk * raumhoeheM;

    /// <summary>Hoehe der Decke ueber dem Raum in Metern.</summary>
    public int DeckeM(int raumhoeheM) => BodenM(raumhoeheM) + raumhoeheM;

    public bool Ueberlappt(int vonM, int bisM, int stockwerk) => Stockwerk == stockwerk && vonM < BisM && VonM < bisM;
}
