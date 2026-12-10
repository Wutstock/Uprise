namespace Uprise.Core.Einstellungen;

/// <summary>
/// Schriftgröße getrennt von der Oberflächengröße (Norman 09.12.2026, R5-2, T-39: „Texte sind zu groß“): Der Regler
/// „Schriftgröße“ ändert nur die Texte, Knöpfe und Bild bleiben, wie die Oberflächengröße sie einstellt. Das Spielfeld
/// zoomt weiter mit dem Mausrad.
/// </summary>
public static class Schriftmassstab
{
    /// <summary>Regler 70–130 % in 5-%-Schritten (T-65); 100 % = Schrift wie bisher.</summary>
    public static readonly Prozentregler Regler = new(70, 130, 100);

    public const int Standard = 100;

    /// <summary>Kleinste Schrift in Punkt, damit nichts unlesbar wird.</summary>
    public const int Kleinste = 8;

    /// <summary>Schriftgröße in Punkt aus der Grundgröße und dem Regler (Prozent), gerundet, mindestens <see cref="Kleinste"/>.</summary>
    public static int Groesse(int grundPunkt, int reglerProzent) =>
        Math.Max(Kleinste, (int)Math.Round(grundPunkt * Gueltig(reglerProzent) / 100.0));

    /// <summary>Unbekannter Wert wird in den Bereich geholt und auf 5 % gerundet.</summary>
    public static int Gueltig(int reglerProzent) => Regler.Gueltig(reglerProzent);
}
