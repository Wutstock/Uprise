using static Uprise.Core.Texte.Sprache;
using System.Globalization;
using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>Umrechnung Meter ↔ Pixel (nur Darstellung, Leitplanke L3) und deutsche Zahlenformate.</summary>
public static class Mass
{
    public const float PixelJeMeter = 32f;


    public static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Weltpunkt in Pixel. Y zeigt im Spiel nach oben, auf dem Bildschirm nach unten.</summary>
    public static Vector2 ZuPixel(double xMeter, double yMeter) =>
        new((float)(xMeter * PixelJeMeter), (float)(-yMeter * PixelJeMeter));

    public static Vector2 ZuPixel(Punkt p) => ZuPixel(p.XMeter, p.YMeter);

    public static (double X, double Y) ZuMeter(Vector2 pixel) =>
        (pixel.X / PixelJeMeter, -pixel.Y / PixelJeMeter);

    /// <summary>Hoechstens eine Nachkommastelle (Norman 09.12.2026, T-49).</summary>
    public static string Meter(double m) => m.ToString("0.#", Deutsch) + " m";

    public static string Euro(double e) => Math.Round(e).ToString("#,##0", Deutsch).Replace("-", "−") + " €";

    /// <summary>„0,50 €“: kleine Betraege mit Cent (unter 10 €), sonst wie <see cref="Euro"/>.</summary>
    public static string EuroCent(double e) => Math.Abs(e) >= 10 || Math.Abs(e - Math.Round(e)) < 0.005
        ? Euro(e) : e.ToString("0.00", Deutsch).Replace("-", "−") + " €";

    /// <summary>„+65 €“ oder „−48 €“ (Bilanzen).</summary>
    public static string EuroVorzeichen(double e) => (Math.Round(e) > 0 ? "+" : "") + Euro(e);

    public static string Gewicht(double kg) => kg < 1000
        ? kg.ToString("#,##0", Deutsch) + " kg"
        : (kg / 1000).ToString("#,##0.0", Deutsch) + " t";

    public static string Tonnen(double t) => t < 10
        ? t.ToString("0.0", Deutsch) + " t"
        : t.ToString("#,##0", Deutsch) + " t";

    public static string Prozent(double anteil) => (anteil * 100).ToString("#,##0", Deutsch) + " %";

    /// <summary>„+15 %“, „−5 %“, „±0 %“ (Stufe 0.6, Ruf).</summary>
    public static string ProzentVorzeichen(double anteil)
    {
        double p = Math.Round(anteil * 100);
        return p > 0 ? "+" + p.ToString("0", Deutsch) + " %" : p < 0 ? "−" + (-p).ToString("0", Deutsch) + " %" : "±0 %";
    }

    public static string Zentimeter(double m) => m < 0.001
        ? T("unter 1 mm")
        : m < 0.01 ? (m * 1000).ToString("0", Deutsch) + " mm" : (m * 100).ToString("0.0", Deutsch) + " cm";

    public static string Bauzeit(double stunden, double aushaertenTage)
    {
        string text = stunden < 24
            ? T("{0} Std.", stunden.ToString("0.#", Deutsch))
            : T("{0} Std. ({1} Tage)", stunden.ToString("#,##0", Deutsch), (stunden / 24).ToString("0.#", Deutsch));
        if (aushaertenTage > 0) text += T(" + {0} Tage Aushärten", aushaertenTage.ToString("0.#", Deutsch));
        return text;
    }

    public static string Kurz(Kennzahlen k) =>
        $"{Euro(k.PreisEuro)} · {Gewicht(k.GewichtKg)} · {Bauzeit(k.BauzeitStunden, k.AushaertenTage)}";
}
