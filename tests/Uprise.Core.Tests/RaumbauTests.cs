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
        Assert.Equal(180 + 40, a.AusbauEuro); // Ausbau 180 € plus Holzofen 40 € (Norman 10.12.2026: Ofen kommt mit)
        Assert.False(a.Knapp);
    }

    [Fact]
    public void Neues_Zimmer_hat_den_Ofen_schon_Abstellraum_nicht()
    {
        var (w, _, _) = Motel();
        var zimmer = w.Raumplan.Einrichten("zimmer_einfach", 20, 23, 0, out _, imBau: true)!;
        Assert.True(zimmer.Ofen); // A21, Norman 10.12.2026
        var lager = Motel().Welt.Raumplan.Einrichten("abstellraum", 20, 23, 0, out var grund, imBau: true);
        Assert.True(lager is not null, grund); Assert.False(lager!.Ofen); // braucht keine Waerme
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
        Assert.Contains("keinen Halt", bau.Anbieten("zimmer_einfach", 20, 23, 1).Grund);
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
        // Fuer die Warnzeichen (Teil H): die Engstellen, die schlimmste zuerst, mit Ort.
        Assert.NotEmpty(a.Stellen);
        Assert.True(a.Stellen[0].Auslastung > 1);
        Assert.True(a.Stellen.Zip(a.Stellen.Skip(1)).All(p => p.First.Auslastung >= p.Second.Auslastung));
        Assert.All(a.Stellen, e => Assert.InRange(e.XMeter, 0, 30));
    }

    [Fact]
    public void Warnzeichen_mit_Stelle_im_Motel_erst_nach_Statik_Grundlagen()
    {
        var (welt, _, _) = Motel();
        Assert.False(welt.StatikWarnzeichen);
        welt.Forschung.Setzen(new[] { "statik" }, Array.Empty<KeyValuePair<string, double>>(),
            Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        Assert.True(welt.StatikWarnzeichen);
        welt.Sandkasten();
        Assert.True(welt.StatikWarnzeichen);
    }

    [Fact]
    public void Hoehenaufschlag_ab_dem_dritten_Stockwerk()
    {
        Assert.Equal(1.0, Raumbau.Hoehenfaktor(2), 6);
        Assert.Equal(1.15, Raumbau.Hoehenfaktor(3), 6);
        Assert.Equal(1.30, Raumbau.Hoehenfaktor(4), 6);
    }

    /// <summary>Norman 09.12.2026 (T-16): Ein Raum oben darf ueber eine Luecke (z. B. Platz fuer eine Treppe), wenn sein
    /// Boden wie eine Bruecke zwischen den Stuetzen darunter liegt.</summary>
    [Theory]
    [InlineData(22, 26)]
    [InlineData(16, 22)]
    public void Raum_ueber_einer_Luecke_bekommt_einen_Boden_als_Bruecke(int von, int bis)
    {
        var (welt, bau, _) = Motel();
        Assert.NotNull(bau.Bauen(bau.Anbieten("zimmer_komfort", 15, 21, 0), out _));
        Assert.NotNull(bau.Bauen(bau.Anbieten("rezeption", 23, 27, 0), out _));
        var a = bau.Anbieten("zimmer_einfach", von, bis, 1);
        Assert.True(a.Moeglich, a.Grund);
        var boden = Assert.Single(a.NeueTeile, t => t.Art == BauteilArt.Decke && t.Start.Y == Punkt.AusMetern(0, 3).Y);
        Assert.Equal(Punkt.AusMetern(21, 3), boden.Start);
        Assert.Equal(Punkt.AusMetern(23, 3), boden.Ende);
        Assert.NotNull(bau.Bauen(a, out _));
        Abwarten(welt);
        var raum = welt.Raumplan.Raeume.Single(r => r.Stockwerk == 1 && r.VonM == von);
        Assert.True(welt.Raumplan.Getragen(raum));
    }

    [Fact]
    public void Boden_ohne_zweite_Stuetze_darunter_sagt_wo_und_was_hilft()
    {
        var (_, bau, _) = Motel();
        var a = bau.Anbieten("zimmer_einfach", 20, 25, 1); // ohne Verbindung zum Motel (am Motel wäre es ein Überstand, Paket Bauformen)
        Assert.False(a.Moeglich);
        Assert.Contains("keinen Halt", a.Grund);
        Assert.Contains("Stütze", a.Grund);
    }
}
