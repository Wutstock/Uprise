using Uprise.Core;

namespace Uprise.Core.Tests;

public class RasterTests
{
    [Fact]
    public void Stuetze_rastet_auf_25cm()
    {
        var p = Raster.Einrasten(2.13, 1.62, BauteilArt.Stuetze);
        Assert.Equal(new Punkt(9, 6), p); // 2,25 m | 1,5 m
    }

    [Fact]
    public void Wand_rastet_auf_1m()
    {
        var p = Raster.Einrasten(2.4, 1.6, BauteilArt.Wand);
        Assert.Equal(Punkt.AusMetern(2, 2), p);
    }

    [Fact]
    public void Decke_springt_auf_Stockwerkslinie()
    {
        Assert.Equal(Punkt.AusMetern(4, 6), Raster.Einrasten(4, 6.4, BauteilArt.Decke));
        Assert.Equal(Punkt.AusMetern(4, 4.5), Raster.Einrasten(4, 4.5, BauteilArt.Decke));
    }

    [Fact]
    public void Ausserhalb_wird_begrenzt()
    {
        var p = Raster.Einrasten(-5, 999, BauteilArt.Stuetze);
        Assert.Equal(new Punkt(0, Raster.MaxY), p);
    }

    [Fact]
    public void Endpunkt_bleibt_auf_der_Linie()
    {
        var start = Punkt.AusMetern(3, 0);
        Assert.Equal(Punkt.AusMetern(3, 6), Raster.Endpunkt(start, 5.1, 6, BauteilArt.Stuetze));
        Assert.Equal(Punkt.AusMetern(9, 0), Raster.Endpunkt(start, 9, 2.2, BauteilArt.Traeger));
    }
}
