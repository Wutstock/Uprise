using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Prueffaelle 20 bis 26 aus Bauplan 0.3, Abschnitt 7: Boden, Fundament, Einsinken, Schraeglage, Spielstand.</summary>
public class BodenTests
{
    private static readonly Regelwerk Regeln = Regelwerk.Standard();
    private const double G = Statikrechnung.Erdbeschleunigung;

    private static Bauwerk Mit(Bodenkarte boden) => new(Materialkatalog.Standard(), Regeln, boden);

    /// <summary>Moor 0–2 m, darunter Lehm bis 5 m, dann Fels.</summary>
    private static readonly Schicht[] MoorUeberLehm =
    {
        new("moor", 2), new("lehm", 5), new("fels", Schicht.Endlos),
    };

    /// <summary>Holzbau mit drei Stuetzenreihen (x, x+4, x+8) und Decken, <paramref name="stockwerke"/> hoch.</summary>
    private static List<Bauteil> Holzbau(Bauwerk bw, double x, int stockwerke)
    {
        var fuesse = new List<Bauteil>();
        for (int s = 0; s < stockwerke; s++)
        {
            double y = s * 3;
            foreach (double dx in new[] { 0.0, 4, 8 })
            {
                var st = bw.Setze(BauteilArt.Stuetze, "holz", M(x + dx, y), M(x + dx, y + 3));
                if (s == 0) fuesse.Add(st);
            }
            bw.Setze(BauteilArt.Decke, "holz", M(x, y + 3), M(x + 8, y + 3));
        }
        return fuesse;
    }

    [Fact]
    public void Zufallsboden_deckt_das_Gelaende_ab_und_hat_in_der_Mitte_kein_Moor()
    {
        for (int startzahl = 0; startzahl < 50; startzahl++)
        {
            var k = Bodenkarte.Zufall(startzahl, Regeln);
            Assert.Equal(0, k.Abschnitte[0].VonMeter);
            Assert.Equal(Raster.BaugelaendeBreiteMeter, k.Abschnitte[^1].BisMeter);
            for (int i = 1; i < k.Abschnitte.Count; i++)
                Assert.Equal(k.Abschnitte[i - 1].BisMeter, k.Abschnitte[i].VonMeter);
            Assert.All(k.Abschnitte, a => Assert.True(a.BisMeter - a.VonMeter >= 6));
            Assert.NotEqual("moor", k.ArtBei(Raster.BaugelaendeBreiteMeter / 2, 0, Regeln).Id);
            Assert.All(k.Abschnitte, a => Assert.Equal("fels", a.Schichten[^1].ArtId));
            // Gleiche Startzahl, gleicher Boden.
            Assert.Equal(Bodenkarte.Zufall(startzahl, Regeln).Beschreibung(5, Regeln), k.Beschreibung(5, Regeln));
        }
    }

    [Fact]
    public void Schichtgrenze_zaehlt_die_untere_Schicht_und_Bohrung_wird_gemerkt()
    {
        var k = Bodenkarte.Geteilt(32, MoorUeberLehm, MoorUeberLehm);
        Assert.Equal("moor", k.ArtBei(10, 1.9, Regeln).Id);
        Assert.Equal("lehm", k.ArtBei(10, 2, Regeln).Id);
        Assert.Equal("fels", k.ArtBei(10, 5, Regeln).Id);
        Assert.Equal("0–2 m Moor · 2–5 m Lehm · ab 5 m Fels", k.Beschreibung(10, Regeln));
        var bw = Mit(k);
        Assert.True(bw.Grundstueck.Bohren(10));
        Assert.False(bw.Grundstueck.Bohren(10));
        Assert.True(bw.Boden.IstGebohrt(10));
    }

    [Fact]
    public void Moor_streut_zwischen_70_und_130_Prozent()
    {
        var k = Bodenkarte.Zufall(7, Regeln);
        var moor = Regeln.Bodenart("moor");
        var werte = Enumerable.Range(0, 64).Select(x => k.Streufaktor(x, moor)).ToList();
        Assert.All(werte, w => Assert.InRange(w, 0.7, 1.3));
        Assert.True(werte.Max() - werte.Min() > 0.3, "Moor sinkt ungleich ein.");
        Assert.Equal(1, k.Streufaktor(3, Regeln.Bodenart("fels")));
    }

