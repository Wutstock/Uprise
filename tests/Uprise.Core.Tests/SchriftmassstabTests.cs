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
    [InlineData(16, 333, 16)] // unbekannter Regler = 100 %
    public void Groesse_folgt_dem_Regler(int grund, int regler, int erwartet) =>
        Assert.Equal(erwartet, Schriftmassstab.Groesse(grund, regler));

    [Fact]
    public void Regler_laeuft_durch_die_Stufen()
    {
        Assert.Equal(115, Schriftmassstab.Naechste(100));
        Assert.Equal(70, Schriftmassstab.Naechste(130));
        Assert.Equal(100, Schriftmassstab.Gueltig(42));
    }
}
