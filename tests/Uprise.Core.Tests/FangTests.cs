using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class FangTests
{
    private static Bauwerk Stuetzen()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3.25));
        bw.Setze(BauteilArt.Stuetze, "holz", M(6, 0), M(6, 3.25));
        return bw;
    }

    [Fact]
    public void Faengt_Endpunkt_einer_Stuetze()
    {
        var f = Fangen.Start(Stuetzen(), BauteilArt.Traeger, 0.3, 3.4, 0.5);
        Assert.Equal(FangArt.Endpunkt, f.Art);
        Assert.Equal(M(0, 3.25), f.Punkt);
    }

    [Fact]
    public void Ende_faengt_den_Kopf_der_anderen_Stuetze()
    {
        var f = Fangen.Ende(Stuetzen(), BauteilArt.Traeger, M(0, 3.25), 5.7, 3.0, 0.5);
        Assert.Equal(M(6, 3.25), f.Punkt);
        Assert.Equal(FangArt.Endpunkt, f.Art);
    }

    [Fact]
    public void Faengt_Punkt_auf_einem_Traeger()
    {
        var bw = Stuetzen();
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3.25), M(6, 3.25));
        var f = Fangen.Start(bw, BauteilArt.Stuetze, 2.6, 3.5, 0.5);
        Assert.Equal(FangArt.AufBauteil, f.Art);
        Assert.Equal(M(2.5, 3.25), f.Punkt);
    }

    [Fact]
    public void Hilfslinie_richtet_an_Stuetzenkopf_aus()
    {
        var bw = Stuetzen();
        // Neue Stuetze bei x = 10: Ende in Hoehe des Kopfes der anderen Stuetzen (3,25 m)
        var f = Fangen.Ende(bw, BauteilArt.Stuetze, M(10, 0), 10, 3.1, 0.5);
        Assert.Equal(FangArt.Hilfslinie, f.Art);
        Assert.Equal(M(10, 3.25), f.Punkt);
        Assert.Contains(f.Hilfslinien, h => !h.Senkrecht && h.Wert == M(0, 3.25).Y);
    }

    [Fact]
    public void Ohne_Teile_in_der_Naehe_gilt_das_Raster()
    {
        var f = Fangen.Start(Stuetzen(), BauteilArt.Stuetze, 20.1, 0.1, 0.5);
        Assert.Equal(FangArt.Raster, f.Art);
        Assert.Equal(M(20, 0), f.Punkt);
    }

    [Fact]
    public void Wand_faengt_nur_auf_dem_1m_Raster()
    {
        // Endpunkt bei 3,25 m liegt nicht auf dem Meterraster -> nicht fangen
        var f = Fangen.Ende(Stuetzen(), BauteilArt.Wand, M(2, 0), 2, 3.2, 0.5);
        Assert.Equal(M(2, 3), f.Punkt);
    }
}
