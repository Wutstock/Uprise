namespace Uprise.Core.Einstellungen;

/// <summary>
/// Wie groß Schrift, Knöpfe und Bild auf dem Bildschirm erscheinen (Testrückmeldung 0.4, T-25, Norman 09.12.2026): Die
/// Oberfläche wächst mit der Bildschirmgröße mit, Grundmaß ist Full HD (1920 × 1080). Dazu ein Regler im Spiel, mit dem
/// der Spieler das selbst feiner einstellt.
/// </summary>
public static class Oberflaechenmassstab
{
    /// <summary>Stufen des Reglers in Prozent; 100 % = so groß, wie es für den Bildschirm passt.</summary>
    public static readonly IReadOnlyList<int> Stufen = new[] { 75, 100, 125, 150 };

    public const int Standard = 100;

    private const double GrundBreite = 1920, GrundHoehe = 1080, Raster = 0.25, Kleinster = 1, Groesster = 3;

    /// <summary>Maßstab nur aus der Bildschirmgröße: wie oft Full HD hineinpasst, auf Viertel gerundet, 1 bis 3.
    /// 4K (3840 × 2160) ergibt 2, also alles doppelt so groß.</summary>
    public static double Automatisch(int breitePx, int hoehePx)
    {
        if (breitePx <= 0 || hoehePx <= 0) return Kleinster;
        double passt = Math.Min(breitePx / GrundBreite, hoehePx / GrundHoehe);
        return Math.Clamp(Math.Round(passt / Raster) * Raster, Kleinster, Groesster);
    }

    /// <summary>Maßstab mit dem Regler des Spielers (Prozent); nie kleiner als halb so groß wie Full HD.</summary>
    public static double Gesamt(int breitePx, int hoehePx, int reglerProzent) =>
        Math.Max(0.5, Automatisch(breitePx, hoehePx) * Gueltig(reglerProzent) / 100.0);

    /// <summary>Nächste Reglerstufe (nach der größten wieder die kleinste).</summary>
    public static int Naechste(int reglerProzent)
    {
        int i = Stufen.ToList().IndexOf(Gueltig(reglerProzent));
        return Stufen[(i + 1) % Stufen.Count];
    }

    /// <summary>Unbekannter Wert (z. B. aus einer alten Datei) wird zu 100 %.</summary>
    public static int Gueltig(int reglerProzent) => Stufen.Contains(reglerProzent) ? reglerProzent : Standard;
}
