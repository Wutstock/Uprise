using static Uprise.Core.Texte.Sprache;
namespace Uprise.Core;

/// <summary>Die vier Bauteilarten des Sandkastens (Designreferenz 3.1, Bauplan 0.1).</summary>
public enum BauteilArt
{
    Stuetze,
    Traeger,
    Decke,
    Wand,

    /// <summary>Liegt im Boden unter der Bodenlinie und verteilt das Gewicht (Stufe 0.3, Bauplan Abschnitt 4.5).</summary>
    Fundament,

    /// <summary>Dicke Wand mit Platz fuer 6 Leitungen (Stufe 0.5, Bauplan 4.2): 0,5 m, Preis 1,6×, Gewicht 1,5× der Wand.</summary>
    Installationswand,
}

/// <summary>
/// Ein Punkt in Weltkoordinaten, gespeichert in Viertelmetern (0,25 m), damit es keine Rundungsfehler gibt.
/// X waechst nach rechts, Y nach oben; Y = 0 ist die Bodenlinie (Leitplanke L3: Meter, nie Pixel).
/// </summary>
public readonly record struct Punkt(int X, int Y)
{
    public const int ViertelJeMeter = 4;

    public double XMeter => X / (double)ViertelJeMeter;
    public double YMeter => Y / (double)ViertelJeMeter;

    public static Punkt AusMetern(double x, double y) =>
        new((int)Math.Round(x * ViertelJeMeter), (int)Math.Round(y * ViertelJeMeter));

    public override string ToString() => $"({XMeter:0.##} m | {YMeter:0.##} m)";
}

/// <summary>Ein gesetztes Bauteil. Start liegt immer links bzw. unten, Ende rechts bzw. oben.</summary>
/// <param name="TiefeMeter">Nur beim Fundament: wie tief es in den Boden reicht (1 bis 3 m); sonst 0.</param>
public sealed record Bauteil(int Id, BauteilArt Art, string MaterialId, Punkt Start, Punkt Ende, int TiefeMeter = 0)
{
    public bool IstFundament => Art == BauteilArt.Fundament;

    public bool IstSenkrecht => IstSenkrechteArt(Art);

    /// <summary>Laenge in Viertelmetern.</summary>
    public int LaengeViertel => IstSenkrecht ? Ende.Y - Start.Y : Ende.X - Start.X;

    public double LaengeMeter => LaengeViertel / (double)Punkt.ViertelJeMeter;

    /// <summary>Liegt der Punkt auf diesem Bauteil (Endpunkte eingeschlossen)?</summary>
    public bool Enthaelt(Punkt p) => IstSenkrecht
        ? p.X == Start.X && p.Y >= Start.Y && p.Y <= Ende.Y
        : p.Y == Start.Y && p.X >= Start.X && p.X <= Ende.X;

    public static string ArtName(BauteilArt art) => art switch
    {
        BauteilArt.Stuetze => T("Stütze"),
        BauteilArt.Traeger => T("Träger"),
        BauteilArt.Decke => T("Decke/Boden"),
        BauteilArt.Wand => T("Wand"),
        BauteilArt.Fundament => T("Fundament"),
        BauteilArt.Installationswand => T("Installationswand"),
        _ => art.ToString(),
    };

    public static bool IstSenkrechteArt(BauteilArt art) => art is BauteilArt.Stuetze or BauteilArt.Wand or BauteilArt.Installationswand;

    /// <summary>Wandartige Teile: Gewicht je m² ueber die Gebaeudetiefe, Raster 1 m.</summary>
    public static bool IstWandArt(BauteilArt art) => art is BauteilArt.Wand or BauteilArt.Installationswand;
}
