using Uprise.Core.Wege;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.7, Teil A: Wege über Gänge und Treppen (Prüffälle 76–79, Annahmen M1/M2, Konzept L4).</summary>
public class WegenetzTests
{
    private static Raum R(int id, string art, int von, int bis, int stock, bool imBau = false) => new(id, art, von, bis, stock, ImBau: imBau);

    private static Wegenetz Netz(params Raum[] raeume) =>
        new(raeume, _ => true, r => r.ArtId == "treppe" && !r.ImBau, 6);

    [Fact]
    public void Fall76_Zimmer_oben_ueber_die_Treppe_am_Rand()
    {
        var netz = Netz(R(1, "treppe", 0, 2, 0), R(2, "flur", 0, 18, 1), R(3, "zimmer", 18, 22, 1));
        Assert.True(netz.Erreichbar(1, 18, 22));
        // Vom Gelände bei x = 0 zur Zimmermitte (x = 20): 1 m zur Treppe + 6 + 19 m oben.
        Assert.Equal(26, netz.Wegmeter(new(0, 0), new(1, 20))!.Value, 6);
    }

    [Fact]
    public void Fall77_Naehere_Treppe_verkuerzt_den_Weg()
    {
        var ohne = Netz(R(1, "treppe", 0, 2, 0), R(4, "imbiss", 16, 19, 0), R(2, "flur", 0, 18, 1), R(3, "zimmer", 18, 22, 1));
        var mit = Netz(R(1, "treppe", 0, 2, 0), R(4, "treppe", 16, 18, 0), R(2, "flur", 0, 18, 1), R(3, "zimmer", 18, 22, 1));
        double weitWeg = ohne.Wegmeter(new(0, 17.5), new(1, 20))!.Value;
        double kurzWeg = mit.Wegmeter(new(0, 17.5), new(1, 20))!.Value;
        Assert.Equal(16.5 + 6 + 19, weitWeg, 6);
        Assert.Equal(0.5 + 6 + 3, kurzWeg, 6);
    }

    [Fact]
    public void Fall78_Luecke_im_Gang_unterbricht_den_Weg()
    {
        var netz = Netz(R(1, "treppe", 0, 2, 0), R(2, "zimmer", 0, 4, 1), R(3, "zimmer", 7, 11, 1));
        Assert.True(netz.Erreichbar(1, 0, 4));
        Assert.False(netz.Erreichbar(1, 7, 11));
        Assert.Null(netz.Wegmeter(new(0, 1), new(1, 9)));
        // Mit eigener Treppe darunter ist das Zimmer hinter der Lücke wieder erreichbar.
        var mit = Netz(R(1, "treppe", 0, 2, 0), R(4, "treppe", 8, 10, 0), R(2, "zimmer", 0, 4, 1), R(3, "zimmer", 7, 11, 1));
        Assert.True(mit.Erreichbar(1, 7, 11));
    }

    [Fact]
    public void Fall79_Treppe_ins_Leere_und_Baustellentreppe_fuehren_nicht_hinauf()
    {
        var leer = Netz(R(1, "treppe", 0, 2, 0), R(2, "treppe", 10, 12, 1), R(3, "zimmer", 10, 14, 2), R(4, "zimmer", 8, 14, 1));
        Assert.False(leer.Erreichbar(1, 8, 14)); // Treppe unten bei x = 1, oben steht dort nichts
        Assert.False(leer.Erreichbar(2, 10, 14));
        var bau = Netz(R(1, "treppe", 0, 2, 0, imBau: true), R(2, "zimmer", 0, 4, 1));
        Assert.False(bau.Erreichbar(1, 0, 4));
    }

    [Fact]
    public void Erdgeschoss_ist_immer_erreichbar_und_Treppen_stapeln_sich()
    {
        var netz = Netz(R(1, "treppe", 0, 2, 0), R(2, "treppe", 0, 2, 1), R(3, "zimmer", 2, 6, 1), R(4, "zimmer", 0, 4, 2));
        Assert.True(netz.Erreichbar(0, 40, 44));
        Assert.True(netz.Erreichbar(2, 0, 4));
        Assert.Equal(12 + 1, netz.Wegmeter(new(0, 1), new(2, 2))!.Value, 6);
    }

    [Fact]
    public void Startmotel_bleibt_ganz_erreichbar()
    {
        var welt = SpielsimulationTests.Motel(3);
        Assert.All(welt.Raumplan.Raeume, r => Assert.True(welt.Raumplan.Erreichbar(r), r.ArtId));
    }
}
