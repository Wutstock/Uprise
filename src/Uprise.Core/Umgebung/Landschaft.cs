namespace Uprise.Core.Umgebung;

public enum Gelaende { Wiese, Wald, Berg, Wasser }

/// <summary>Ein Ort in der Umgebung. Kilometer vom eigenen Haus: x nach Osten, y nach Norden.</summary>
/// <param name="Bild">Kartenzeichen: dorf, stadt, flughafen, see, berg oder ruine.</param>
public sealed record Ort(int Id, Ortsart Art, string Bild, string Name, double XKm, double YKm)
{
    public double EntfernungKm => Math.Sqrt(XKm * XKm + YKm * YKm);
}

/// <summary>
/// Die fertige Landschaft rund ums Haus: Gelände als Raster, Straßen und Orte. Das Haus steht in der Mitte.
/// Ändert sich im Spiel nicht und wird nicht gespeichert, weil sie aus der Startzahl entsteht (<see cref="Landschaftserzeuger"/>).
/// </summary>
public sealed class Landschaft
{
    private readonly Gelaende[,] _gelaende;
    private readonly bool[,] _strasse;

    public Landschaft(Gelaende[,] gelaende, bool[,] strasse, IReadOnlyList<Ort> orte, double feldKm)
    {
        _gelaende = gelaende;
        _strasse = strasse;
        Orte = orte;
        FeldKm = feldKm;
    }

    public IReadOnlyList<Ort> Orte { get; }

    public double FeldKm { get; }

    /// <summary>Felder je Seite; Spalte 0 liegt im Westen, Zeile 0 im Süden.</summary>
    public int Felder => _gelaende.GetLength(0);

    public Gelaende Gelaende(int spalte, int zeile) => _gelaende[spalte, zeile];

    public bool Strasse(int spalte, int zeile) => _strasse[spalte, zeile];

    /// <summary>Mitte eines Felds in Kilometern vom Haus.</summary>
    public (double XKm, double YKm) Mitte(int spalte, int zeile) => ((spalte + 0.5 - Felder / 2.0) * FeldKm, (zeile + 0.5 - Felder / 2.0) * FeldKm);

    public bool Enthaelt(double xKm, double yKm) => Math.Max(Math.Abs(xKm), Math.Abs(yKm)) < Felder / 2.0 * FeldKm;
}
