using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Umgebung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Karte der Umgebung, Schritt 3: Nachbargrundstücke (R10, Runde R44): Prüffälle 190–195.</summary>
public class NachbarlandTests
{
    private static Spielwelt Motel(int startzahl = 3, double sterne = 3)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(startzahl);
        w.Bewertung.Setzen(sterne, sterne, Array.Empty<Stimme>());
        w.Kasse.Buchen(Buchungsgruppe.Bau, "Probe", 50000, null);
        return w;
    }

    /// <summary>Kauft das nächste Grundstück und wartet einen Abriss ab.</summary>
    private static void KaufenUndWarten(Spielwelt w)
    {
        int tag = w.Kalender.Tag;
        Assert.True(w.Nachbarland.Kaufen(tag, out var grund), grund);
        if (w.Nachbarland.FreiAbTag is { } frei) w.Nachbarland.NeuerTag(frei, new());
    }

    private static int MitArt(int nummer, Nachbarart art) =>
        Enumerable.Range(1, 100).First(z => Motel(z).Nachbarland.Art(nummer) == art);

    [Fact]
    public void Prueffall190_Kauf_erst_ab_drei_Sternen()
    {
        var w = Motel(sterne: 2.5);
        Assert.False(w.Nachbarland.Kaufen(1, out var grund));
        Assert.Contains("3 Sternen", grund);
        Assert.Equal(30, w.Bauwerk.Grundstueck.BreiteMeter);
        w.Bewertung.Setzen(3, 3, Array.Empty<Stimme>());
        Assert.True(w.Nachbarland.Kaufen(1, out _));
    }

    [Fact]
    public void Prueffall191_Viermal_zehn_Meter_jeder_Kauf_50_Prozent_teurer()
    {
        var w = Motel();
        var grundpreise = new[] { 3000.0, 4500, 6750, 10125 };
        foreach (double grundpreis in grundpreise)
        {
            var a = w.Nachbarland.Angebot!;
            double faktor = a.Art switch { Nachbarart.AltesHaus => 0.8, Nachbarart.WeicherBoden => 0.7, _ => 1 };
            Assert.Equal(grundpreis * faktor, a.Preis, 0.51);
            double vorher = w.Kasse.Kontostand;
            KaufenUndWarten(w);
            Assert.Equal(vorher - a.Gesamt, w.Kasse.Kontostand, 0.01);
        }
        Assert.Equal(70, w.Bauwerk.Grundstueck.BreiteMeter);
        Assert.Equal(Raster.HoechstbreiteMeter, w.Bauwerk.Grundstueck.BreiteMeter);
        Assert.Null(w.Nachbarland.Angebot);
        Assert.False(w.Nachbarland.Kaufen(1, out _));
    }

    [Fact]
    public void Prueffall200_Bebautes_Nachbarland_bringt_Gaeste()
    {
        var w = Motel();
        KaufenUndWarten(w);
        KaufenUndWarten(w);
        double je = w.Nachbarland.Regeln.GaesteJeGrundstueck;
        double Gaeste(params Raum[] zimmer) => w.Nachbarland.Gaeste(zimmer);
        Raum Zimmer(int von, bool imBau = false) => new(900 + von, "zimmer_einfach", von, von + 3, 0, ImBau: imBau);
        Assert.True(je > 0);
        Assert.Equal(0, Gaeste(Zimmer(26))); // eigenes Grundstück
        Assert.Equal(0, Gaeste(Zimmer(30, imBau: true)));
        Assert.Equal(je, Gaeste(Zimmer(30), Zimmer(33))); // je Grundstück einmal
        Assert.Equal(2 * je, Gaeste(Zimmer(30), Zimmer(40)));
    }

    [Fact]
    public void Prueffall192_Jede_Art_kommt_vor_und_die_Reihenfolge_wechselt()
    {
        var folgen = Enumerable.Range(1, 20).Select(z => Motel(z).Nachbarland)
            .Select(n => string.Join(",", Enumerable.Range(1, 4).Select(n.Art))).ToList();
        Assert.All(folgen, f => Assert.Equal(3, f.Split(',').Distinct().Count()));
        Assert.True(folgen.Distinct().Count() > 3);
    }

    [Fact]
    public void Prueffall193_Altes_Haus_kostet_Abriss_und_drei_Tage()
    {
        var w = Motel(MitArt(1, Nachbarart.AltesHaus));
        Assert.Equal(2400 + 800, w.Nachbarland.Angebot!.Gesamt);
        Assert.True(w.Nachbarland.Kaufen(5, out _));
        Assert.Equal(30, w.Bauwerk.Grundstueck.BreiteMeter);
        Assert.False(w.Nachbarland.Kaufen(5, out _)); // erst fertig abreißen
        var meldungen = new List<Meldung>();
        w.Nachbarland.NeuerTag(7, meldungen);
        Assert.Equal(30, w.Bauwerk.Grundstueck.BreiteMeter);
        w.Nachbarland.NeuerTag(8, meldungen);
        Assert.Equal(40, w.Bauwerk.Grundstueck.BreiteMeter);
        Assert.Contains(meldungen, m => m.Text.Contains("40 m"));
    }

    [Fact]
    public void Prueffall194_Neues_Land_ist_bebaubar_verdeckt_und_aendert_das_alte_nicht()
    {
        var w = Motel(MitArt(1, Nachbarart.WeicherBoden));
        var g = w.Bauwerk.Grundstueck;
        g.Bohren(28);
        var alt = g.Boden.Abschnitte.ToList();
        Punkt unten = new(35 * Punkt.ViertelJeMeter, 0), oben = new(35 * Punkt.ViertelJeMeter, 12);
        Assert.Null(w.Bauwerk.Hinzufuegen(BauteilArt.Stuetze, "holz", unten, oben, out _));
        KaufenUndWarten(w);
        Assert.NotNull(w.Bauwerk.Hinzufuegen(BauteilArt.Stuetze, "holz", unten, oben, out var grund));
        Assert.Null(grund);
        Assert.Equal(alt, g.Boden.Abschnitte.Take(alt.Count));
        Assert.True(g.Boden.IstGebohrt(28));
        Assert.False(g.Boden.IstAufgedeckt(35, 0));
        Assert.All(Enumerable.Range(30, 10), m => Assert.Equal("moor", g.Boden.SchichtenBei(m + 0.5)[0].ArtId));
        var wiese = Motel(MitArt(1, Nachbarart.Wiese));
        KaufenUndWarten(wiese);
        Assert.NotEqual("moor", wiese.Bauwerk.Boden.SchichtenBei(35)[0].ArtId);
    }

    [Fact]
    public void Prueffall195_Spielstand_behaelt_Land_und_laufenden_Abriss()
    {
        var w = Motel(MitArt(2, Nachbarart.AltesHaus));
        KaufenUndWarten(w);
        Assert.True(w.Nachbarland.Kaufen(5, out _));
        var neu = Motel(3);
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(w.Nachbarland.Stand, neu.Nachbarland.Stand);
        Assert.Equal(40, neu.Bauwerk.Grundstueck.BreiteMeter);
        neu.Nachbarland.NeuerTag(8, new());
        Assert.Equal(50, neu.Bauwerk.Grundstueck.BreiteMeter);
        neu.NeuesMotel(4);
        Assert.Equal(0, neu.Nachbarland.Gekauft);
        Assert.Equal(30, neu.Bauwerk.Grundstueck.BreiteMeter);
    }
}
