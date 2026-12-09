using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 9 und Pruefung 35: Tragkraft nach Zustand, Alterung je Jahr, Reparaturkosten.</summary>
public class ZustandTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void Bei_60_Prozent_traegt_ein_Teil_80_Prozent()
    {
        var bw = Motel().Bauwerk;
        var decke = bw.Bauteile.Single(b => b.Art == BauteilArt.Decke);
        Assert.Equal(0.6, bw.ZustandVon(decke.Id), 6);
        Assert.Equal(0.8, bw.Tragfaktor(decke.Id), 6);
        double alt = bw.Statik.Fuer(decke.Id)!.Auslastung;
        bw.ZustandSetzen(decke.Id, 1);
        double neu = bw.Statik.Fuer(decke.Id)!.Auslastung;
        Assert.Equal(alt * 0.8, neu, 6);
    }

    [Fact]
    public void Startmotel_traegt_mit_60_Prozent_ohne_Warnung()
    {
        var bw = Motel().Bauwerk;
        Assert.All(bw.Statik.Teile.Values, t => Assert.True(t.Auslastung < 0.7, $"Teil {t.Id}: {t.Auslastung:P0}"));
    }

    [Fact]
    public void Ein_Jahr_Alterung_nach_Material()
    {
        var welt = Motel();
        var bw = welt.Bauwerk;
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Stuetze, "stahl", Punkt.AusMetern(25, 0), Punkt.AusMetern(25, 3), out _));
        var stahl = bw.Bauteile.Last();
        var holz = bw.Bauteile.First();
        welt.Instandhaltung.Altern(Instandhaltung.TageJeJahr);
        Assert.Equal(0.52, bw.ZustandVon(holz.Id), 6);
        Assert.Equal(0.97, bw.ZustandVon(stahl.Id), 6);
        Assert.All(welt.Raumplan.Raeume, r => Assert.Equal(0.52, r.Zustand, 6));
    }

    [Fact]
    public void Tagesabschluss_altert_nur_im_Motel()
    {
        var welt = Motel();
        var id = welt.Bauwerk.Bauteile.First().Id;
        welt.Zeit.SetzeTempo(1);
        welt.Zeit.Voranschreiten(24);
        Assert.Equal(0.6 - 0.08 / 28, welt.Bauwerk.ZustandVon(id), 6);
    }

    [Fact]
    public void Reparatur_kostet_einen_halben_Prozent_des_Baupreises_je_Prozentpunkt()
    {
        var welt = Motel();
        var kaputt = welt.Raumplan.Raeume.Single(r => r.Kaputt);
        Assert.Equal(90, welt.Instandhaltung.ReparaturEuro(kaputt), 6); // Bauplan 6: Reparatur 90 €
        var rezeption = welt.Raumplan.Raeume.First(r => r.ArtId == "rezeption");
        Assert.Equal(40 * 0.005 * 250, welt.Instandhaltung.ReparaturEuro(rezeption), 6);
        Assert.Equal(90, welt.Instandhaltung.Reparieren(kaputt, out _), 6);
        var heil = welt.Raumplan.Finde(kaputt.Id)!;
        Assert.False(heil.Kaputt);
        Assert.Equal(1, heil.Zustand);

        var teil = welt.Bauwerk.Bauteile.First();
        double preis = welt.Bauwerk.Katalog.Berechne(teil).PreisEuro;
        Assert.Equal(40 * 0.005 * preis, welt.Instandhaltung.Reparieren(teil, out _), 6);
        Assert.Equal(1, welt.Bauwerk.ZustandVon(teil.Id));
        Assert.Equal(0, welt.Instandhaltung.ReparaturEuro(teil));
    }

    [Fact]
    public void Zustand_kommt_mit_dem_Spielstand_zurueck()
    {
        var welt = Motel();
        welt.Instandhaltung.Altern(10);
        var json = Spielstand.Speichern(welt);
        var neu = Motel();
        neu.Sandkasten();
        Spielstand.Laden(neu, json);
        Assert.Equal(welt.Bauwerk.Zustaende, neu.Bauwerk.Zustaende);
        Assert.Equal(json, Spielstand.Speichern(neu));
    }
}
