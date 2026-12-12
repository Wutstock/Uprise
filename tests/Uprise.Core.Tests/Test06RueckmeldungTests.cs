using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Fehler aus Normans Test von Stufe 0.6 (11.12.2026): Einsturz bis ganz links, Geldansicht im Minus.</summary>
public class Test06RueckmeldungTests
{
    private static Bauteil Teil(int id, BauteilArt art, int x1, int y1, int x2, int y2) =>
        new(id, art, "holz", new Punkt(x1, y1), new Punkt(x2, y2));

    /// <summary>Holzdecke über drei Stützen (0, 4, 8 m); die rechte Stütze steht auf Moor und ist 1,5 cm eingesunken.</summary>
    private static IReadOnlyList<Bauteil> Rahmen() => new[]
    {
        Teil(1, BauteilArt.Stuetze, 0, 0, 0, 12), Teil(2, BauteilArt.Stuetze, 16, 0, 16, 12), Teil(3, BauteilArt.Stuetze, 32, 0, 32, 12),
        Teil(4, BauteilArt.Decke, 0, 12, 32, 12),
    };

    [Fact]
    public void T104_Eingesunkener_Fuss_wird_nicht_vom_Boden_nach_unten_gezogen()
    {
        var e = Statikrechnung.Berechne(Rahmen(), Array.Empty<Testlast>(), Materialkatalog.Standard(), x => x == 32 ? 0.015 : 0,
            pauschaleNutzlast: false);
        Assert.Null(e.Fehler);
        double kraft = e.Bodenkraefte.Where(k => k.Ort.X == 32 && k.Ort.Y == 0).Sum(k => k.KN);
        Assert.True(kraft > -0.1, $"Boden zieht mit {kraft:0.0} kN");
        var fest = Statikrechnung.Berechne(Rahmen(), Array.Empty<Testlast>(), Materialkatalog.Standard(), _ => 0, pauschaleNutzlast: false);
        // Ohne Zug am Fuss bleibt die Decke weit unter der Last, die die alte Rechnung (Fuss fest auf −1,5 cm) ergab.
        Assert.True(e.Fuer(4)!.Auslastung < 1, $"Decke {e.Fuer(4)!.Auslastung:P0}");
        Assert.True(e.Fuer(4)!.Auslastung >= fest.Fuer(4)!.Auslastung - 1e-6);
    }

    [Fact]
    public void T104_Fuss_unter_Last_sinkt_voll_mit()
    {
        // Mit Sandsäcken auf der rechten Hälfte drückt der Fuß weiter auf den Boden: dann zählt die ganze Setzung.
        var lasten = new[] { new Testlast(1, new Punkt(24, 12), 5) };
        var e = Statikrechnung.Berechne(Rahmen(), lasten, Materialkatalog.Standard(), x => x == 32 ? 0.002 : 0, pauschaleNutzlast: false);
        Assert.True(e.Bodenkraefte.Where(k => k.Ort.X == 32 && k.Ort.Y == 0).Sum(k => k.KN) > 1);
    }

    [Fact]
    public void T105_Eingestuerzter_Raum_drueckt_nicht_mehr_auf_Reste_der_Decke()
    {
        var w = SpielsimulationTests.Motel(3);
        // Motel-Decke reicht von 1 bis 15 m: ein Raum von 13 bis 17 m im ersten Stock hat nur halb Boden.
        var halb = new Raum(w.Raumplan.NaechsteId, "imbiss", 13, 17, 1, 0, Kaputt: true);
        w.Raumplan.Einsetzen(halb);
        Assert.True(w.Raumplan.Eingestuerzt(halb));
        Assert.Empty(w.Raumplan.LastenVon(halb));
        var ganz = new Raum(w.Raumplan.NaechsteId, "imbiss", 5, 9, 1, 0, Kaputt: true);
        w.Raumplan.Einsetzen(ganz);
        Assert.False(w.Raumplan.Eingestuerzt(ganz)); // kaputt, aber getragen: Möbel stehen noch, die Last zählt
        Assert.NotEmpty(w.Raumplan.LastenVon(ganz));
    }

