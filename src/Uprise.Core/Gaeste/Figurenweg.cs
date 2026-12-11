namespace Uprise.Core.Gaeste;

/// <summary>
/// Wo eine Figur (Gast oder Kraft) in ihrem Raum gerade steht oder hinläuft (Animations-Grundsatz DR 1.5,
/// Norman 10.12.2026: „Wohin eine Figur läuft, rechnet das Spiel, nicht das Bild“). Alle paar Sekunden wählt sie
/// einen neuen Platz (T-80) und läuft in normalem Schritttempo dorthin; das Bild dazu ist ein Daumenkino.
/// Die Uhr ist die Spielfeld-Uhr: steht bei Pause, läuft bei 2×/4× schneller (T-99).
/// </summary>
public static class Figurenweg
{
    /// <summary>So lange (ms bei 1×) bleibt eine Figur an einem Platz, Laufen eingerechnet.</summary>
    public const double TaktMs = 5000;

    /// <summary>Schritttempo in Meter je Sekunde.</summary>
    public const double MeterJeSekunde = 1.2;

    /// <summary>So lange zeigt das Daumenkino ein Bild (ms bei 1×).</summary>
    public const double MsJeBild = 110;

    /// <summary>Stand einer Figur: Anteil der Raumbreite (0 = links, 1 = rechts), läuft sie, Blick nach links, Laufbild.</summary>
    public readonly record struct Stand(double Anteil, bool Laeuft, bool NachLinks, int Bild);

    /// <param name="ms">Spielfeld-Uhr in Millisekunden.</param>
    /// <param name="nummer">Nummer der Figur: verschiebt Takt und Platzfolge, damit nicht alle gleichzeitig loslaufen.</param>
    /// <param name="plaetze">Mögliche Plätze als Anteil der Raumbreite.</param>
    /// <param name="breiteM">Raumbreite in Metern (für die Laufzeit).</param>
    /// <param name="laufbilder">Anzahl Laufbilder im Bogen.</param>
    public static Stand Berechnen(double ms, int nummer, IReadOnlyList<double> plaetze, double breiteM, int laufbilder)
    {
        if (plaetze.Count == 0) return new Stand(0.5, false, false, 0);
        int n = Math.Abs(nummer);
        double t = ms + (n * 1237 % (int)TaktMs);
        long takt = (long)Math.Floor(t / TaktMs);
        double imTakt = t - takt * TaktMs;
        double von = plaetze[(int)((takt - 1 + n) % plaetze.Count + plaetze.Count) % plaetze.Count];
        double nach = plaetze[(int)((takt + n) % plaetze.Count + plaetze.Count) % plaetze.Count];
        double weg = Math.Abs(nach - von) * breiteM;
        double dauer = weg / MeterJeSekunde * 1000;
        bool links = nach < von || (nach == von && n % 2 == 1);
        if (dauer <= 0 || imTakt >= dauer) return new Stand(nach, false, links, 0);
        double anteil = von + (nach - von) * imTakt / dauer;
        int bild = laufbilder <= 0 ? 0 : (int)(imTakt / MsJeBild) % laufbilder;
        return new Stand(anteil, true, links, bild);
    }
}
