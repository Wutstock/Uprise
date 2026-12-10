using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Turm-Übersicht: Bestwerte und Meilensteine (Norman 10.12.2026, Spieltest 0.5, T-71).</summary>
public class MeilensteineTests
{
    private static readonly Meilenstein[] Katalog =
    {
        new("g5", "5 Gäste", Meilensteine.Gaeste, 5),
        new("s3", "3 Sterne", Meilensteine.Sterne, 3),
    };

    [Fact]
    public void Bestwert_bleibt_und_Meilenstein_meldet_sich_einmal()
    {
        var werte = new Dictionary<string, double> { [Meilensteine.Gaeste] = 3, [Meilensteine.Sterne] = 2 };
        double minuten = 0;
        var m = new Meilensteine(Katalog, () => werte, () => minuten);
        var meldungen = new List<Meldung>();
        m.Messen(meldungen);
        Assert.Empty(meldungen);
        Assert.Equal(new Rekord(3, 1), m.Rekorde[Meilensteine.Gaeste]);

        minuten = Kalender.MinutenJeTag + 60; // Tag 2
        werte[Meilensteine.Gaeste] = 6;
        m.Messen(meldungen);
        var meldung = Assert.Single(meldungen);
        Assert.Contains("5 Gäste", meldung.Text);
        Assert.Equal(2, m.Erreicht["g5"]);
        Assert.Equal(new Rekord(6, 2), m.Rekorde[Meilensteine.Gaeste]);

        werte[Meilensteine.Gaeste] = 1; // weniger Gäste: Bestwert bleibt, keine neue Meldung
        m.Messen(meldungen);
        Assert.Single(meldungen);
        Assert.Equal(6, m.Rekorde[Meilensteine.Gaeste].Hoechst);
    }

    [Fact]
    public void Misst_nur_einmal_je_Spielstunde_und_im_Sandkasten_nichts()
    {
        int gemessen = 0;
        double minuten = 10;
        var m = new Meilensteine(Katalog, () => { gemessen++; return new Dictionary<string, double>(); }, () => minuten);
        var meldungen = new List<Meldung>();
        m.Fortschreiten(0.1, meldungen);
        minuten = 50;
        m.Fortschreiten(0.1, meldungen);
        Assert.Equal(1, gemessen);
        minuten = 61;
        m.Fortschreiten(0.1, meldungen);
        Assert.Equal(2, gemessen);
        Assert.Empty(m.Rekorde); // leere Messung (Sandkasten) merkt nichts
    }

    [Fact]
    public void Katalog_steht_in_der_Datendatei()
    {
        var katalog = Meilensteine.Standard();
        Assert.Contains(katalog, x => x.Id == "erster_gast" && x.Wert == Meilensteine.Gaeste);
        Assert.All(katalog, x => Assert.True(x.Schwelle > 0));
        Assert.Equal(katalog.Count, katalog.Select(x => x.Id).Distinct().Count());
    }

    [Fact]
    public void Motel_misst_Bestwerte_und_Spielstand_behaelt_sie()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        welt.Zeit.Voranschreiten(26);
        Assert.True(welt.Meilensteine.Rekorde.ContainsKey(Meilensteine.Zimmer));
        Assert.True(welt.Meilensteine.Rekorde[Meilensteine.Stockwerke].Hoechst >= 1);
        var json = Spielstand.Speichern(welt);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal(welt.Meilensteine.Rekorde.OrderBy(r => r.Key), neu.Meilensteine.Rekorde.OrderBy(r => r.Key));
        Assert.Equal(welt.Meilensteine.Erreicht.OrderBy(r => r.Key), neu.Meilensteine.Erreicht.OrderBy(r => r.Key));
        Assert.Equal(json, Spielstand.Speichern(neu));
    }
}