    [Theory]
    [InlineData(0.79, 0)]
    [InlineData(0.8, 0.5)]
    [InlineData(0.99, 0.5)]
    [InlineData(1.0, 3)]
    [InlineData(1.2, 10)]
    [InlineData(3.0, 10)]
    public void Einsinken_nach_Tabelle(double anteil, double cm) => Assert.Equal(cm, Regeln.CmJeTag(anteil));

    [Fact]
    public void Fall20_Bodendruck_ohne_und_mit_Fundament()
    {
        var bw = NeuesBauwerk();
        var s = bw.Setze(BauteilArt.Stuetze, "holz", M(5, 0), M(5, 3));
        bw.TestlastSetzen(M(5, 3), 10, out _);
        double last = 10 * G + Statikrechnung.LastJeMeterKN(s, bw.Katalog) * 3;
        var fuss = Assert.Single(bw.Gruendungen());
        Assert.Null(fuss.FundamentId);
        Assert.Equal(0.2 * 6, fuss.FlaecheM2, 9);
        Assert.Equal(last / 1.2, fuss.DruckKNm2, 6);

        var f = bw.Setze(BauteilArt.Fundament, "stahlbeton", M(3.5, 0), M(6.5, 0));
        var g = Assert.Single(bw.Gruendungen());
        Assert.Equal(f.Id, g.FundamentId);
        Assert.Equal(18, g.FlaecheM2, 9);
        Assert.Equal(last / 18, g.DruckKNm2, 6);
        Assert.Equal("fels", g.Boden.Id);
    }

    [Fact]
    public void Fall21_Holzbau_mit_4_Stockwerken_sinkt_auf_Fels_nicht_auf_Moor_schon()
    {
        var fels = Mit(Bodenkarte.Einheitlich("fels"));
        Holzbau(fels, 10, 4);
        Assert.All(fels.Gruendungen(), g => Assert.Equal(0, g.CmJeTag));

        var moor = Mit(Bodenkarte.Einheitlich("moor"));
        Holzbau(moor, 10, 4);
        Assert.All(moor.Gruendungen(), g => Assert.True(g.CmJeTag >= 10 * 0.7, $"{g.Anteil:P0} sinkt {g.CmJeTag} cm"));
        var zeit = new Zeitlauf(moor);
        zeit.Voranschreiten(24);
        Assert.All(moor.Gruendungen(), g => Assert.True(moor.Setzungen.Fuss(g.XVon) > 0.05));
    }

    [Fact]
    public void Fall22_Tiefes_Fundament_reicht_durch_das_Moor_in_den_Lehm()
    {
        foreach (int tiefe in new[] { 1, 3 })
        {
            var bw = Mit(Bodenkarte.Geteilt(32, MoorUeberLehm, MoorUeberLehm));
            foreach (double x in new[] { 10.0, 14, 18 })
                Assert.NotNull(bw.Hinzufuegen(BauteilArt.Fundament, "mauerwerk", M(x - 0.5, 0), M(x + 0.5, 0), out _, tiefe));
            Holzbau(bw, 10, 4);
            var gruendungen = bw.Gruendungen();
            Assert.Equal(3, gruendungen.Count);
            if (tiefe == 1)
            {
                Assert.All(gruendungen, g => Assert.Equal("moor", g.Boden.Id));
                Assert.Contains(gruendungen, g => g.CmJeTag > 0);
            }
            else
            {
                Assert.All(gruendungen, g => Assert.Equal("lehm", g.Boden.Id));
                Assert.All(gruendungen, g => Assert.Equal(0, g.CmJeTag));
            }
        }
    }

