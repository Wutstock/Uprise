using Uprise.Core;
using Uprise.Core.Boden;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Norman R23-2 (16.12.2026): Setzung kommt langsam, höchstens 0,1 cm je Spielstunde.</summary>
public class SetzungGrenzeTests
{
    private static readonly Bodenart Moor = new("moor", "Moor", 50, "#000000", 0);

    [Fact]
    public void Schnelle_Setzung_wird_auf_einen_Millimeter_je_Stunde_begrenzt()
    {
        var g = new Gruendung(null, 40, 40, 0, 0.2, 100, Moor, Moor, 48, 48); // 48 cm/Tag = 2 cm je Stunde
        var s = new Setzungen();
        Gruendungsrechnung.Einsinken(new[] { g }, s, 1.0, Regelwerk.Standard().SetzungHoechstensCmJeStunde);
        Assert.Equal(0.001, s.Fuss(40), 6);
    }

    [Fact]
    public void Langsame_Setzung_bleibt_unveraendert()
    {
        var g = new Gruendung(null, 40, 40, 0, 0.2, 100, Moor, Moor, 1.2, 1.2); // 0,05 cm je Stunde
        var s = new Setzungen();
        Gruendungsrechnung.Einsinken(new[] { g }, s, 1.0, 0.1);
        Assert.Equal(0.0005, s.Fuss(40), 6);
    }
}
