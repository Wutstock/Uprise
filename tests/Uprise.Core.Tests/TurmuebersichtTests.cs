using Uprise.Core.Oberflaeche;

namespace Uprise.Core.Tests;

/// <summary>Paket Minikarte, Teil A Turmübersicht (Norman R42-2, 26.12.2026): Prüffälle 176–178.</summary>
public class TurmuebersichtTests
{
    [Fact]
    public void Prueffall176_Keller_und_Dach_sind_mit_drauf()
    {
        var flach = Turmmassstab.Fuer(30, 6, 0);
        Assert.Equal(15, flach.ObenM); // Mindesthöhe
        Assert.Equal(1, flach.UntenM);
        var turm = Turmmassstab.Fuer(30, 40, -9);
        Assert.Equal(46, turm.ObenM);
        Assert.Equal(10, turm.UntenM);
        Assert.Equal(56, turm.HoeheM);
        // Der tiefste Keller liegt im Bild, nicht darunter.
        var (_, y) = turm.ZuBild(0, -9, 120, 224);
        Assert.InRange(y, 0, 224);
    }

    [Fact]
    public void Prueffall177_Klick_und_Anzeige_passen_zusammen()
    {
        var t = Turmmassstab.Fuer(30, 20, -6);
        foreach (var (b, h) in new[] { (120.0, 130.0), (300.0, 400.0), (300.0, 90.0) })
        {
            var (px, py) = t.ZuBild(12, 7.5, b, h);
            var (x, y) = t.ZuMeter(px, py, b, h);
            Assert.Equal(12, x, 6);
            Assert.Equal(7.5, y, 6);
        }
        // Ziehen über den Rand hinaus bleibt auf dem Grundstück.
        Assert.Equal((0, t.ObenM), t.ZuMeter(-500, -500, 120, 130));
        Assert.Equal((30, -t.UntenM), t.ZuMeter(900, 900, 120, 130));
    }

    [Fact]
    public void Prueffall178_Hoher_Turm_wird_kleiner_statt_aus_dem_Bild_zu_ragen()
    {
        var t = Turmmassstab.Fuer(30, 150, 0);
        double h = t.Bildhoehe(120, 260);
        Assert.Equal(260, h);
        Assert.True(t.PixelJeMeter(120, h) * t.HoeheM <= 260 + 1e-9);
        Assert.Equal(Turmmassstab.Fuer(30, 6, 0).HoeheM * 4, Turmmassstab.Fuer(30, 6, 0).Bildhoehe(120, 260), 6);
    }
}
