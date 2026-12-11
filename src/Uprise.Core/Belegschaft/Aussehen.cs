namespace Uprise.Core.Belegschaft;

/// <summary>
/// Wie eine Person auf ihrem Bild in der Personalakte aussieht (Norman 10.12.2026, T-77: „ein Bild im selben
/// Grafikstil“): aus einer festen Zahl je Person, damit das Bild immer gleich bleibt. Die Darstellung malt danach.
/// Seit 11.12.2026 (Emre, Gesichter verbessert) auch Bart und Augenfarbe; die alten Merkmale bleiben gleich,
/// weil die neuen erst danach gezogen werden.
/// </summary>
public sealed record Aussehen(int Haut, int Haarfarbe, int Frisur, bool Brille, int Bart = 0, int Augen = 0)
{
    public const int Hauttoene = 5, Haarfarben = 6, Frisuren = 4, Barte = 3, Augenfarben = 3;

    /// <summary>Ab diesem Alter wird das Haar grau und es gibt Falten.</summary>
    public const int GrauAb = 55;

    public static Aussehen Aus(int zahl)
    {
        var z = new Random(zahl);
        int haut = z.Next(Hauttoene), haar = z.Next(Haarfarben), frisur = z.Next(Frisuren);
        bool brille = z.NextDouble() < 0.25;
        // Bart nur bei kurzer oder lichter Frisur, und nur bei jedem Dritten.
        int bart = frisur is 0 or 3 && z.NextDouble() < 0.35 ? 1 + z.Next(Barte - 1) : 0;
        return new Aussehen(haut, haar, frisur, brille, bart, z.Next(Augenfarben));
    }
}
