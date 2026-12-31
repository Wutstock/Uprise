using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using Uprise.Core.Wetter;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Paket Hochbau mit Stahl, Schritt 1 (Norman R45-1, 31.12.2026 „Ja, mit Wind bauen“): Prüffälle 234–247, 249 und 250 (248: Balance12Tests).</summary>
public class HochbauTests
{
    private const double Feld = 3;

    /// <summary>Stahlturm: Stützen alle 3 m, je Stockwerk eine Decke; im mittleren Feld auf Wunsch ein Windverband.</summary>
    private static Bauwerk Turm(int stockwerke, double breiteM, bool verband = false, string stuetzen = "stahl", Bauwerk? bw = null)
    {
        bw ??= NeuesBauwerk();
        double mitte = Math.Floor((breiteM / Feld - 1) / 2) * Feld;
        for (int s = 0; s < stockwerke; s++)
        {
            for (double x = 0; x <= breiteM; x += Feld) bw.Setze(BauteilArt.Stuetze, stuetzen, M(x, 3 * s), M(x, 3 * s + 3));
            bw.Setze(BauteilArt.Decke, "stahl", M(0, 3 * s + 3), M(breiteM, 3 * s + 3));
            if (verband) bw.Setze(BauteilArt.Windverband, "stahl", M(mitte, 3 * s), M(mitte + Feld, 3 * s + 3));
        }
        return bw;
    }

    private static double Hoechste(Statik.Statikergebnis e)
    {
        Assert.True(e.Berechnet, e.Fehler);
        return e.Teile.Values.Max(t => t.Auslastung);
    }

