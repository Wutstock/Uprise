using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 7.3 und Pruefung 33: Standard-Tragwerk, geteiltes Tragwerk, „Das wird knapp“.</summary>
public class RaumbauTests
{
    private static (Spielwelt Welt, Raumbau Bau, Verlauf Verlauf) Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return (welt, welt.Raumbau, welt.Verlauf);
    }

    /// <summary>Laesst die Baufirma alles fertig bauen.</summary>
    private static void Abwarten(Spielwelt welt) => welt.Zeit.Voranschreiten(welt.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);

    [Fact]
    public void Freistehendes_Zimmer_bekommt_zwei_Stuetzen_und_eine_Decke()
    {
        var (_, bau, _) = Motel();
        var a = bau.Anbieten("zimmer_einfach", 20, 23, 0);
        Assert.True(a.Moeglich, a.Grund);
        Assert.Equal(2, a.NeueTeile.Count(t => t.Art == BauteilArt.Stuetze));
        Assert.Single(a.NeueTeile, t => t.Art == BauteilArt.Decke);
        Assert.Empty(a.MitgenutzteTeile);
        Assert.Equal(0, a.GespartEuro, 6);
        Assert.True(a.TragwerkEuro > 0);
        Assert.Equal(180, a.AusbauEuro);
        Assert.False(a.Knapp);
    }

    [Fact]
    public void Nachbarzimmer_nutzt_die_Motelstuetze_und_ist_billiger_nie_teurer()
    {
        var (_, bau, _) = Motel();
        var allein = bau.Anbieten("zimmer_einfach", 20, 23, 0);
        var nachbar = bau.Anbieten("zimmer_einfach", 15, 18, 0);
        Assert.Contains(nachbar.MitgenutzteTeile, id => id > 0);
        Assert.Single(nachbar.NeueTeile, t => t.Art == BauteilArt.Stuetze);
        Assert.True(nachbar.TragwerkEuro < allein.TragwerkEuro);
        Assert.True(nachbar.GespartEuro > 0);
        Assert.Equal(allein.TragwerkEuro, nachbar.TragwerkEuro + nachbar.GespartEuro, 6);
    }

    [Fact]
    public void Zimmer_auf_dem_Motel_braucht_nur_Stuetzen_und_Dach()
    {
        var (welt, bau, verlauf) = Motel();
        var a = bau.Anbieten("zimmer_einfach", 1, 4, 1);
        Assert.True(a.Moeglich, a.Grund);
        Assert.DoesNotContain(a.NeueTeile, t => t.Start.Y == Punkt.AusMetern(0, 3).Y && t.Art == BauteilArt.Decke);
        int vorher = welt.Bauwerk.Anzahl;
        var raum = bau.Bauen(a, out var grund);
        Assert.NotNull(raum);
        Assert.True(raum!.ImBau);
        Assert.Equal(vorher, welt.Bauwerk.Anzahl); // erst die Baufirma baut
        Abwarten(welt);
        Assert.Equal(vorher + a.NeueTeile.Count, welt.Bauwerk.Anzahl);
        Assert.True(welt.Raumplan.Getragen(raum));
        Assert.False(welt.Raumplan.Finde(raum.Id)!.ImBau);
    }

    [Fact]
    public void Ohne_Unterbau_geht_es_im_ersten_Stock_nicht()
    {
        var (_, bau, _) = Motel();
        Assert.Contains("Decke", bau.Anbieten("zimmer_einfach", 20, 23, 1).Grund);
    }

    [Fact]
    public void Ueber_einem_neuen_Erdgeschoss_wird_der_Boden_mitgenutzt()
    {
        var (welt, bau, verlauf) = Motel();
        Assert.NotNull(bau.Bauen(bau.Anbieten("zimmer_einfach", 20, 24, 0), out _));
        Abwarten(welt);
        var oben = bau.Anbieten("zimmer_einfach", 20, 24, 1);
        Assert.True(oben.Moeglich, oben.Grund);
        Assert.Contains(oben.MitgenutzteTeile, id => welt.Bauwerk.Finde(id)?.Art == BauteilArt.Decke);
        Assert.DoesNotContain(oben.NeueTeile, t => t.Art == BauteilArt.Decke && t.Start.Y == Punkt.AusMetern(0, 3).Y);
    }

    [Fact]
    public void Weite_Holzdecke_mit_schwerem_Raum_wird_knapp()
    {
        var (_, bau, _) = Motel();
        var a = bau.Anbieten("abstellraum", 1, 15, 1); // 14 m ohne Zwischenstuetze auf der alten Motel-Decke
        Assert.True(a.Moeglich, a.Grund);
        Assert.True(a.Knapp);
    }

    [Fact]
    public void Hoehenaufschlag_ab_dem_dritten_Stockwerk()
    {
        Assert.Equal(1.0, Raumbau.Hoehenfaktor(2), 6);
        Assert.Equal(1.15, Raumbau.Hoehenfaktor(3), 6);
        Assert.Equal(1.30, Raumbau.Hoehenfaktor(4), 6);
    }
}
