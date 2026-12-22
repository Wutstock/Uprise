using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.7, Teil E: Fensterlicht, Seufzer-Blase und „+N“ über langen Schlangen (Norman R16-2).</summary>
public class LebenszeichenTests
{
    private static readonly Lebenszeichen Leben = new(new Gaesteregeln.LebenDto(), new Gaesteregeln.WartenDto());

    private static Kalender Um(int tag, double stunde) => new(((tag - 1) * 24 + stunde) * 60);

    [Fact]
    public void Freie_Zimmer_bleiben_dunkel_belegte_leuchten_abends()
    {
        Assert.Equal(Fensterlicht.Aus, Leben.Licht(1, false, Um(2, 20)));
        Assert.Equal(Fensterlicht.Aus, Leben.Licht(1, true, Um(2, 12)));
        Assert.Equal(Fensterlicht.Hell, Leben.Licht(1, true, Um(2, 20)));
        Assert.Equal(Fensterlicht.Aus, Leben.Licht(1, true, Um(2, 6.5)));
    }

    [Fact]
    public void Nachts_sind_80_bis_90_Prozent_aus_und_bleiben_es_bis_zum_Aufwachen_OF079()
    {
        // Tag 3 = Frühling: Sonnenaufgang 6:30. Um 3 Uhr schlafen alle, nur die Nachteulen (15 %) lassen es gedimmt an.
        var nacht = Enumerable.Range(1, 400).Select(z => Leben.Licht(z, true, Um(4, 3))).ToList();
        int an = nacht.Count(l => l != Fensterlicht.Aus);
        Assert.InRange(an, 400 * 0.10, 400 * 0.20);
        Assert.DoesNotContain(Fensterlicht.Hell, nacht);
        // Dieselbe Nacht: kein Flackern zwischen 3 und 4 Uhr.
        for (int z = 1; z <= 400; z++) Assert.Equal(nacht[z - 1], Leben.Licht(z, true, Um(4, 3.9)));
        // Gegen Morgen gehen mehr Lichter an, nach dem Sonnenaufgang alle aus.
        int frueh(double h) => Enumerable.Range(1, 400).Count(z => Leben.Licht(z, true, Um(4, h)) == Fensterlicht.Hell);
        Assert.True(frueh(5) < frueh(6.2));
        Assert.Equal(0, frueh(7));
        // Zwischen 22 und 1 Uhr gehen sie nach und nach schlafen.
        int abends(double h) => Enumerable.Range(1, 400).Count(z => Leben.Licht(z, true, Um(3, h)) == Fensterlicht.Hell);
        Assert.Equal(400, abends(21.5));
        Assert.True(abends(23.5) < abends(22.2));
    }

    [Fact]
    public void Im_Winter_frueher_dunkel_als_im_Sommer_Rezeption_leuchtet_nur_im_Dunkeln()
    {
        var sommer = Um(8 + 3, 17.5); // Tag 11 = Sommer
        var winter = Um(22 + 3, 17.5); // Tag 25 = Winter
        Assert.Equal(Jahreszeit.Sommer, sommer.Jahreszeit);
        Assert.Equal(Jahreszeit.Winter, winter.Jahreszeit);
        Assert.Equal(0, Leben.Dunkelheit(sommer));
        Assert.Equal(1, Leben.Dunkelheit(winter));
        Assert.Equal(Fensterlicht.Aus, Leben.Licht(1, true, sommer));
        Assert.Equal(Fensterlicht.Hell, Leben.Licht(1, true, winter));
        Assert.True(Leben.BetriebLeuchtet(winter) && !Leben.BetriebLeuchtet(sommer));
        Assert.InRange(Leben.Dunkelheit(Um(3, 19.5)), 0.4, 0.6); // Dämmerung im Frühling
        Assert.Equal(1, Leben.Dunkelheit(Um(3, 2)));
    }

    [Fact]
    public void Seufzer_ab_15_Minuten_Warten()
    {
        var a = new Aufenthalt(1, "standard", Tun.Wartet, 5, 0, 0, false, 0, 14.9);
        Assert.False(Leben.Seufzt(a));
        Assert.True(Leben.Seufzt(a with { WarteMin = 15 }));
        Assert.False(Leben.Seufzt(a with { Tun = Tun.Unterwegs, WarteMin = 30 }));
    }

    [Fact]
    public void Mehr_als_sechs_Wartende_zeigen_plus_N()
    {
        var schlange = Enumerable.Range(0, 9).Select(i => new Aufenthalt(i, "standard", Tun.Wartet, 7, 0, 0, false, i, 1)).ToList();
        Assert.Equal(3, Leben.Mehr(schlange)[7]);
        Assert.Equal(6, schlange.Count(Leben.Sichtbar));
        Assert.Empty(Leben.Mehr(schlange.Take(6)));
    }
}
