using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.8 „Technik und Aufrüsten“ (Norman 16.12.2026): Prüffälle 92–98.</summary>
public class Stufe08Tests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    private static Raum Technikraum(Spielwelt w, int breite)
    {
        var r = w.Raumplan.Raeume.First(r => r.Kaputt);
        var neu = r with { Kaputt = false, ArtId = Einbauplan.Technikraum, BisM = r.VonM + breite };
        w.Raumplan.Aendern(neu);
        return w.Raumplan.Finde(r.Id)!;
    }

    [Fact]
    public void Fall92_Technikraum_2_m_fasst_Generator_und_Tank_nicht()
    {
        var w = Motel();
        string? grund = w.Einbauten.PasstIn(2, new[] { "generator", "wassertank" });
        Assert.Contains("3 Plätze", grund);
        Assert.Null(w.Einbauten.PasstIn(3, new[] { "generator", "wassertank" }));
        Assert.NotNull(w.Einbauten.PasstIn(3, new[] { "pumpe" })); // Pumpe nur mit Tank
        // Im Fenster „Raum einrichten“: die Ausstattung ist gesperrt, der Grund steht dabei.
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 4;
        var angebote = w.Raumbau.Angebote(new[] { w.Raumplan.Katalog[Einbauplan.Technikraum] }, x, x + 2, 0); // im Erdgeschoss: unten hätte der Facility-Bereich 2 Plätze je Meter (Teil F)
        var beide = angebote.Single(a => a.Einbauliste.SequenceEqual(new[] { "generator", "wassertank" }));
        Assert.False(beide.Moeglich);
        var nurGenerator = angebote.Single(a => a.Einbauliste.SequenceEqual(new[] { "generator" }));
        Assert.True(nurGenerator.Moeglich, nurGenerator.Grund);
        Assert.Equal(angebote[0].AusbauEuro + 400, nurGenerator.AusbauEuro, 6);
    }

    [Fact]
    public void Fall93_Technikraum_3_m_mit_Generator_und_Tank_liefert_10_kW_und_30_Liter()
    {
        var w = Motel();
        var r = Technikraum(w, 3);
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Test", 5000);
        Assert.True(w.Einbauen(r.Id, "generator", out var g1), g1);
        Assert.True(w.Einbauen(r.Id, "wassertank", out var g2), g2);
        Assert.False(w.Einbauen(r.Id, "pumpe", out var g3)); // kein Platz mehr
        Assert.Contains("Passt nicht", g3);
        Assert.Equal(10, w.Versorgung.Zusatzleistung(Medium.Strom), 6);
        Assert.Equal(30, w.Versorgung.Zusatzleistung(Medium.Wasser), 6);
        // Effizienz-Generator: gleiche Leistung, Diesel 2 € statt 3 € am Tag.
        Assert.Equal(3, w.Einbauten.Kosten(r, Medium.Strom), 6);
        Assert.True(w.Aufruesten(r.Id, "generator", out var g4), g4);
        Assert.Equal(2, w.Einbauten.Kosten(w.Raumplan.Finde(r.Id)!, Medium.Strom), 6);
        Assert.Equal(10, w.Versorgung.Zusatzleistung(Medium.Strom), 6);
    }

    [Fact]
    public void Fall94_alter_Spielstand_mit_Technikraeumen_wird_Technikraum_mit_Einbau()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "kranich_07b.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        var technik = w.Raumplan.Raeume.Where(r => r.ArtId == Einbauplan.Technikraum).ToList();
        Assert.Equal(3, technik.Count);
        Assert.Equal(new[] { "generator", "wassertank", "wassertank" },
            technik.SelectMany(r => w.Einbauten.Von(r.Id)).Select(e => e.ArtId).OrderBy(a => a));
        // Speichern und wieder laden behält Einbauten und Stufen.
        var r0 = technik.First(r => w.Einbauten.Von(r.Id).Any(e => e.ArtId == "generator"));
        w.Einbauten.Setzen(r0.Id, new[] { new Einbau("generator", 2) });
        var neu = SpielsimulationTests.Motel(3);
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(2, neu.Einbauten.Stufe(r0.Id, "generator"));
    }

    [Fact]
    public void Fall95_Bett_Stufe_2_braucht_Wohnkomfort_1_und_ein_freies_Zimmer()
    {
        var w = Motel();
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Test", 5000);
        var zimmer = w.Raumplan.Raeume.First(r => w.Raumplan.Katalog[r.ArtId].IstZimmer && !r.Kaputt);
        Assert.Contains("Wohnkomfort 1", w.AufruestenGrund(zimmer.Id, "bett"));
        w.Forschung.Setzen(new[] { "wohnkomfort1" }, Array.Empty<KeyValuePair<string, double>>(), Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        bool belegt = w.Gaeste.BelegteZimmer.Contains(zimmer.Id);
        var grund = w.AufruestenGrund(zimmer.Id, "bett");
        if (belegt) Assert.Contains("belegt", grund);
        else Assert.Null(grund);
        Assert.True(w.Einbauten.Aufruesten(zimmer, "bett", w.Kasse, belegt: false, out var g), g);
        Assert.Equal((3.0, 3.0), w.Einbauten.Zimmerplus(zimmer.Id));
        Assert.Contains("Wohnkomfort 2", w.Einbauten.AufruestenGrund(zimmer, "bett", false)); // Stufe 3 erst später
    }

    [Fact]
    public void Fall96_Installationswand_fasst_6_je_halben_Meter_und_ist_neu_leer()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.Sandkasten();
        Assert.Equal(6, w.Leitungen.Platz.Platz(Leitungstraeger.Installationswand));
        var v = w.Verlauf;
        var a = v.Setzen(BauteilArt.Installationswand, "mauerwerk", Punkt.AusMetern(8, 0), Punkt.AusMetern(8, 3), out _);
        var b = v.Setzen(BauteilArt.Installationswand, "mauerwerk", Punkt.AusMetern(8.5, 0), Punkt.AusMetern(8.5, 3), out _);
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.Empty(w.Leitungen.Im(a!));
        Assert.Equal(12, new[] { a!, b! }.Sum(_ => w.Leitungen.Platz.Platz(Leitungstraeger.Installationswand)));
    }

    [Fact]
    public void Fall97_ab_dem_3_Stock_sinken_Stuetzen_ohne_Fundament_dreimal_so_schnell()
    {
        var regeln = Regelwerk.Standard();
        Bauwerk Bau(bool hoch)
        {
            var bw = new Bauwerk(Materialkatalog.Standard(), regeln, Bodenkarte.Einheitlich("lehm"));
            bw.Setze(BauteilArt.Stuetze, "holz", Punkt.AusMetern(5, 0), Punkt.AusMetern(5, 3));
            bw.TestlastSetzen(Punkt.AusMetern(5, 3), 20, out _);
            if (hoch)
                for (int s = 0; s < 4; s++)
                {
                    bw.Setze(BauteilArt.Stuetze, "holz", Punkt.AusMetern(30, s * 3), Punkt.AusMetern(30, s * 3 + 3));
                    bw.Setze(BauteilArt.Stuetze, "holz", Punkt.AusMetern(34, s * 3), Punkt.AusMetern(34, s * 3 + 3));
                    bw.Setze(BauteilArt.Decke, "holz", Punkt.AusMetern(30, s * 3 + 3), Punkt.AusMetern(34, s * 3 + 3));
                }
            return bw;
        }
        var flach = Bau(false).Gruendungen().Single(g => g.XVon == Punkt.AusMetern(5, 0).X);
        var hochBau = Bau(true).Gruendungen().Single(g => g.XVon == Punkt.AusMetern(5, 0).X);
        Assert.True(flach.CmJeTag > 0);
        Assert.False(flach.FehltFundament);
        Assert.True(hochBau.FehltFundament);
        Assert.Equal(flach.CmJeTag * 3, hochBau.CmJeTag, 6);
    }

    [Fact]
    public void Fall98_Aufruesten_lohnt_sich_in_ein_bis_zwei_Jahreszeiten()
    {
        // Annahme: ein Zimmer ist im Schnitt an 3 von 4 Nächten belegt (Balance 0.7). Der Aufpreis allein zahlt die Stufe ab.
        var regeln = Einbauregeln.Standard();
        foreach (var teil in regeln.Zimmerteile)
            for (int s = 2; s <= teil.HoechsteStufe; s++)
            {
                var st = teil.Stufe(s)!;
                double naechte = st.Euro / st.Preis / 0.75;
                Assert.InRange(naechte / Kalender.TageJeJahreszeit, 1, 2.5); // etwa 1–2 Jahreszeiten (Annahme P6)
            }
    }
}

