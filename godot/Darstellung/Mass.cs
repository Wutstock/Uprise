using System.Globalization;
using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>Umrechnung Meter ↔ Pixel (nur Darstellung, Leitplanke L3) und deutsche Zahlenformate.</summary>
public static class Mass
{
    public const float PixelJeMeter = 32f;

    /// <summary>Dicke eines Bauteils im Bild: 0,25 m.</summary>
    public const float BauteilDickeMeter = 0.25f;

    public static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Weltpunkt in Pixel. Y zeigt im Spiel nach oben, auf dem Bildschirm nach unten.</summary>
    public static Vector2 ZuPixel(double xMeter, double yMeter) =>
        new((float)(xMeter * PixelJeMeter), (float)(-yMeter * PixelJeMeter));

    public static Vector2 ZuPixel(Punkt p) => ZuPixel(p.XMeter, p.YMeter);

    public static (double X, double Y) ZuMeter(Vector2 pixel) =>
        (pixel.X / PixelJeMeter, -pixel.Y / PixelJeMeter);

    public static string Meter(double m) => m.ToString("0.##", Deutsch) + " m";

    public static string Euro(double e) => e.ToString("#,##0", Deutsch) + " €";

    public static string Gewicht(double kg) => kg < 1000
        ? kg.ToString("#,##0", Deutsch) + " kg"
        : (kg / 1000).ToString("#,##0.0", Deutsch) + " t";

    public static string Bauzeit(double stunden, double aushaertenTage)
    {
        string text = stunden < 24
            ? stunden.ToString("0.#", Deutsch) + " Std."
            : stunden.ToString("#,##0", Deutsch) + " Std. (" + (stunden / 24).ToString("0.#", Deutsch) + " Tage)";
        if (aushaertenTage > 0) text += " + " + aushaertenTage.ToString("0.#", Deutsch) + " Tage Aushärten";
        return text;
    }

    public static string Kurz(Kennzahlen k) =>
        $"{Euro(k.PreisEuro)} · {Gewicht(k.GewichtKg)} · {Bauzeit(k.BauzeitStunden, k.AushaertenTage)}";
}
