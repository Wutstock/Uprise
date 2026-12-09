using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Teil B: Kalender, Startgrundstueck, Startmotel, Spielwelt und Spielstand.</summary>
public class WeltTests
{
    private static Spielwelt NeueWelt() =>
        new(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());

    [Theory]
    [InlineData(0, Jahreszeit.Fruehling, 1, 1, "Frühling · Tag 1/7 · 00:00")]
    [InlineData(2 * 1440 + 14 * 60 + 20, Jahreszeit.Fruehling, 3, 1, "Frühling · Tag 3/7 · 14:20")]
    [InlineData(7 * 1440, Jahreszeit.Sommer, 1, 1, "Sommer · Tag 1/7 · 00:00")]
    [InlineData(27 * 1440 + 23 * 60 + 59, Jahreszeit.Winter, 7, 1, "Winter · Tag 7/7 · 23:59")]
    [InlineData(28 * 1440, Jahreszeit.Fruehling, 1, 2, "Frühling · Tag 1/7 · 00:00")]
    public void Kalender_zaehlt_Jahreszeiten_zu_7_Tagen(double minuten, Jahreszeit j, int tag, int jahr, string anzeige)
    {
        var k = new Kalender(minuten);
        Assert.Equal(j, k.Jahreszeit);
        Assert.Equal(tag, k.TagDerJahreszeit);
        Assert.Equal(jahr, k.Jahr);
        Assert.Equal(anzeige, k.Anzeige);
    }

    [Fact]
    public void Tagesabschluss_um_Mitternacht_und_Jahreszeitabschluss_nach_7_Tagen()
    {
        var welt = NeueWelt();
        welt.NeuesMotel(1);
        var tage = new List<int>();
        var jahreszeiten = new List<Jahreszeit>();
        welt.Kalendersystem.Tagesabschluss += (k, _) => tage.Add(k.Tag);
        welt.Kalendersystem.Jahreszeitabschluss += (k, _) => jahreszeiten.Add(k.Jahreszeit);
        for (int i = 0; i < 8 * 24 * 7; i++) welt.Zeit.Voranschreiten(1 / 7.0); // krumme Schritte
        Assert.Equal(Enumerable.Range(2, 8), tage);
        Assert.Equal(new[] { Jahreszeit.Sommer }, jahreszeiten);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    public void Startgrundstueck_ist_30_m_Lehm_mit_Moorlinse_neben_dem_Motel(int startzahl)
    {
        var s = Startwerte.Standard();
        var boden = Startmotel.Grundstueck(s, startzahl);
        var regeln = Regelwerk.Standard();
        Assert.Equal(30, boden.BreiteMeter);
        var moor = Enumerable.Range(0, 30).Where(m => boden.ArtBei(m + 0.5, 0, regeln).Id == "moor").ToList();
        Assert.InRange(moor.Count, 3, 5);
        Assert.True(moor.Min() >= s.MotelLinksM + s.MotelBreiteM, "keine Moorlinse unter dem Motel");
        Assert.Equal("lehm", boden.ArtBei(moor[0] + 0.5, 3.5, regeln).Id);
    }

    [Fact]
    public void Neues_Motel_steht_trägt_und_sinkt_nicht_ein()
    {
        var welt = NeueWelt();
        welt.NeuesMotel(7);
        var bw = welt.Bauwerk;
        Assert.Equal(Spielart.Motel, welt.Art);
        Assert.Equal(30, bw.Grundstueck.BreiteMeter);
        Assert.Equal(7, bw.Anzahl); // 6 Stuetzen, 1 Decke
        Assert.Null(bw.Statik.Fehler);
        Assert.All(bw.Statik.Teile.Values, t => Assert.True(t.Auslastung < 0.7, $"Teil {t.Id}: {t.Auslastung:P0}"));
        Assert.Equal("Frühling · Tag 1/7 · 08:00", welt.Uhrzeit);
        welt.Zeit.Voranschreiten(48);
        Assert.True(bw.Setzungen.Leer);
        Assert.Empty(bw.Grundstueck.Truemmer);
    }

    [Fact]
    public void Im_Motel_endet_das_Baugelaende_bei_30_m()
    {
        var welt = NeueWelt();
        welt.NeuesMotel(1);
        var r = welt.Bauwerk.Pruefe(BauteilArt.Stuetze, "holz", new Punkt(31 * 4, 0), new Punkt(31 * 4, 12));
        Assert.False(r.Erlaubt);
        welt.Sandkasten();
        Assert.True(welt.Bauwerk.Pruefe(BauteilArt.Stuetze, "holz", new Punkt(31 * 4, 0), new Punkt(31 * 4, 12)).Erlaubt);
        Assert.Equal(Spielart.Sandkasten, welt.Art);
        Assert.Equal(0, welt.Bauwerk.Anzahl);
        Assert.Equal("Tag 1 · 08:00", welt.Uhrzeit);
    }

    [Fact]
    public void Motel_Spielstand_behaelt_Spielart_Grundstueck_und_Uhr()
    {
        var welt = NeueWelt();
        welt.NeuesMotel(5);
        welt.Zeit.Voranschreiten(30);
        var json = Spielstand.Speichern(welt);
        var neu = NeueWelt();
        Spielstand.Laden(neu, json);
        Assert.Equal(Spielart.Motel, neu.Art);
        Assert.Equal(welt.Uhrzeit, neu.Uhrzeit);
        Assert.Equal(30, neu.Bauwerk.Grundstueck.BreiteMeter);
        Assert.Equal(json, Spielstand.Speichern(neu));
    }

    [Fact]
    public void Alter_Spielstand_ohne_Spielart_ist_Sandkasten()
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        Beispielbauten.Alle[0].Bauen(bw);
        var welt = NeueWelt();
        welt.NeuesMotel(1);
        Spielstand.Laden(welt, Spielstand.Speichern(bw));
        Assert.Equal(Spielart.Sandkasten, welt.Art);
    }
}