/// <summary>Normans Test 0.8 (16.12.2026).</summary>
public class Test08RueckmeldungTests
{
    [Fact]
    public void T162_Leitung_in_einer_Baustelle_planen_und_beim_Abbruch_erstatten()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 6;
        var angebot = w.Raumbau.Anbieten("abstellraum", x, x + 2, Raumplan.KellerStockwerk);
        Assert.True(angebot.Moeglich, angebot.Grund);
        var raum = w.Raumbau.Bauen(angebot, out var g0);
        Assert.True(raum is { ImBau: true }, g0);
        double vorher = w.Kasse.Kontostand;
        // Rohr im Kellerboden der Baustelle: geht schon jetzt.
        var rohr = w.Baufirma.Leitung("verzinkt", Punkt.AusMetern(x, -3), Punkt.AusMetern(x + 2, -3), out var g1);
        Assert.NotNull(rohr);
        Assert.True(w.Kasse.Kontostand < vorher, g1);
        var bau = w.Baufirma.Auftraege.First(a => a.RaumId == raum!.Id);
        w.Baufirma.Abbrechen(bau.Id);
        Assert.DoesNotContain(w.Leitungen.Alle, l => l.Id == rohr!.Id);
        Assert.Equal(vorher + angebot.GesamtEuro, w.Kasse.Kontostand, 6);
    }

    [Fact]
    public void T167_Rohr_in_eine_Installationswand_die_noch_gebaut_wird()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 3;
        var iw = w.Baufirma.Teil(BauteilArt.Installationswand, "holz", Punkt.AusMetern(x, 0), Punkt.AusMetern(x, 3), out var g0);
        Assert.NotNull(iw);
        var rohr = w.Baufirma.Leitung("verzinkt", Punkt.AusMetern(x, 0), Punkt.AusMetern(x, 3), out var g1);
        Assert.True(rohr is not null, g1);
    }

    [Fact]
    public void T163_jede_Forschung_hat_ein_Thema_und_Baender_ueberlappen_nicht()
    {
        var r = Uprise.Core.Wissen.Forschungsregeln.Standard();
        Assert.All(r.Projekte, p => Assert.Contains(r.Themen, t => t.Id == p.Thema));
        var (felder, baender) = Uprise.Core.Wissen.Forschungsbaum.NachThemen(r.Projekte, r.Themen);
        Assert.Equal(r.Projekte.Count, felder.Count);
        Assert.Equal(felder.Count, felder.Select(f => (f.Spalte, f.Zeile)).Distinct().Count());
        Assert.Equal(r.Themen.Count, baender.Count);
    }
}
