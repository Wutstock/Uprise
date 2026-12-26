namespace Uprise.Core.Oberflaeche;

/// <summary>Größe der Turmübersicht (Norman R42-2, 26.12.2026): zugeklappt, klein oder groß.</summary>
public enum Uebersichtsgroesse { Zu, Klein, Gross }

/// <summary>
/// Welcher Ausschnitt der Welt in die Turmübersicht passt und wie Meter und Bildpunkte zusammenhängen (Paket Minikarte, Teil A).
/// Ganzes Grundstück, Luft über dem höchsten Bauteil und der tiefste Keller. Reine Rechnung, ohne Darstellung.
/// </summary>
/// <param name="ObenM">Oberkante des Bilds in Metern über dem Boden.</param>
/// <param name="UntenM">Unterkante des Bilds in Metern unter dem Boden (positiv).</param>
public sealed record Turmmassstab(double BreiteM, double ObenM, double UntenM)
{
    public const double MindestObenM = 15, LuftObenM = 6, ErdeM = 1;

    /// <param name="hoechsterM">Höchster Punkt des Baus, <paramref name="tiefsterM"/> der tiefste (Keller negativ).</param>
    public static Turmmassstab Fuer(double grundstueckM, double hoechsterM, double tiefsterM) =>
        new(Math.Max(1, grundstueckM), Math.Max(MindestObenM, hoechsterM + LuftObenM), Math.Max(0, -tiefsterM) + ErdeM);

    public double HoeheM => ObenM + UntenM;

    /// <summary>Bildhöhe, bei der das Grundstück genau die Breite füllt; nie höher als <paramref name="hoechstens"/>.</summary>
    public double Bildhoehe(double breitePx, double hoechstens) => Math.Min(hoechstens, HoeheM * breitePx / BreiteM);

    /// <summary>Bildpunkte je Meter, damit alles hineinpasst.</summary>
    public double PixelJeMeter(double breitePx, double hoehePx) => Math.Min(breitePx / BreiteM, hoehePx / HoeheM);

    /// <summary>Weltpunkt (Meter, y nach oben) im Bild (Pixel, y nach unten); waagrecht mittig.</summary>
    public (double X, double Y) ZuBild(double xM, double yM, double breitePx, double hoehePx)
    {
        double m = PixelJeMeter(breitePx, hoehePx);
        return ((breitePx - BreiteM * m) / 2 + xM * m, hoehePx - (yM + UntenM) * m);
    }

    /// <summary>Umkehrung von <see cref="ZuBild"/>, auf das Gezeigte begrenzt.</summary>
    public (double X, double Y) ZuMeter(double xPx, double yPx, double breitePx, double hoehePx)
    {
        double m = PixelJeMeter(breitePx, hoehePx);
        return (Math.Clamp((xPx - (breitePx - BreiteM * m) / 2) / m, 0, BreiteM), Math.Clamp((hoehePx - yPx) / m - UntenM, -UntenM, ObenM));
    }
}
