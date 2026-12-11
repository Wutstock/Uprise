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
    public void Ab_23_Uhr_schlaeft_etwa_die_Haelfte_und_bleibt_es_bis_morgens()
    {
        var spaet = Enumerable.Range(1, 200).Select(z => Leben.Licht(z, true, Um(3, 23.5))).ToList();
        int gedimmt = spaet.Count(l => l == Fensterlicht.Gedimmt);
        Assert.InRange(gedimmt, 70, 130);
        // Dieselbe Nacht: wer um 23:30 schläft, schläft auch um 3 Uhr am nächsten Tag (kein Flackern).
        for (int z = 1; z <= 200; z++) Assert.Equal(spaet[z - 1], Leben.Licht(z, true, Um(4, 3)));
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
