using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 8 und Pruefung 34: Reihenfolge, Bauzeit je Material, Hoehenaufschlag, Teil zaehlt erst fertig.</summary>
public class BaufirmaTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void Im_Motel_steht_ein_Teil_erst_nach_der_Bauzeit()
    {
        var welt = Motel();
        int vorher = welt.Bauwerk.Anzahl;
        var geplant = welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 3), out _);
        Assert.NotNull(geplant);
        Assert.True(geplant!.Id < 0);
        Assert.Equal(vorher, welt.Bauwerk.Anzahl);
        Assert.Equal(1.5, welt.Baufirma.Auftraege[0].GesamtStunden, 6); // Holz 0,5 Std. je m
        welt.Zeit.Voranschreiten(1.4);
        Assert.Equal(vorher, welt.Bauwerk.Anzahl);
        welt.Zeit.Voranschreiten(0.2);
        Assert.Equal(vorher + 1, welt.Bauwerk.Anzahl);
        Assert.Empty(welt.Baufirma.Auftraege);
    }

    [Fact]
    public void Im_Sandkasten_steht_alles_sofort_und_laesst_sich_zuruecknehmen()
    {
        var welt = Motel();
        welt.Sandkasten();
        var teil = welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 3), out _);
        Assert.True(teil!.Id > 0);
        Assert.Equal(1, welt.Bauwerk.Anzahl);
        Assert.True(welt.Verlauf.Zurueck());
        Assert.Equal(0, welt.Bauwerk.Anzahl);
    }

    [Fact]
    public void Auftraege_der_Reihe_nach_Stahl_dauert_laenger()
    {
        var welt = Motel();
        welt.Baufirma.Teil(BauteilArt.Stuetze, "stahl", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 3), out _);
        welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(24, 0), Punkt.AusMetern(24, 3), out _);
        Assert.Equal(6, welt.Baufirma.Auftraege[0].GesamtStunden, 6); // Stahl 2 Std. je m
        welt.Zeit.Voranschreiten(6.01);
        Assert.Single(welt.Baufirma.Auftraege);
        Assert.Contains(welt.Bauwerk.Bauteile, b => b.MaterialId == "stahl");
        Assert.DoesNotContain(welt.Bauwerk.Bauteile, b => b.Start.X == Punkt.AusMetern(24, 0).X);
    }

    [Fact]
    public void Ueberschneidung_mit_einer_Baustelle_geht_nicht()
    {
        var welt = Motel();
        Assert.NotNull(welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 3), out _));
        Assert.Null(welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 2), out var grund));
        Assert.Contains("Baustelle", grund);
    }

    [Fact]
    public void Zwei_Nachbarzimmer_hintereinander_teilen_die_geplante_Stuetze()
    {
        var welt = Motel();
        Assert.NotNull(welt.Raumbau.Bauen(welt.Raumbau.Anbieten("zimmer_einfach", 18, 21, 0), out _));
        var zweites = welt.Raumbau.Anbieten("zimmer_einfach", 21, 24, 0);
        Assert.True(zweites.Moeglich, zweites.Grund);
        Assert.Single(zweites.NeueTeile, t => t.Art == BauteilArt.Stuetze);
        Assert.NotNull(welt.Raumbau.Bauen(zweites, out _));
        welt.Zeit.Voranschreiten(welt.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);
        Assert.Empty(welt.Baufirma.Auftraege);
        Assert.Equal(2, welt.Raumplan.Raeume.Count(r => r.VonM >= 18 && !r.ImBau));
    }

    [Fact]
    public void Raum_im_Bau_traegt_noch_keine_Last_und_Abbrechen_erstattet()
    {
        var welt = Motel();
        var angebot = welt.Raumbau.Anbieten("zimmer_einfach", 1, 4, 1);
        var raum = welt.Raumbau.Bauen(angebot, out _)!;
        Assert.Empty(welt.Bauwerk.Nutzlasten);
        var auftrag = welt.Baufirma.Auftraege.Single();
        Assert.Equal(angebot.GesamtEuro, auftrag.PreisEuro, 6);
        welt.Zeit.Voranschreiten(auftrag.Schritte[0].Stunden + 0.01); // erste Stuetze steht
        double gebaut = auftrag.GebautEuro;
        Assert.True(gebaut > 0);
        double zurueck = welt.Baufirma.Abbrechen(auftrag.Id);
        Assert.Equal(angebot.GesamtEuro - gebaut / 2, zurueck, 6);
        Assert.Null(welt.Raumplan.Finde(raum.Id));
    }

    [Fact]
    public void Baustellen_kommen_mit_dem_Spielstand_zurueck()
    {
        var welt = Motel();
        welt.Raumbau.Bauen(welt.Raumbau.Anbieten("zimmer_einfach", 1, 4, 1), out _);
        welt.Zeit.Voranschreiten(2);
        var json = Spielstand.Speichern(welt);
        var neu = Motel();
        Spielstand.Laden(neu, json);
        Assert.Equal(json, Spielstand.Speichern(neu));
        neu.Zeit.Voranschreiten(neu.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);
        Assert.Equal(3, neu.Bauwerk.Nutzlasten.Count); // fertiges Zimmer oben traegt
        Assert.Empty(neu.Baufirma.Auftraege);
    }

    [Fact]
    public void T46_Reihenfolge_ziehen_Fortschritt_bleibt_am_selben_Platz_nicht()
    {
        var welt = Motel();
        welt.Baufirma.Teil(BauteilArt.Stuetze, "stahl", Punkt.AusMetern(20, 0), Punkt.AusMetern(20, 3), out _);
        welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(24, 0), Punkt.AusMetern(24, 3), out _);
        var t3 = welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(20.5, 0), Punkt.AusMetern(20.5, 3), out var g3); Assert.True(t3 is not null, g3); // dicht neben der ersten
        var erster = welt.Baufirma.Auftraege[0];
        welt.Zeit.Voranschreiten(2);
        double fortschritt = erster.Fortschritt;
        Assert.True(fortschritt > 0);
        int zweiter = welt.Baufirma.Auftraege[1].Id;
        Assert.True(welt.Baufirma.Verschieben(zweiter, 0, out _));
        Assert.Equal(zweiter, welt.Baufirma.Auftraege[0].Id);
        Assert.Equal(fortschritt, erster.Fortschritt, 6); // Fortschritt bleibt
        // T-178: Stützen dicht nebeneinander bauen nicht aufeinander auf und dürfen sich überholen.
        int daneben = welt.Baufirma.Auftraege[2].Id;
        Assert.True(welt.Baufirma.Verschieben(daneben, 0, out var grund), grund);
        Assert.Equal(daneben, welt.Baufirma.Auftraege[0].Id);
    }

    [Fact]
    public void T121_Nach_dem_Verschieben_baut_nur_der_erste_Auftrag()
    {
        var welt = Motel();
        welt.Kasse.Setzen(100000, Array.Empty<Uprise.Core.Geld.Buchung>());
        var angebot = welt.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0);
        Assert.True(angebot.Moeglich, angebot.Grund);
        welt.Baufirma.Raum(angebot, out _);
        welt.Zeit.Voranschreiten(2);
        var raum = welt.Baufirma.Auftraege[0];
        double vorher = raum.Fortschritt;
        Assert.NotNull(welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(26, 0), Punkt.AusMetern(26, 3), out _));
        Assert.True(welt.Baufirma.Verschieben(welt.Baufirma.Auftraege[1].Id, 0, out var grund), grund);
        welt.Zeit.Voranschreiten(0.2);
        Assert.Equal(vorher, raum.Fortschritt, 6);
        Assert.Equal(new[] { welt.Baufirma.Auftraege[0] }, welt.Baufirma.InArbeit);
    }
}