    [Fact]
    public void T103_Geldansicht_heute_passt_zur_Kopfleiste()
    {
        var w = SpielsimulationTests.Motel(3);
        w.Zeit.Voranschreiten(20); // erste Gäste sind da
        var heute = Raumbilanz.Heute(w);
        // Summe über alle Räume = Hochrechnung der Kopfleiste ohne Posten, die zu keinem Raum gehören.
        double ohneRaum = w.Betriebskosten.Tageskosten() - w.Raumplan.Raeume.Sum(r => w.Betriebskosten.Raumkosten(r));
        var belegt = w.Gaeste.BelegteZimmer.Select(id => w.Raumplan.Finde(id)).OfType<Raum>().ToList();
        double nachtOhneRaum = w.Betriebskosten.Nachtkosten(belegt).Where(p => p.RaumId is null).Sum(p => p.Betrag);
        double imbiss = w.Gaeste.EinnahmenJeNachtJetzt() - w.Gaeste.Gaeste.Sum(g => g.PreisJeNacht);
        Assert.Equal(w.Hochrechnung(), heute.Values.Sum() - ohneRaum - nachtOhneRaum + imbiss, 6);
        foreach (var g in w.Gaeste.Gaeste) Assert.True(heute[g.ZimmerId] > 0, $"Zimmer {g.ZimmerId} mit Gast im Minus");
    }

    [Fact]
    public void T114_Zu_teuer_nennt_das_Wunschzimmer()
    {
        var w = SpielsimulationTests.Motel(3);
        var zimmer = w.Raumplan.Raeume.Where(r => w.Raumplan.Katalog[r.ArtId].IstZimmer).Take(2).ToList();
        var angebote = new[]
        {
            new Uprise.Core.Gaeste.Zimmerangebot(zimmer[0], 40, 30, false), // 75 % des Preises
            new Uprise.Core.Gaeste.Zimmerangebot(zimmer[1], 40, 36, false), // 90 %: das will er
        };
        Assert.Equal(zimmer[1].Id, Uprise.Core.Gaeste.Zimmermarkt.Wunsch(angebote)!.Raum.Id);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(5, 6)]
    [InlineData(7, 8)]
    [InlineData(10, 8)]
    public void R14_1_Bad_versorgt_nach_Groesse_hoechstens_8(int breite, int zimmer) =>
        Assert.Equal(zimmer, Uprise.Core.Gaeste.Gaesteregeln.Standard().ZimmerFuerBad(breite));

    /// <summary>Holzdecke 0–8 m auf drei Stuetzen (0, 4, 8 m), also zwei Felder.</summary>
    private static Bauwerk DeckeAufDreiStuetzen()
    {
        var bw = Hilfen.NeuesBauwerk();
        foreach (int x in new[] { 0, 4, 8 }) bw.Setze(BauteilArt.Stuetze, "holz", Hilfen.M(x, 0), Hilfen.M(x, 3));
        return bw;
    }

    [Fact]
    public void R14_2_Decke_wird_je_Feld_zwischen_Stuetzen_bewertet()
    {
        var bw = DeckeAufDreiStuetzen();
        var decke = bw.Setze(BauteilArt.Decke, "holz", Hilfen.M(0, 3), Hilfen.M(8, 3));
        bw.TestlastSetzen(Hilfen.M(6, 3), 1.5, out _);
        var e = bw.Statik.Fuer(decke.Id)!;
        Assert.Equal(2, e.Felder.Count);
        Assert.Equal((0.0, 4.0), (e.Felder[0].VonM, e.Felder[0].BisM));
        Assert.Equal((4.0, 8.0), (e.Felder[1].VonM, e.Felder[1].BisM));
        Assert.True(e.Felder[1].Auslastung > e.Felder[0].Auslastung * 1.5, $"{e.Felder[0].Auslastung} / {e.Felder[1].Auslastung}");
        Assert.Equal(e.Auslastung, e.SchlimmstesFeld!.Auslastung, 6);
        // Eine Stuetze, die auf der Decke steht, traegt sie nicht: kein neues Feld.
        bw.Setze(BauteilArt.Stuetze, "holz", Hilfen.M(2, 3), Hilfen.M(2, 6));
        Assert.Equal(2, bw.Statik.Fuer(decke.Id)!.Felder.Count);
    }

