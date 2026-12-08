namespace Uprise.Core;

/// <summary>Die vier Bauteilarten des Sandkastens (Designreferenz 3.1, Bauplan 0.1).</summary>
public enum BauteilArt
{
    Stuetze,
    Traeger,
    Decke,
    Wand,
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
public sealed record Bauteil(int Id, BauteilArt Art, string MaterialId, Punkt Start, Punkt Ende)
{
    public bool IstSenkrecht => Art is BauteilArt.Stuetze or BauteilArt.Wand;

    /// <summary>Laenge in Viertelmetern.</summary>
    public int LaengeViertel => IstSenkrecht ? Ende.Y - Start.Y : Ende.X - Start.X;

    public double LaengeMeter => LaengeViertel / (double)Punkt.ViertelJeMeter;

    /// <summary>Liegt der Punkt auf diesem Bauteil (Endpunkte eingeschlossen)?</summary>
    public bool Enthaelt(Punkt p) => IstSenkrecht
        ? p.X == Start.X && p.Y >= Start.Y && p.Y <= Ende.Y
        : p.Y == Start.Y && p.X >= Start.X && p.X <= Ende.X;

    public static string ArtName(BauteilArt art) => art switch
    {
        BauteilArt.Stuetze => "Stütze",
        BauteilArt.Traeger => "Träger",
        BauteilArt.Decke => "Decke/Boden",
        BauteilArt.Wand => "Wand",
        _ => art.ToString(),
    };

    public static bool IstSenkrechteArt(BauteilArt art) => art is BauteilArt.Stuetze or BauteilArt.Wand;
}
