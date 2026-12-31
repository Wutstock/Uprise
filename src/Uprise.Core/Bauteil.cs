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

    /// <summary>Gekreuzte Stahlstreben zwischen zwei Stützen, die den Turm gegen Wind halten (Paket Hochbau, R45-1).
    /// Start = Fuß links unten, Ende = Kopf rechts oben; ein Teil sind beide Streben. Trägt nichts, was auf ihm steht.</summary>
    Windverband,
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

    public bool IstWindverband => Art == BauteilArt.Windverband;

    /// <summary>Träger, Decke oder Fundament: liegt, und andere Teile können darauf stehen.</summary>
    public bool IstWaagerecht => !IstSenkrecht && !IstWindverband;

    /// <summary>Laenge in Viertelmetern; beim Windverband die Breite des Felds.</summary>
    public int LaengeViertel => IstSenkrecht ? Ende.Y - Start.Y : Ende.X - Start.X;

    public double LaengeMeter => LaengeViertel / (double)Punkt.ViertelJeMeter;

    /// <summary>Länge einer Strebe des Windverbands in Metern.</summary>
    public double StrebeMeter => Math.Sqrt(Math.Pow(Ende.XMeter - Start.XMeter, 2) + Math.Pow(Ende.YMeter - Start.YMeter, 2));

    /// <summary>Liegt der Punkt auf diesem Bauteil (Endpunkte eingeschlossen)? Auf einem Windverband liegt nichts.</summary>
    public bool Enthaelt(Punkt p) => !IstWindverband && (IstSenkrecht
        ? p.X == Start.X && p.Y >= Start.Y && p.Y <= Ende.Y
        : p.Y == Start.Y && p.X >= Start.X && p.X <= Ende.X);

    /// <summary>Abstand (Meter) zur näheren der beiden gekreuzten Streben.</summary>
    public double AbstandZuStreben(double x, double y)
    {
        double x1 = Start.XMeter, y1 = Start.YMeter, x2 = Ende.XMeter, y2 = Ende.YMeter;
        return Math.Min(ZurStrecke(x, y, x1, y1, x2, y2), ZurStrecke(x, y, x1, y2, x2, y1));
    }

    private static double ZurStrecke(double x, double y, double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1, dy = y2 - y1;
        double t = Math.Clamp(((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy), 0, 1);
        double ex = x - x1 - t * dx, ey = y - y1 - t * dy;
        return Math.Sqrt(ex * ex + ey * ey);
    }

    public static string ArtName(BauteilArt art) => art switch
    {
        BauteilArt.Stuetze => T("Stütze"),
        BauteilArt.Traeger => T("Träger"),
        BauteilArt.Decke => T("Decke/Boden"),
        BauteilArt.Wand => T("Wand"),
        BauteilArt.Fundament => T("Fundament"),
        BauteilArt.Installationswand => T("Installationswand"),
        BauteilArt.Windverband => T("Windverband"),
        _ => art.ToString(),
    };

    public static bool IstSenkrechteArt(BauteilArt art) => art is BauteilArt.Stuetze or BauteilArt.Wand or BauteilArt.Installationswand;

    /// <summary>Wandartige Teile: Gewicht je m² ueber die Gebaeudetiefe, Raster 1 m.</summary>
    public static bool IstWandArt(BauteilArt art) => art is BauteilArt.Wand or BauteilArt.Installationswand;
}
