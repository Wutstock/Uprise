using Uprise.Core.Einstellungen;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>T-25 (Norman 09.12.2026): Die Oberfläche wächst mit dem Bildschirm, dazu ein Regler.</summary>
public class OberflaechenmassstabTests
{
    [Theory]
    [InlineData(1920, 1080, 1.0)]
    [InlineData(1600, 900, 1.0)]   // kleiner als Full HD: nicht noch kleiner machen
    [InlineData(2560, 1440, 1.25)]
    [InlineData(3840, 2160, 2.0)]
    [InlineData(3840, 2100, 2.0)]  // Normans Bildschirm
    [InlineData(7680, 4320, 3.0)]  // nach oben begrenzt
    public void Automatisch_waechst_mit_dem_Bildschirm(int b, int h, double erwartet) =>
        Assert.Equal(erwartet, Oberflaechenmassstab.Automatisch(b, h));

    [Fact]
    public void Regler_veraendert_den_Massstab_in_Stufen_und_springt_am_Ende_zurueck()
    {
        Assert.Equal(2.5, Oberflaechenmassstab.Gesamt(3840, 2160, 125));
        Assert.Equal(0.75, Oberflaechenmassstab.Gesamt(1920, 1080, 75));
        Assert.Equal(125, Oberflaechenmassstab.Naechste(100));
        Assert.Equal(75, Oberflaechenmassstab.Naechste(150));
        Assert.Equal(100, Oberflaechenmassstab.Gueltig(333));
    }
}