    [Fact]
    public void Fall23_Halb_Fels_halb_Moor_der_Bau_auf_einem_Fundament_wird_schief_und_kippt()
    {
        // Ein durchgehendes Fundament ist starr: es sinkt auf der Moorseite ein und kippt den ganzen Turm.
        var felsLinks = new[] { new Schicht("fels", Schicht.Endlos) };
        var bw = Mit(Bodenkarte.Geteilt(14, felsLinks, MoorUeberLehm));
        bw.Setze(BauteilArt.Fundament, "stahlbeton", M(9.5, 0), M(18.5, 0));
        for (int s = 0; s < 10; s++)
        {
            double y = s * 3;
            foreach (double dx in new[] { 0.0, 4, 8 }) bw.Setze(BauteilArt.Stuetze, "stahlbeton", M(10 + dx, y), M(10 + dx, y + 3));
            bw.Setze(BauteilArt.Decke, "stahlbeton", M(10, y + 3), M(18, y + 3));
        }
        var g = Assert.Single(bw.Gruendungen());
        Assert.Equal(("fels", "moor"), (g.Links.Id, g.Rechts.Id));
        Assert.Equal(0, g.CmJeTagLinks);
        Assert.True(g.CmJeTagRechts >= 3);

        var zeit = new Zeitlauf(bw);
        var meldungen = new List<(double Stunde, Meldung M)>();
        for (int stunde = 0; stunde < 24 * 10 && bw.Anzahl > 5; stunde++)
            meldungen.AddRange(zeit.Voranschreiten(1).Select(m => ((double)stunde, m)));

        var schraeg = meldungen.Where(m => m.M.Art == Meldungsart.Schraeglage).ToList();
        Assert.NotEmpty(schraeg);
        Assert.Contains("Türen", schraeg[0].M.Text);
        // Norman R23-2 (16.12.2026): Setzung höchstens 1 mm je Spielstunde – schief wird es erst nach einigen Tagen.
        Assert.True(schraeg[0].Stunde < 24 * 5, $"Nach spaetestens fuenf Tagen ist die Schraeglage sichtbar (war {schraeg[0].Stunde} Std.).");
        // Die Schieflast waechst, bis etwas nachgibt: erst Warnung, dann Einsturz.
        int warnung = meldungen.FindIndex(m => m.M.Art == Meldungsart.Warnung);
        int einsturz = meldungen.FindIndex(m => m.M.Art == Meldungsart.Einsturz);
        Assert.True(warnung >= 0 && einsturz > warnung, "Vorwarnung vor dem Einsturz.");
    }

    [Fact]
    public void Fall23_Einzelne_Fuesse_auf_ungleichem_Boden_reissen_das_Tragwerk()
    {
        // Ohne gemeinsames Fundament sinken die Fuesse verschieden ein: Setzungsrisse, Warnung, Bruch.
        var felsLinks = new[] { new Schicht("fels", Schicht.Endlos) };
        var bw = Mit(Bodenkarte.Geteilt(13, felsLinks, MoorUeberLehm));
        Holzbau(bw, 10, 3);
        var zeit = new Zeitlauf(bw);
        var meldungen = new List<(int Stunde, Meldung M)>();
        for (int stunde = 0; stunde < 24 * 10; stunde++) meldungen.AddRange(zeit.Voranschreiten(1).Select(m => (stunde, m)));
        // Norman R23-2: Setzung langsam (höchstens 1 mm je Spielstunde) → erst Überlast-Warnung, dann Zeit, dann Bruch.
        var warnung = meldungen.First(m => m.M.Art == Meldungsart.Warnung && !m.M.Text.StartsWith("Fundament fehlt"));
        var einsturz = meldungen.First(m => m.M.Art == Meldungsart.Einsturz);
        Assert.True(einsturz.Stunde - warnung.Stunde >= 4, $"Zeit zum Reagieren: Warnung {warnung.Stunde} Std., Bruch {einsturz.Stunde} Std.");
    }

    [Fact]
    public void Fall23_Rechte_Seite_tiefer_heisst_Neigung_im_Uhrzeigersinn()
    {
        var bw = NeuesBauwerk();
        var fuesse = Holzbau(bw, 10, 2);
        bw.Setzungen.SetzeFuss(fuesse[2].Start.X, 0.08);
        bw.Setzungen.SetzeFuss(fuesse[1].Start.X, 0.04);
        bw.Grundstueck.SetzungGeaendert();
        var neigung = Assert.Single(bw.Statik.Neigungen);
        Assert.True(neigung.NeigungRad < 0);
        Assert.Equal(Math.Atan(0.08 / 8) * 180 / Math.PI, neigung.Grad, 2);
    }

