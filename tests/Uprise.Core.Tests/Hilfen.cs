using Uprise.Core;

namespace Uprise.Core.Tests;

internal static class Hilfen
{
    public static Bauwerk NeuesBauwerk() => new(Materialkatalog.Standard(), Regelwerk.Standard());

    /// <summary>Punkt aus Metern.</summary>
    public static Punkt M(double x, double y) => Punkt.AusMetern(x, y);

    public static Bauteil Setze(this Bauwerk bw, BauteilArt art, string mat, Punkt a, Punkt b)
    {
        var teil = bw.Hinzufuegen(art, mat, a, b, out var grund);
        Assert.True(teil is not null, grund);
        return teil!;
    }
}
