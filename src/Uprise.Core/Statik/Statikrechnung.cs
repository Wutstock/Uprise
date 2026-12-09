using System.Diagnostics;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Statik;

/// <summary>
/// Ebenes Stabwerk mit 3 Freiheitsgraden je Knoten, K·u = F (Designreferenz 5.2 bis 5.8, Bauplan 0.2).
/// Nur Rechnung, kein Versagen (Leitplanke L6) und keine Godot-Physik (L4). Einheiten: kN, m, kNm.
/// Ablauf in Schritten, je eine Klasse (Code-Richtlinie 3.1, Bauplan 0.4 Schritt U3):
/// <see cref="Stabwerk"/> → <see cref="Bodenneigung"/> → <see cref="Freiheitsgrade"/> → <see cref="Gleichungssystem"/>
/// → <see cref="Skyline"/> (loesen) → <see cref="Auswertung"/>.
/// </summary>
public static class Statikrechnung
{
    public const double Erdbeschleunigung = 9.81;

    /// <summary>Platzhalter-Nutzlast auf jeder Decke, solange es keine Raeume gibt (F1, Norman 08.12.2026; Zahlenpaket 4: Zimmer).</summary>
    public const double NutzlastDeckeKgJeM2 = 200;

    /// <summary>Rechnet den Bau durch. Wirft nie (L8): Fehler stehen im Ergebnis.</summary>
    /// <param name="setzung">Wie weit der Boden an jeder Stelle (X in Viertelmetern) eingesunken ist, in Metern nach unten
    /// (Stufe 0.3). null = nichts eingesunken, die Fusspunkte sind fest wie in Stufe 0.2.</param>
    /// <param name="pauschaleNutzlast">true = jede Decke traegt 200 kg/m² (Sandkasten); false = die Raeume bringen ihre Last
    /// als Punktlasten mit (Motel, Bauplan 0.4 Abschnitt 7.2).</param>
    /// <param name="tragfaktor">Anteil der Tragkraft je Teil nach Zustand (Bauplan 0.4, Abschnitt 9); null = alle neu.</param>
    public static Statikergebnis Berechne(IReadOnlyList<Bauteil> bauteile, IReadOnlyList<Testlast> testlasten, Materialkatalog katalog,
        Func<int, double>? setzung = null, bool pauschaleNutzlast = true, Func<int, double>? tragfaktor = null)
    {
        var uhr = Stopwatch.StartNew();
        try
        {
            return Rechne(bauteile, testlasten, katalog, setzung, pauschaleNutzlast, tragfaktor, uhr);
        }
        catch (Exception ex)
        {
            return Statikergebnis.MitFehler(T("Die Statik konnte nicht gerechnet werden ({0}).", ex.Message),
                Array.Empty<int>(), uhr.Elapsed.TotalMilliseconds);
        }
    }

    public static Statikergebnis Berechne(IReadOnlyList<Bauteil> bauteile, Materialkatalog katalog) =>
        Berechne(bauteile, Array.Empty<Testlast>(), katalog);

    /// <summary>Last je Meter (kN/m, nach unten) eines Bauteils aus Eigengewicht und Platzhalter-Nutzlast.</summary>
    public static double LastJeMeterKN(Bauteil b, Materialkatalog katalog, bool pauschaleNutzlast = true)
    {
        double kgJeMeter = katalog.Berechne(b.Art, b.MaterialId, 1.0).GewichtKg;
        if (pauschaleNutzlast && b.Art == BauteilArt.Decke && b.Start.Y > 0)
            kgJeMeter += NutzlastDeckeKgJeM2 * Materialkatalog.GebaeudetiefeMeter;
        return kgJeMeter * Erdbeschleunigung / 1000.0;
    }

    private static Statikergebnis Rechne(IReadOnlyList<Bauteil> bauteile, IReadOnlyList<Testlast> testlasten,
        Materialkatalog katalog, Func<int, double>? setzung, bool pauschaleNutzlast, Func<int, double>? tragfaktor, Stopwatch uhr)
    {
        var werk = Stabwerk.Aufbauen(bauteile, testlasten, katalog, pauschaleNutzlast);
        if (werk.Aktiv.Count == 0)
            return new Statikergebnis(null, Array.Empty<int>(), werk.Feststehend, Array.Empty<Bodenkraft>(),
                new Dictionary<int, List<Abschnitt>>(), 0, 0, uhr.Elapsed.TotalMilliseconds);

        var boden = Bodenneigung.Bestimmen(werk, setzung);
        var fg = Freiheitsgrade.Nummerieren(werk);
        var gelenk = new Gelenkmatrizen();
        var (matrix, rechts) = Gleichungssystem.Aufstellen(werk, fg, boden, gelenk);

        if (fg.Anzahl > 0)
        {
            if (!matrix.Zerlege(out int spalte))
                return Beweglich(werk, fg.Reihenfolge[spalte / 3], uhr);
            matrix.Loese(rechts);
        }
        return Auswertung.Auswerten(werk, fg, boden, rechts, gelenk, tragfaktor, uhr.Elapsed.TotalMilliseconds);
    }

    /// <summary>Die Matrix ist singulaer: Der Bau kann sich an diesem Knoten frei bewegen.</summary>
    private static Statikergebnis Beweglich(Stabwerk werk, int knoten, Stopwatch uhr)
    {
        var betroffen = werk.Staebe.Where(s => s.K1 == knoten || s.K2 == knoten).Select(s => s.Teil.Id).Distinct().ToList();
        return Statikergebnis.MitFehler(T("Dieser Bau ist beweglich und lässt sich nicht berechnen. Er braucht mehr Halt."),
            betroffen, uhr.Elapsed.TotalMilliseconds);
    }
}
