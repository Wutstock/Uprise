using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>Was eine Leitung transportiert (Bauplan 0.5, Abschnitt 4.1). Abwasser laeuft in 0.5 unsichtbar mit (A2).</summary>
public enum Medium
{
    Strom,
    Wasser,
    /// <summary>Heizwasser der Zentralheizung (Paket Heizarten): das Netz beginnt am Kessel.</summary>
    Waerme,
}

/// <summary>Einheiten und Namen je Medium an einer Stelle: Strom und Wärme in kW, Wasser in l/min.</summary>
public static class Medien
{
    public static string Einheit(this Medium m) => m == Medium.Wasser ? "l/min" : "kW";

    /// <summary>Menge mit Einheit, z. B. „24 kW“.</summary>
    public static string Menge(this Medium m, double wert) => m == Medium.Wasser ? T("{0:0.#} l/min", wert) : T("{0:0.#} kW", wert);

    public static string Name(this Medium m) => m switch
    {
        Medium.Strom => T("Strom"),
        Medium.Wasser => T("Wasser"),
        _ => T("Wärme"),
    };
}

/// <summary>
/// Ein gerades Leitungsstueck (Bauplan 0.5, Abschnitt 4): waagrecht oder senkrecht auf dem 1-m-Raster (A1), liegt immer in
/// einem Bauteil. Zaehlt erst, wenn es fertig ist.
/// </summary>
public sealed record Leitung(int Id, Medium Medium, string MaterialId, Punkt Start, Punkt Ende, double Zustand = 1.0, bool Fertig = true)
{
    public bool IstSenkrecht => Start.X == Ende.X;

    public double LaengeMeter => (Math.Abs(Ende.X - Start.X) + Math.Abs(Ende.Y - Start.Y)) / (double)Punkt.ViertelJeMeter;

    /// <summary>Liegt der Punkt auf diesem Stueck (Enden eingeschlossen)?</summary>
    public bool Enthaelt(Punkt p) => IstSenkrecht
        ? p.X == Start.X && p.Y >= Math.Min(Start.Y, Ende.Y) && p.Y <= Math.Max(Start.Y, Ende.Y)
        : p.Y == Start.Y && p.X >= Math.Min(Start.X, Ende.X) && p.X <= Math.Max(Start.X, Ende.X);

    /// <summary>Gerade Leitung in Raster-Reihenfolge (links nach rechts bzw. unten nach oben).</summary>
    public static Leitung Gerade(int id, Medium medium, string materialId, Punkt a, Punkt b, double zustand = 1.0, bool fertig = true)
    {
        if (a.X != b.X && a.Y != b.Y) throw new ArgumentException("Leitungen laufen nur waagrecht oder senkrecht.");
        bool tauschen = a.X > b.X || a.Y > b.Y;
        return new Leitung(id, medium, materialId, tauschen ? b : a, tauschen ? a : b, zustand, fertig);
    }
}