    [Fact]
    public void Fall24_Gleichmaessiges_Einsinken_aendert_keine_Kraefte()
    {
        var bw = NeuesBauwerk();
        var fuesse = Holzbau(bw, 10, 2);
        var vorher = bw.Statik;
        foreach (var f in fuesse) bw.Setzungen.SetzeFuss(f.Start.X, 0.05);
        bw.Grundstueck.SetzungGeaendert();
        var nachher = bw.Statik;
        foreach (var t in vorher.Teile.Values)
        {
            Assert.Equal(t.NormalkraftKN, nachher.Fuer(t.Id)!.NormalkraftKN, 6);
            Assert.Equal(t.MomentKNm, nachher.Fuer(t.Id)!.MomentKNm, 6);
        }
        var oben = bw.Bauteile.Last(b => b.IstSenkrecht);
        var (_, ende) = nachher.EndVerschiebung(oben.Id)!.Value;
        Assert.Equal(-0.05 + vorher.EndVerschiebung(oben.Id)!.Value.Ende.Dy, ende.Dy, 6);
    }

    [Fact]
    public void Fall24_Schraeges_Einsinken_dreht_den_Bau_starr()
    {
        var bw = NeuesBauwerk();
        var fuesse = Holzbau(bw, 10, 2);
        double theta = 0.01; // Rad, rechte Seite tiefer
        foreach (var f in fuesse) bw.Setzungen.SetzeFuss(f.Start.X, theta * (f.Start.XMeter - 10));
        bw.Grundstueck.SetzungGeaendert();
        var e = bw.Statik;
        var oben = bw.Bauteile.Where(b => b.IstSenkrecht).OrderByDescending(b => b.Ende.Y).First();
        var (_, ende) = e.EndVerschiebung(oben.Id)!.Value;
        // Starre Drehung im Uhrzeigersinn um den Fuss: oben geht es nach rechts um θ·h (plus etwas Schieflast).
        Assert.InRange(ende.Dx, theta * 6 * 0.99, theta * 6 * 1.2);
    }

    [Fact]
    public void Fall25_Ungleiches_Einsinken_biegt_den_Traeger_doppelt_so_stark_bei_doppeltem_Weg()
    {
        double Zusatz(double setzung)
        {
            var bw = NeuesBauwerk();
            bw.Setze(BauteilArt.Stuetze, "stahl", M(0, 0), M(0, 3));
            var mitte = bw.Setze(BauteilArt.Stuetze, "stahl", M(5, 0), M(5, 3));
            bw.Setze(BauteilArt.Stuetze, "stahl", M(10, 0), M(10, 3));
            var t = bw.Setze(BauteilArt.Traeger, "stahl", M(0, 3), M(10, 3));
            // Last auf der Mitte, damit der Fuss auf den Boden drueckt: ein Fuss, an dem der Boden ziehen muesste, sinkt
            // nur so weit mit, wie der Bau ihn traegt (Normans Test 0.6, T-104); dann waere es nicht mehr linear.
            Assert.NotNull(bw.TestlastSetzen(M(5, 3), 20, out _));
            double ohne = bw.Statik.Schnitt(t.Id, 5)!.Value.M;
            bw.Setzungen.SetzeFuss(mitte.Start.X, setzung);
            bw.Grundstueck.SetzungGeaendert();
            return bw.Statik.Schnitt(t.Id, 5)!.Value.M - ohne;
        }
        double einfach = Zusatz(0.01), doppelt = Zusatz(0.02);
        Assert.True(einfach > 0, "Sinkt die Mitte ein, haengt der Traeger dort durch.");
        Assert.Equal(2 * einfach, doppelt, 6);
    }