    [Fact]
    public void R14_2_Nur_das_ueberlastete_Feld_bricht_und_Rueckgaengig_geht()
    {
        var bw = DeckeAufDreiStuetzen();
        var v = new Verlauf(bw);
        var decke = v.Setzen(BauteilArt.Decke, "holz", Hilfen.M(0, 3), Hilfen.M(8, 3), out _)!;
        Assert.NotNull(bw.TestlastSetzen(Hilfen.M(6, 3), 9, out _)); // ueber 150 % im rechten Feld, die Stuetzen halten
        // Der naechste Bauschritt loest den Bruch aus; er gehoert zu diesem Schritt.
        v.Setzen(BauteilArt.Stuetze, "holz", Hilfen.M(10, 0), Hilfen.M(10, 3), out _);
        var folge = v.LetzterEinsturz;
        Assert.Equal(decke.Id, Assert.Single(folge.Geteilt).Id);
        var gebrochen = Assert.Single(folge.Teile);
        Assert.Equal((4.0, 8.0), (gebrochen.Start.XMeter, gebrochen.Ende.XMeter));
        var rest = Assert.Single(bw.Bauteile, b => b.Art == BauteilArt.Decke);
        Assert.Equal((0.0, 4.0), (rest.Start.XMeter, rest.Ende.XMeter));
        Assert.Equal(4, bw.Bauteile.Count(b => b.Art == BauteilArt.Stuetze));

        Assert.True(v.Zurueck());
        var ganz = Assert.Single(bw.Bauteile, b => b.Art == BauteilArt.Decke);
        Assert.Equal(decke, ganz);
        Assert.Single(bw.Testlasten);
        Assert.True(v.Vor());
        rest = Assert.Single(bw.Bauteile, b => b.Art == BauteilArt.Decke);
        Assert.Equal((0.0, 4.0), (rest.Start.XMeter, rest.Ende.XMeter));
    }

    // ---------- Zweiter Test 0.6 (11.12.2026 abends) ----------

    [Fact]
    public void T119_Stuetze_bis_Unterkante_Decke_rastet_auf_die_Deckenlinie()
    {
        var bw = DeckeAufDreiStuetzen();
        bw.Setze(BauteilArt.Decke, "holz", Hilfen.M(0, 3), Hilfen.M(8, 3));
        // Norman zieht von unten bis an die sichtbare Unterkante (2,5 m) bzw. knapp darunter.
        var f = Fangen.Ende(bw, BauteilArt.Stuetze, Hilfen.M(6, 0), 6, 2.55, 0.3);
        Assert.Equal(Hilfen.M(6, 3), f.Punkt);
        f = Fangen.Ende(bw, BauteilArt.Stuetze, Hilfen.M(6, 0), 6, 2.75, 0.3);
        Assert.Equal(Hilfen.M(6, 3), f.Punkt);
        // Darunter (2,25 m) bleibt es frei.
        Assert.NotEqual(Hilfen.M(6, 3), Fangen.Ende(bw, BauteilArt.Stuetze, Hilfen.M(6, 0), 6, 2.2, 0.1).Punkt);
    }

    [Fact]
    public void T119_Alte_Staende_Stuetze_unter_der_Decke_wird_beim_Laden_angeschlossen()
    {
        var bw = DeckeAufDreiStuetzen();
        bw.Setze(BauteilArt.Decke, "holz", Hilfen.M(0, 3), Hilfen.M(8, 3));
        var kurz = bw.Setze(BauteilArt.Stuetze, "holz", Hilfen.M(6, 0), Hilfen.M(6, 2.5));
        string json = Spielstand.Speichern(bw);
        var neu = Hilfen.NeuesBauwerk();
        Spielstand.Laden(neu, json);
        Assert.Equal(Hilfen.M(6, 3), neu.Finde(kurz.Id)!.Ende);
    }
}

