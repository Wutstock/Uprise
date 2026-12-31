namespace Uprise.Core;

/// <summary>
/// Raster und Baugelaende (Designreferenz 3.2, vorlaeufig, OF-012):
/// Raumraster 1 m, Tragwerksraster 0,25 m, Stockwerk 3 m.
/// </summary>
public static class Raster
{
    public const int StockwerkMeter = 3;
    public const int BaugelaendeBreiteMeter = 64;
    /// <summary>So breit kann ein Grundstück durch Zukauf höchstens werden (30 m und vier Nachbargrundstücke).</summary>
    public const int HoechstbreiteMeter = 70;
    /// <summary>50 Stockwerke (Paket Hochbau mit Stahl, Norman R36 und R45-1, 31.12.2026); vorher 60 m.</summary>
    public const int BaugelaendeHoeheMeter = 150;

    /// <summary>Bis zu dieser Entfernung springt eine Decke auf die naechste Stockwerkslinie.</summary>
    public const double DeckenFangMeter = 0.5;

    public static int MaxX => HoechstbreiteMeter * Punkt.ViertelJeMeter;
    public static int MaxY => BaugelaendeHoeheMeter * Punkt.ViertelJeMeter;

    /// <summary>Rasterweite der Bauteilart in Viertelmetern: Wand 1 m, sonst 0,25 m.</summary>
    /// <summary>Wände auf dem 1-m-Raster; die Installationswand auf 0,5 m, damit sie direkt neben einer Wand stehen kann (T-88).</summary>
    public static int Schritt(BauteilArt art) => art == BauteilArt.Installationswand ? Punkt.ViertelJeMeter / 2
        : Bauteil.IstWandArt(art) ? Punkt.ViertelJeMeter : 1;

    /// <summary>Rastet eine Mausposition (in Metern) fuer die Bauteilart ein und haelt sie im Baugelaende.</summary>
    public static Punkt Einrasten(double xMeter, double yMeter, BauteilArt art)
    {
        int schritt = Schritt(art);
        int x = RundeAuf(xMeter * Punkt.ViertelJeMeter, schritt);
        int y;
        if (art == BauteilArt.Decke && NaechsteStockwerkslinie(yMeter) is { } linie)
            y = linie * Punkt.ViertelJeMeter;
        else
            y = RundeAuf(yMeter * Punkt.ViertelJeMeter, schritt);
        return Begrenzen(new Punkt(x, y));
    }

    /// <summary>
    /// Endpunkt beim Ziehen: Senkrechte Bauteile bleiben auf der X-Linie des Starts, waagerechte auf seiner Hoehe.
    /// </summary>
    public static Punkt Endpunkt(Punkt start, double xMeter, double yMeter, BauteilArt art)
    {
        var p = Begrenzen(new Punkt(
            RundeAuf(xMeter * Punkt.ViertelJeMeter, Schritt(art)),
            RundeAuf(yMeter * Punkt.ViertelJeMeter, Schritt(art))));
        return Bauteil.IstSenkrechteArt(art) ? p with { X = start.X } : p with { Y = start.Y };
    }

    public static bool ImBaugelaende(Punkt p) => p.X >= 0 && p.X <= MaxX && p.Y >= 0 && p.Y <= MaxY;

    private static Punkt Begrenzen(Punkt p) => new(Math.Clamp(p.X, 0, MaxX), Math.Clamp(p.Y, 0, MaxY));

    private static int RundeAuf(double wertViertel, int schritt) =>
        (int)Math.Round(wertViertel / schritt, MidpointRounding.AwayFromZero) * schritt;

    private static int? NaechsteStockwerkslinie(double yMeter)
    {
        int linie = (int)Math.Round(yMeter / StockwerkMeter) * StockwerkMeter;
        return Math.Abs(yMeter - linie) <= DeckenFangMeter ? linie : null;
    }
}