    [Fact]
    public void Fundament_nur_aus_Stein_oder_Stahlbeton_auf_der_Bodenlinie_1_bis_3_m_tief()
    {
        var bw = NeuesBauwerk();
        Assert.Null(bw.Hinzufuegen(BauteilArt.Fundament, "holz", M(0, 0), M(2, 0), out var grund));
        Assert.Contains("Mauerwerk", grund);
        Assert.Null(bw.Hinzufuegen(BauteilArt.Fundament, "stahlbeton", M(0, 3), M(2, 3), out grund));
        Assert.Contains("Bodenlinie", grund);
        Assert.Null(bw.Hinzufuegen(BauteilArt.Fundament, "stahlbeton", M(0, 0), M(2, 0), out grund, 4));
        var f = bw.Hinzufuegen(BauteilArt.Fundament, "stahlbeton", M(0, 0), M(4, 0), out grund, 2);
        Assert.NotNull(f);
        Assert.Equal(2, f!.TiefeMeter);
        Assert.Null(bw.Hinzufuegen(BauteilArt.Fundament, "mauerwerk", M(3, 0), M(6, 0), out grund));
        Assert.Contains("Überlappt", grund);
        bw.Setze(BauteilArt.Decke, "holz", M(0, 0), M(4, 0)); // Bodenplatte auf dem Fundament geht
        bw.Setze(BauteilArt.Stuetze, "holz", M(2, 0), M(2, 3));
        var preis = bw.Katalog.Berechne(f);
        Assert.Equal((40 + 30) * 4, preis.PreisEuro, 6);
        Assert.Equal(0, preis.GewichtKg);
        Assert.True(bw.Statik.Fuer(f.Id)!.AufDemBoden);
    }

    [Fact]
    public void Fall26_Spielstand_behaelt_Boden_Fundamente_Einsinken_Schaden_Truemmer_und_Uhr()
    {
        var bw = Mit(Bodenkarte.Zufall(42, Regeln));
        bw.Grundstueck.Bohren(12);
        var f = bw.Hinzufuegen(BauteilArt.Fundament, "mauerwerk", M(9, 0), M(11, 0), out _, 2)!;
        var s = bw.Setze(BauteilArt.Stuetze, "holz", M(10, 0), M(10, 3));
        var frei = bw.Setze(BauteilArt.Stuetze, "holz", M(20, 0), M(20, 3));
        bw.Setzungen.SetzeFundament(f.Id, 0.01, 0.02);
        bw.Setzungen.SetzeFuss(frei.Start.X, 0.03);
        bw.SetzeSchaden(s.Id, 0.4);
        var weg = bw.Setze(BauteilArt.Stuetze, "holz", M(30, 0), M(30, 3));
        Versagensrechnung.Kette(bw, new[] { weg.Id });
        bw.Spielminuten = 3 * 24 * 60 + 75;
        var json = Spielstand.Speichern(bw);

        var neu = NeuesBauwerk();
        Spielstand.Laden(neu, json);
        Assert.Equal(json, Spielstand.Speichern(neu));
        Assert.Equal(42, neu.Boden.Startzahl);
        Assert.True(neu.Boden.IstGebohrt(12));
        Assert.Equal(2, neu.Finde(f.Id)!.TiefeMeter);
        Assert.Equal((0.01, 0.02), neu.Setzungen.Fundament(f.Id));
        Assert.Equal(0.03, neu.Setzungen.Fuss(frei.Start.X));
        Assert.Equal(0.4, neu.SchadenVon(s.Id));
        Assert.Single(neu.Grundstueck.Truemmer);
        Assert.Equal("Tag 4 · 01:15", new Zeitlauf(neu).Uhrzeit);
    }

    [Fact]
    public void Fall26_Spielstand_aus_Stufe_0_2_bekommt_den_Standardboden()
    {
        const string alt = """
            { "format": 1, "stufe": "0.2", "naechsteId": 2,
              "bauteile": [ { "id": 1, "art": "Stuetze", "material": "holz", "x1": 8, "y1": 0, "x2": 8, "y2": 12 } ] }
            """;
        var bw = NeuesBauwerk();
        Spielstand.Laden(bw, alt);
        Assert.Equal(1, bw.Anzahl);
        Assert.Equal(Bodenkarte.Zufall(0, Regeln).Beschreibung(30, Regeln), bw.Boden.Beschreibung(30, Regeln));
        Assert.Equal("Tag 1 · 08:00", new Zeitlauf(bw).Uhrzeit);
        Assert.True(bw.Setzungen.Leer);
    }
}
