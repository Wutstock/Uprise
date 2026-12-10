using Uprise.Core.Einstellungen;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>T-39 (Norman 09.12.2026, R5-2): Schrift getrennt von der Oberfläche einstellbar.</summary>
public class SchriftmassstabTests
{
    [Theory]
    [InlineData(16, 100, 16)]
    [InlineData(16, 70, 11)]
    [InlineData(18, 130, 23)]
    [InlineData(11, 70, 8)]   // nie kleiner als 8 Punkt
    [InlineData(16, 333, 21)] // zu groß = 130 %
    public void Groesse_folgt_dem_Regler(int grund, int regler, int erwartet) =>
        Assert.Equal(erwartet, Schriftmassstab.Groesse(grund, regler));

    [Fact]
    public void Regler_geht_in_5_Prozent_Schritten_von_70_bis_130()
    {
        Assert.Equal(115, Schriftmassstab.Gueltig(115));
        Assert.Equal(85, Schriftmassstab.Gueltig(83));
        Assert.Equal(70, Schriftmassstab.Gueltig(42));
        Assert.Equal(130, Schriftmassstab.Gueltig(400));
    }
}
