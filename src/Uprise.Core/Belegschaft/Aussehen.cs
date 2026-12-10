namespace Uprise.Core.Belegschaft;

/// <summary>
/// Wie eine Person auf ihrem Bild in der Personalakte aussieht (Norman 10.12.2026, T-77: „ein Bild im selben
/// Grafikstil“): aus einer festen Zahl je Person, damit das Bild immer gleich bleibt. Die Darstellung malt danach.
/// </summary>
public sealed record Aussehen(int Haut, int Haarfarbe, int Frisur, bool Brille)
{
    public const int Hauttoene = 5, Haarfarben = 6, Frisuren = 4;

    public static Aussehen Aus(int zahl)
    {
        var z = new Random(zahl);
        return new Aussehen(z.Next(Hauttoene), z.Next(Haarfarben), z.Next(Frisuren), z.NextDouble() < 0.25);
    }
}
