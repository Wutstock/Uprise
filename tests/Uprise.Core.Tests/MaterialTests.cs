using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class MaterialTests
{
    private readonly Materialkatalog _k = Materialkatalog.Standard();

    [Fact]
    public void Katalog_hat_fuenf_Materialien()
    {
        Assert.Equal(new[] { "holz", "mauerwerk", "stahl", "stahl_stark", "stahlbeton" }, _k.Alle.Select(m => m.Id));
    }

    [Theory]
    [InlineData(BauteilArt.Traeger, "mauerwerk")]
    [InlineData(BauteilArt.Decke, "mauerwerk")]
    [InlineData(BauteilArt.Wand, "stahl")]
    public void Verbotene_Kombinationen(BauteilArt art, string mat)
    {
        Assert.False(_k.Erlaubt(art, mat));
    }

    [Fact]
    public void Holzstuetze_3m_Werte_aus_Zahlenpaket()
    {
        var k = _k.Berechne(BauteilArt.Stuetze, "holz", 3);
        Assert.Equal(18, k.PreisEuro, 6);      // 6 €/m
        Assert.Equal(60, k.GewichtKg, 6);      // 20 kg/m
        Assert.Equal(1.5, k.BauzeitStunden, 6); // 0,5 h/m
    }

    [Fact]
    public void Decke_rechnet_Gewicht_ueber_6m_Tiefe()
    {
        var k = _k.Berechne(BauteilArt.Decke, "holz", 5);
        Assert.Equal(40, k.PreisEuro, 6);          // 8 €/m
        Assert.Equal(80 * 5 * 6, k.GewichtKg, 6);  // 80 kg/m² · 5 m · 6 m
    }

    [Fact]
    public void Stahlbeton_hat_Aushaerten()
    {
        Assert.Equal(2, _k.Berechne(BauteilArt.Stuetze, "stahlbeton", 3).AushaertenTage);
    }

    [Fact]
    public void Summe_des_Bauwerks()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(6, 0), M(6, 3));
        bw.Setze(BauteilArt.Decke, "holz", M(0, 3), M(6, 3));
        var s = bw.Summe();
        Assert.Equal(18 + 18 + 48, s.PreisEuro, 6);
        Assert.Equal(60 + 60 + 80 * 6 * 6, s.GewichtKg, 6);
    }
}
