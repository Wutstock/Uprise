using Uprise.Core.Hilfe;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>T-13 (Norman 09.12.2026): halbe Sekunde stillhalten, dann klappt die Karte auf.</summary>
public class VerweilenTests
{
    [Fact]
    public void Nach_einer_halben_Sekunde_auf_demselben_Ziel_ist_die_Karte_offen()
    {
        var v = new Verweilen();
        v.Weiter("r1", 0.1);
        Assert.Equal(0, v.Fortschritt);
        v.Weiter("r1", 0.25);
        Assert.Equal(0.5, v.Fortschritt, 3);
        Assert.False(v.Offen);
        v.Weiter("r1", 0.25);
        Assert.True(v.Offen);
    }

    [Fact]
    public void Anderes_Ziel_oder_nichts_beginnt_von_vorn()
    {
        var v = new Verweilen();
        v.Weiter("r1", 0);
        v.Weiter("r1", 0.6);
        Assert.True(v.Offen);
        v.Weiter("t7", 0.1);
        Assert.False(v.Offen);
        Assert.Equal(0, v.Fortschritt);
        v.Weiter(null, 1);
        Assert.False(v.Offen);
        Assert.Null(v.Ziel);
    }
}
