using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Skylobby (Norman R32, 22.12.2026: Konzept 0.1 freigegeben): Prüffälle 118–120.</summary>
public class SkylobbyTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Forschung.AllesFrei = true;
        w.Skylobby.HatStrom = _ => true; // Strom prüft Prüffall 174
        return w;
    }

    /// <summary>Raum als Baustelle anlegen (Decke darunter darf fehlen) und gleich fertigstellen.</summary>
    private static Raum Fertig(Spielwelt w, string art, int von, int bis, int stock)
    {
        var r = w.Raumplan.Einrichten(art, von, bis, stock, out var grund, imBau: true);
        Assert.True(r is not null, grund);
        w.Raumplan.Fertigstellen(r!.Id);
        return w.Raumplan.Finde(r.Id)!;
    }

    [Fact]
    public void Skylobby_kostet_1800_Euro_plus_150_je_Meter_ueber_8()
    {
        var w = Motel();
        Assert.Equal(1800, w.Raumplan.Kosten("skylobby", 8));
        Assert.Equal(1800 + 3 * 150, w.Raumplan.Kosten("skylobby", 11));
        Assert.Equal(w.Raumplan.Kosten("zimmer_einfach"), w.Raumplan.Kosten("zimmer_einfach", 9));
    }

    [Fact]
    public void Prueffall118_Skylobby_erst_ab_dem_4_Stock_nur_einmal_und_nur_mit_Aufzughalt()
    {
        var w = Motel();
        Assert.Contains("ab dem 4. Stockwerk", w.Raumplan.Pruefe("skylobby", 16, 24, 3, deckePruefen: false).Grund);
        Assert.Contains("Aufzug", w.Raumbau.Anbieten("skylobby", 16, 24, 4).Grund);
        for (int k = 0; k <= 4; k++) Fertig(w, "aufzug", 15, 16, k);
        Assert.DoesNotContain("Aufzug", w.Raumbau.Anbieten("skylobby", 16, 24, 4).Grund ?? "");
        Fertig(w, "skylobby", 16, 24, 4);
        Assert.Contains("nur eine je Turm", w.Raumplan.Pruefe("skylobby", 16, 24, 6, deckePruefen: false).Grund);
        var ohne = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        ohne.NeuesMotel(3);
        Assert.Contains("Forschung", ohne.Raumplan.Pruefe("skylobby", 16, 24, 4, deckePruefen: false).Grund);
    }

    [Fact]
    public void Prueffall119_Skylobby_wirkt_mit_Aufzug_Ruf_Komfort_und_Freizeit()
    {
        var w = Motel();
        double rufVorher = w.Bewertung.Zusatz();
        var unten = Fertig(w, "zimmer_einfach", 20, 23, 2);
        var weit = Fertig(w, "zimmer_einfach", 20, 23, 7);
        var lobby = Fertig(w, "skylobby", 16, 24, 4);
        Assert.Null(w.Skylobby.Wirksam); // noch kein Aufzug
        Assert.NotNull(w.Skylobby.Grund(lobby));
        for (int k = 0; k <= 4; k++) Fertig(w, "aufzug", 15, 16, k);
        Assert.Equal(lobby.Id, w.Skylobby.Wirksam?.Id);
        Assert.Equal(rufVorher + 0.2, w.Bewertung.Zusatz(), 6);
        Assert.Equal(5, w.Skylobby.Komfort(unten));
        Assert.Equal(0, w.Skylobby.Komfort(weit)); // 3 Etagen weg
        Assert.Equal(0, w.Skylobby.Komfort(lobby)); // eigene Etage zählt nicht
    }

    [Fact]
    public void Prueffall174_Ohne_Strom_ist_die_Skylobby_zu()
    {
        var w = Motel();
        for (int k = 0; k <= 4; k++) Fertig(w, "aufzug", 15, 16, k);
        var lobby = Fertig(w, "skylobby", 16, 24, 4);
        var unten = Fertig(w, "zimmer_einfach", 20, 23, 3);
        double mitStrom = w.Bewertung.Zusatz();
        w.Skylobby.HatStrom = _ => false;
        Assert.Null(w.Skylobby.Wirksam);
        Assert.Contains("Kein Strom", w.Skylobby.Grund(lobby));
        Assert.Equal(mitStrom - w.Skylobby.Regeln.Ruf, w.Bewertung.Zusatz(), 6);
        Assert.Equal(0, w.Skylobby.Komfort(unten));
        // Im echten Spiel fragt die Skylobby das Stromnetz: ohne Kabel bleibt sie zu.
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        neu.NeuesMotel(3);
        neu.Forschung.AllesFrei = true;
        Assert.False(neu.Skylobby.HatStrom(Fertig(neu, "skylobby", 16, 24, 4)));
    }

    [Fact]
    public void Prueffall120_Funde_zaehlen_in_der_Skylobby_anderthalbmal()
    {
        var w = Motel();
        for (int k = 0; k <= 4; k++) Fertig(w, "aufzug", 15, 16, k);
        var lobby = Fertig(w, "skylobby", 16, 24, 4);
        var raum = Fertig(w, "ausstellungsraum", 24, 28, 0);
        Assert.Equal(6, w.Funde.PlaetzeIn(lobby));
        w.Funde.Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), new[] { new Fund(1, "muenzen", 5, -1), new Fund(2, "muenzen", 6, -1) }, 3);
        double basis = w.Funde.RufZusatz;
        Assert.True(w.Funde.Einlegen(raum, 0, 1, out _));
        double imRaum = w.Funde.RufZusatz - basis;
        Assert.True(w.Funde.Einlegen(lobby, 0, 2, out _));
        double inLobby = w.Funde.RufZusatz - basis - imRaum;
        Assert.Equal(imRaum * 1.5, inLobby, 6);
    }
}