    private static Spielwelt Motel(int startzahl = 3)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(startzahl);
        w.Kasse.Buchen(Geld.Buchungsgruppe.Finanzierung, "Test", 100_000);
        return w;
    }

    private static void Erforschen(Spielwelt w, params string[] ids) =>
        w.Forschung.Setzen(w.Forschung.Fertig.Concat(ids).ToList(), new Dictionary<string, double>(), new Dictionary<string, double>(), Array.Empty<string>(), 0);

    /// <summary>Turm neben dem Startmotel; Holz-Startmotel bleibt links stehen.</summary>
    private static void TurmDaneben(Spielwelt w, int stockwerke)
    {
        for (int s = 0; s < stockwerke; s++)
        {
            w.Bauwerk.Setze(BauteilArt.Stuetze, "stahl", M(22, 3 * s), M(22, 3 * s + 3));
            w.Bauwerk.Setze(BauteilArt.Stuetze, "stahl", M(28, 3 * s), M(28, 3 * s + 3));
            w.Bauwerk.Setze(BauteilArt.Decke, "stahl", M(22, 3 * s + 3), M(28, 3 * s + 3));
        }
    }

    [Fact]
    public void Prueffall234_Gebaut_wird_bis_150_m()
    {
        var bw = NeuesBauwerk();
        Assert.True(bw.Pruefe(BauteilArt.Stuetze, "stahl", M(2, 147), M(2, 150), auflagerPruefen: false).Erlaubt);
        Assert.False(bw.Pruefe(BauteilArt.Stuetze, "stahl", M(2, 148), M(2, 151), auflagerPruefen: false).Erlaubt);
    }

    [Fact]
    public void Prueffall235_Windverband_braucht_zwei_Stuetzen_und_faellt_ohne_sie()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "stahl", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "stahl", M(6, 0), M(6, 3));
        bw.Setze(BauteilArt.Decke, "stahl", M(0, 3), M(6, 3));
        Assert.False(bw.Pruefe(BauteilArt.Windverband, "holz", M(0, 0), M(6, 3)).Erlaubt); // nur Stahl
        Assert.False(bw.Pruefe(BauteilArt.Windverband, "stahl", M(0, 0), M(5, 3)).Erlaubt); // rechts keine Stütze
        Assert.False(bw.Pruefe(BauteilArt.Windverband, "stahl", M(0, 0), M(6, 6)).Erlaubt); // zwei Stockwerke
        var v = bw.Setze(BauteilArt.Windverband, "stahl", M(0, 0), M(6, 3));
        Assert.False(bw.Pruefe(BauteilArt.Windverband, "stahl", M(0, 0), M(6, 3)).Erlaubt); // schon einer da
        Assert.Equal(120, bw.Katalog.Berechne(v).PreisEuro);
        var rechts = bw.Bauteile.First(b => b.Art == BauteilArt.Stuetze && b.Start.X == M(6, 0).X);
        Assert.Contains(bw.MitEinsturz(rechts.Id), b => b.Id == v.Id);
        // Auf Streben steht nichts, und angeklickt wird die Strebe, nicht das ganze Feld.
        Assert.False(v.Enthaelt(M(3, 1.5)));
        Assert.Equal(v.Id, bw.AmPunkt(3, 1.5, 0.3)?.Id);
        Assert.Null(bw.AmPunkt(3, 0.6, 0.3));
    }

    [Fact]
    public void Prueffall236_Wind_wirkt_erst_ueber_24_m()
    {
        var niedrig = Turm(8, 12);
        Assert.False(niedrig.ImWind);
        Assert.Same(niedrig.Statik, niedrig.StatikBeiSturm);
        var hoch = Turm(14, 12);
        Assert.True(hoch.ImWind);
        Assert.True(Hoechste(hoch.StatikBeiSturm) > Hoechste(hoch.Statik) * 1.1);
        // Der Sturm drückt von links: Die rechte Stütze trägt mehr als im Stillen, die linke weniger.
        double Fuss(Statik.Statikergebnis e, double x) => e.Bodenkraefte.Where(k => k.Ort.X == M(x, 0).X).Sum(k => k.KN);
        Assert.True(Fuss(hoch.StatikBeiSturm, 12) > Fuss(hoch.Statik, 12) + 20);
        Assert.True(Fuss(hoch.StatikBeiSturm, 0) < Fuss(hoch.Statik, 0) - 20);
        Assert.Equal(hoch.Statik.Bodenkraefte.Sum(k => k.KN), hoch.StatikBeiSturm.Bodenkraefte.Sum(k => k.KN), 1); // Wind wiegt nichts
    }

    [Fact]
    public void Prueffall237_Windverband_haelt_den_Turm_im_Sturm()
    {
        double ohne = Hoechste(Turm(27, 12).StatikBeiSturm), mit = Hoechste(Turm(27, 12, verband: true).StatikBeiSturm);
        Assert.True(ohne > 1, $"ohne {ohne:P0}");
        Assert.True(mit < 1, $"mit {mit:P0}");
    }

    [Fact]
    public void Prueffall238_Starke_Stahlstuetze_traegt_doppelt_und_Raeume_bekommen_Stahldecken()
    {
        var bw = Turm(10, 6);
        var unten = bw.Bauteile.First(b => b.Art == BauteilArt.Stuetze);
        double vorher = bw.Statik.Teile[unten.Id].Auslastung;
        foreach (var b in bw.Bauteile.Where(b => b.Art == BauteilArt.Stuetze).ToList()) bw.MaterialTauschen(b.Id, "stahl_stark");
        Assert.InRange(bw.Statik.Teile[unten.Id].Auslastung, 0.4 * vorher, 0.7 * vorher);
        Assert.False(bw.Katalog.Erlaubt(BauteilArt.Decke, "stahl_stark"));
        Assert.Equal(81.0 * 3, bw.Katalog.Berechne(BauteilArt.Stuetze, "stahl_stark", 3).PreisEuro, 6);

        var w = Motel();
        var a = w.Raumbau.Anbieten("zimmer_einfach", 24, 27, 0, "stahl_stark");
        Assert.True(a.Moeglich, a.Grund);
        Assert.All(a.NeueTeile, t => Assert.Equal(t.Art == BauteilArt.Decke ? "stahl" : "stahl_stark", t.MaterialId));
    }

    [Fact]
    public void Prueffall239_Fuenfzig_Stockwerke_halten_mit_starken_Stuetzen_und_Windverband()
    {
        var bw = Turm(50, 30, verband: true, stuetzen: "stahl_stark");
        Assert.Equal(150, bw.HoeheMeter);
        double last = Hoechste(bw.StatikBeiSturm);
        Assert.InRange(last, 0.5, 1.0);
        Assert.True(Hoechste(Turm(50, 30).Statik) > 1); // mit normalem Stahl nicht einmal ohne Wind
    }

    [Fact]
    public void Prueffall240_Sturm_drueckt_voll_sonst_ein_Drittel_und_die_Uhr_schaltet_um()
    {
        var w = Motel();
        TurmDaneben(w, 9);
        var r = w.Bauwerk.Windregeln;
        double sturm = Enumerable.Range(0, 3000).First(h => w.Wetter.Lage(h + 0.5) == Wetterlage.Sturm);
        var m = new List<Meldung>();
        void Um(double h) { w.Bauwerk.Spielminuten = (h + 0.5) * 60; w.Wind.Fortschreiten(0.1, m); }
        Um(sturm);
        Assert.Equal(r.SturmKNjeM2, w.Bauwerk.WindKNjeM2, 6);
        double ruhe = Enumerable.Range((int)sturm, 200).First(h => w.Wetter.Lage(h + 0.5) != Wetterlage.Sturm);
        Um(ruhe);
        Assert.Equal(r.SturmKNjeM2 * r.SonstAnteil, w.Bauwerk.WindKNjeM2, 6);
        w.WetterAn = false; // alte Jahrestests laufen ohne Wetter, also auch ohne Wind
        Um(ruhe);
        Assert.Equal(0, w.Bauwerk.WindKNjeM2);
    }

    [Fact]
    public void Prueffall241_Wetterbericht_warnt_einmal_vor_dem_Sturm_mit_Stelle_und_Abhilfe()
    {
        var w = Motel();
        TurmDaneben(w, 26); // 6 m schmal: hält keinen Sturm aus
        Assert.NotNull(w.Wind.Schwachstelle());
        double sturm = Enumerable.Range(24, 3000).First(h => w.Wetter.Phase(h).Lage == Wetterlage.Sturm && w.Wetter.Phase(h).VonStunde == h);
        var m = new List<Meldung>();
        void Um(double h) { w.Bauwerk.Spielminuten = h * 60; w.Wind.Fortschreiten(0.1, m); }
        Um(sturm - 13);
        Assert.Empty(m);
        Um(sturm - 11);
        Um(sturm - 10);
        var meldung = Assert.Single(m);
        Assert.Equal(Meldungsart.Warnung, meldung.Art);
        Assert.Contains("In 11 Std.", meldung.Text);
        Assert.Contains("Windverband", meldung.Text);
        Assert.NotNull(meldung.XM);
        // Ein Turm, der hält, bekommt keine Warnung.
        var ruhig = Motel();
        TurmDaneben(ruhig, 9);
        m.Clear();
        ruhig.Bauwerk.Spielminuten = (sturm - 11) * 60;
        ruhig.Wind.Fortschreiten(0.1, m);
        Assert.Empty(m);
    }

    [Fact]
    public void Prueffall242_Alte_Spielstaende_behalten_ihr_Haus_ohne_Wind_bis_sie_hoeher_bauen()
    {
        var w = Motel();
        TurmDaneben(w, 10);
        w.Wind.NachAenderung(new List<Meldung>());
        Assert.True(w.Bauwerk.WindKNjeM2 > 0);
        string neu = Spielstand.Speichern(w);
        var alt = System.Text.Json.Nodes.JsonNode.Parse(neu)!.AsObject();
        Assert.True(alt.Remove("hochbau"));

        var l = Motel();
        Spielstand.Laden(l, alt.ToJsonString());
        Assert.Equal(30, l.Wind.SchonhoeheM);
        Assert.Equal(0, l.Bauwerk.WindKNjeM2);
        Spielstand.Laden(l, Spielstand.Speichern(l)); // der Schutz bleibt auch nach dem nächsten Speichern
        Assert.Equal(0, l.Bauwerk.WindKNjeM2);
        for (double x = 22; x <= 28; x += 6) l.Bauwerk.Setze(BauteilArt.Stuetze, "stahl", M(x, 30), M(x, 33));
        l.Bauwerk.Setze(BauteilArt.Decke, "stahl", M(22, 33), M(28, 33));
        l.Wind.Fortschreiten(0.1, new List<Meldung>());
        Assert.True(l.Bauwerk.WindKNjeM2 > 0);

        Spielstand.Laden(l, neu); // neue Stände: Wind wie vorher
        Assert.True(l.Bauwerk.WindKNjeM2 > 0);
    }

    [Fact]
    public void Prueffall243_Baukran_kostet_Miete_und_macht_Stahlbau_oben_schneller()
    {
        var w = Motel();
        Assert.False(w.Kran.Aufstellen(out var grund));
        Assert.Contains("Baukran", grund);
        Erforschen(w, "baukran");
        var stuetze = new Bauteil(-1, BauteilArt.Stuetze, "stahl", M(22, 30), M(22, 33));
        var holz = stuetze with { MaterialId = "holz" };
        double stahlVorher = w.Baufirma.Stunden(stuetze), holzVorher = w.Baufirma.Stunden(holz), tag = w.Betriebskosten.Tageskosten(), geld = w.Kasse.Kontostand;
        Assert.True(w.Kran.Aufstellen(out grund), grund);
        Assert.Equal(geld - 6000, w.Kasse.Kontostand, 2);
        Assert.Equal(tag + 40, w.Betriebskosten.Tageskosten(), 6);
        double hoch = Raumbau.Hoehenfaktor(10);
        Assert.Equal(stahlVorher / hoch / 2, w.Baufirma.Stunden(stuetze), 6);
        Assert.Equal(holzVorher / hoch, w.Baufirma.Stunden(holz), 6);
        // Das Angebot im Raumfenster zeigt dieselbe Zeit.
        double mit = w.Raumbau.Anbieten("zimmer_einfach", 24, 27, 0, "stahl").BauzeitStunden;
        var l = Motel();
        Spielstand.Laden(l, Spielstand.Speichern(w));
        Assert.True(l.Kran.Steht);
        l.Kran.Abbauen();
        Assert.True(l.Raumbau.Anbieten("zimmer_einfach", 24, 27, 0, "stahl").BauzeitStunden > mit);
        Assert.Equal(tag, l.Betriebskosten.Tageskosten(), 2);
        l.NeuesMotel(5);
        Assert.False(l.Kran.Steht);
    }

    [Fact]
    public void Prueffall244_Windverband_und_starke_Stuetze_kommen_mit_Hochbau_1()
    {
        var w = Motel();
        Erforschen(w, "statik", "stahl");
        Assert.False(w.MaterialErforscht("stahl_stark", BauteilArt.Stuetze));
        Assert.False(w.MaterialErforscht("stahl", BauteilArt.Windverband));
        Assert.True(w.MaterialErforscht("stahl", BauteilArt.Stuetze));
        Erforschen(w, "hochbau1");
        Assert.True(w.MaterialErforscht("stahl_stark", BauteilArt.Stuetze));
        Assert.True(w.MaterialErforscht("stahl", BauteilArt.Windverband));
    }

    [Fact]
    public void Prueffall245_Baufirma_baut_den_Windverband_erst_nach_seinen_Stuetzen_und_er_wird_gespeichert()
    {
        var w = Motel();
        TurmDaneben(w, 1);
        var v = w.Baufirma.Teil(BauteilArt.Windverband, "stahl", M(22, 0), M(28, 3), out var grund);
        Assert.True(v is not null, grund);
        Assert.Equal(6, w.Baufirma.Auftraege[0].GesamtStunden, 6);
        w.Baufirma.Fortschreiten(6.1, new List<Meldung>());
        Assert.Contains(w.Bauwerk.Bauteile, b => b.IstWindverband);
        var l = Motel();
        Spielstand.Laden(l, Spielstand.Speichern(w));
        Assert.Equal(w.Bauwerk.Bauteile.Single(b => b.IstWindverband), l.Bauwerk.Bauteile.Single(b => b.IstWindverband));
    }

    [Fact]
    public void Prueffall246_Hohe_Tuerme_locken_weiter_mehr_Gaeste_an_und_haben_eigene_Meilensteine()
    {
        var anreise = Gaeste.Gaesteregeln.Standard().Anreise;
        Assert.True(anreise.Turmgaeste(20) > 1.5 * anreise.Turmgaeste(10));
        Assert.True(anreise.Turmgaeste(49) > 2 * anreise.Turmgaeste(20));
        Assert.Equal(new[] { 20.0, 30, 50 }, Meilensteine.Standard().Where(m => m.Gruppe == "hochhaus").Select(m => m.Schwelle));
    }

    [Fact]
    public void Prueffall247_Windfeld_liegt_zwischen_den_naechsten_Stuetzen()
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        foreach (int x in new[] { 10, 14, 18 })
            Assert.NotNull(bw.Hinzufuegen(BauteilArt.Stuetze, "stahl", Punkt.AusMetern(x, 0), Punkt.AusMetern(x, 3), out _));
        var feld = Uprise.Core.Statik.Windfeld.Suche(bw.Bauteile, 15.2, 1.4);
        Assert.Equal((Punkt.AusMetern(14, 0), Punkt.AusMetern(18, 3)), (feld!.LinksUnten, feld.RechtsOben));
        Assert.Null(Uprise.Core.Statik.Windfeld.Suche(bw.Bauteile, 9, 1));   // links steht nichts
        Assert.Null(Uprise.Core.Statik.Windfeld.Suche(bw.Bauteile, 15, 4));  // im 2. Stock stehen keine Stützen
        Assert.Null(Uprise.Core.Statik.Windfeld.Suche(bw.Bauteile, 15, -1)); // unter der Erde
    }

    [Theory]
    [InlineData(20, 0)]
    [InlineData(37, 0)]
    [InlineData(58, 3)]
    [InlineData(93, 7)]
    public void Prueffall249_Grosse_Haeuser_ziehen_mehr_Bewerber_an(int zimmer, int mehr)
    {
        var w = SpielsimulationTests.Motel(3);
        w.Personal.NeueBewerber(w.Kalender);
        var vorher = w.Personal.Bewerber.Select(b => (b.Name, b.Rolle)).ToList();
        w.Personal.Zimmerzahl = () => zimmer;
        w.Personal.NeueBewerber(w.Kalender);
        Assert.Equal(vorher.Count + mehr, w.Personal.Bewerber.Count);
        Assert.Equal(vorher, w.Personal.Bewerber.Take(vorher.Count).Select(b => (b.Name, b.Rolle))); // die ersten bleiben dieselben
        if (mehr > 1) Assert.Contains(w.Personal.Bewerber.Skip(vorher.Count), b => b.Rolle == "rezeption");
    }

    /// <summary>Ohne Schacht aus Stahl gäbe es im Hochhaus oben weder Strom noch Wasser: Holz- und Steinwände brechen dort.</summary>
    [Fact]
    public void Prueffall250_Installationswand_aus_Stahl_haelt_im_Hochhaus()
    {
        double Schacht(string material)
        {
            var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
            void Setzen(BauteilArt art, string mat, double x1, double y1, double x2, double y2, int tiefe = 0) =>
                Assert.NotNull(bw.Hinzufuegen(art, mat, Punkt.AusMetern(x1, y1), Punkt.AusMetern(x2, y2), out _, tiefe));
            Setzen(BauteilArt.Fundament, "stahlbeton", 10, 0, 25, 0, 3);
            for (int k = 0; k < 26; k++)
            {
                for (int x = 10; x <= 25; x += 3) Setzen(BauteilArt.Stuetze, k < 18 ? "stahl_stark" : "stahl", x, 3 * k, x, 3 * k + 3);
                Setzen(BauteilArt.Installationswand, material, 10.5, 3 * k, 10.5, 3 * k + 3);
                Setzen(BauteilArt.Decke, "stahl", 10, 3 * k + 3, 25, 3 * k + 3);
                Setzen(BauteilArt.Windverband, "stahl", 16, 3 * k, 19, 3 * k + 3);
            }
            return bw.Bauteile.Where(b => b.Art == BauteilArt.Installationswand).Max(b => bw.StatikBeiSturm.Fuer(b.Id)!.Auslastung);
        }
        Assert.InRange(Schacht("stahl"), 0.1, 0.95);
        Assert.True(Schacht("mauerwerk") > 1.5);
    }
}
