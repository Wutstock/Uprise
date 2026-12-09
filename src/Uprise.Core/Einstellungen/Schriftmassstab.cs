namespace Uprise.Core.Einstellungen;

/// <summary>
/// Schriftgröße getrennt von der Oberflächengröße (Norman 09.12.2026, R5-2, T-39: „Texte sind zu groß“): Der Regler
/// „Schriftgröße“ ändert nur die Texte, Knöpfe und Bild bleiben, wie die Oberflächengröße sie einstellt. Das Spielfeld
/// zoomt weiter mit dem Mausrad.
/// </summary>
public static class Schriftmassstab
{
    /// <summary>Stufen des Reglers in Prozent; 100 % = Schrift wie bisher.</summary>
    public static readonly IReadOnlyList<int> Stufen = new[] { 70, 80, 90, 100, 115, 130 };

    public const int Standard = 100;

    /// <summary>Kleinste Schrift in Punkt, damit nichts unlesbar wird.</summary>
    public const int Kleinste = 8;

    /// <summary>Schriftgröße in Punkt aus der Grundgröße und dem Regler (Prozent), gerundet, mindestens <see cref="Kleinste"/>.</summary>
    public static int Groesse(int grundPunkt, int reglerProzent) =>
        Math.Max(Kleinste, (int)Math.Round(grundPunkt * Gueltig(reglerProzent) / 100.0));

    /// <summary>Nächste Reglerstufe (nach der größten wieder die kleinste).</summary>
    public static int Naechste(int reglerProzent)
    {
        int i = Stufen.ToList().IndexOf(Gueltig(reglerProzent));
        return Stufen[(i + 1) % Stufen.Count];
    }

    /// <summary>Unbekannter Wert (z. B. aus einer alten Datei) wird zu 100 %.</summary>
    public static int Gueltig(int reglerProzent) => Stufen.Contains(reglerProzent) ? reglerProzent : Standard;
}