/// <summary>Normans Test 0.7 (12.12.2026), T-140: Stütze springt beim Hochziehen bis zur Decke.</summary>
public class Test07RueckmeldungTests
{
    [Fact]
    public void T140_Stuetze_springt_ab_1_m_bis_zur_naechsten_Decke()
    {
        var teile = new[]
        {
            new Bauteil(1, BauteilArt.Decke, "holz", new Punkt(0, 12), new Punkt(40, 12)),
            new Bauteil(2, BauteilArt.Decke, "holz", new Punkt(0, 24), new Punkt(40, 24)),
        };
        Assert.Equal(new Punkt(8, 12), Deckenanschluss.BisZurDecke(teile, new Punkt(8, 0), 12));
        Assert.Equal(new Punkt(8, 24), Deckenanschluss.BisZurDecke(teile, new Punkt(8, 12), 12));
        Assert.Null(Deckenanschluss.BisZurDecke(teile, new Punkt(60, 0), 12)); // keine Decke darüber
        Assert.Null(Deckenanschluss.BisZurDecke(teile, new Punkt(8, 24), 12));
        // Ab 1 m nach oben gezogen springt die Stütze an die Decke; ein Klick oder kurzes Ziehen bleibt, wie es ist.
        Assert.Equal(new Punkt(8, 12), Deckenanschluss.StuetzeHoch(teile, new Punkt(8, 0), new Punkt(8, 4)));
        Assert.Equal(new Punkt(8, 3), Deckenanschluss.StuetzeHoch(teile, new Punkt(8, 0), new Punkt(8, 3)));
        Assert.Equal(new Punkt(8, 0), Deckenanschluss.StuetzeHoch(teile, new Punkt(8, 0), new Punkt(8, 0)));
    }

    [Fact]
    public void R17_2_Zu_wenig_Strom_nur_die_hintersten_Raeume_bleiben_dunkel()
    {
        // Normans „Hotel Kranich“ (12.12.2026): braucht mehr als die 12 kW des Hausanschlusses.
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "kranich_07.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        var raeume = w.Raumplan.Raeume.Where(r => r.Benutzbar && w.Versorgung.Regeln.Bedarf(r.ArtId, Uprise.Core.Versorgung.Medium.Strom) > 0).ToList();
        var anteile = raeume.Select(r => w.Versorgung.Anteil(r, Uprise.Core.Versorgung.Medium.Strom)).ToList();
        Assert.Contains(anteile, a => a > 0.99);   // vorne: Strom da
        Assert.Contains(anteile, a => a < 0.01);   // hinten: dunkel
        Assert.DoesNotContain(Uprise.Core.Versorgung.Lastergebnis.HausanschlussId, w.Versorgung.SicherungRaus);
    }

    [Fact]
    public void R17_1_Mini_Techs_wirken_und_der_Hausanschluss_waechst_mit()
    {
        var w = SpielsimulationTests.Motel(3);
        double strom = w.Versorgung.Haus.Kapazitaet(Uprise.Core.Versorgung.Medium.Strom);
        Assert.Equal(1, w.Forschung.Faktor("forschung"));
        Assert.True(w.Forschung.Einreihen("mehrfachstecker", out var g1), g1);
        Assert.True(w.Forschung.Einreihen("ordnung", out var g2), g2);
        var meldungen = new List<Uprise.Core.Versagen.Meldung>();
        w.Forschung.Tagesabschluss(10, new Dictionary<string, double>(), meldungen);
        Assert.True(w.Forschung.Erforscht("mehrfachstecker") && w.Forschung.Erforscht("ordnung"));
        Assert.Equal(strom * 1.25, w.Versorgung.Haus.Kapazitaet(Uprise.Core.Versorgung.Medium.Strom), 6);
        Assert.Equal(1.15, w.Forschung.Faktor("forschung"), 6);
        Assert.True(w.Forschung.Regeln.Finde("ordnung")!.IstMini);
        Assert.False(w.Forschung.Regeln.Finde("mauerwerk")!.IstMini);
    }
}
