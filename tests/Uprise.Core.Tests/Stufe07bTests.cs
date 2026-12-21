using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.7b (Norman R18, 13.12.2026): Technikraum, Keller, Imbiss-Gewinn (Prüffälle 86–91).</summary>
public class Stufe07bTests
{
    private static Spielwelt Motel()
    {
        var welt = Leer();
        welt.NeuesMotel(3);
        return welt;
    }

    private static Spielwelt Leer(Bodenkarte? boden = null) =>
        new(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard(), boden), Startwerte.Standard(), Raumkatalog.Standard());

    private static Raum Kaputtes(Spielwelt w) => w.Raumplan.Raeume.First(r => r.Kaputt);

    [Fact]
    public void Fall86_Generator_am_Netz_bringt_10_kW_dazu_und_kostet_3_Euro_am_Tag()
    {
        var w = Motel();
        double vorher = w.Versorgung.Gesamtleistung(Medium.Strom);
        double kostenVorher = w.Versorgung.Tagesposten(1).Sum(p => p.Betrag);
        var r = Kaputtes(w);
        w.Raumplan.Aendern(r with { Kaputt = false, ArtId = Einbauplan.Technikraum });
        w.Einbauten.Setzen(r.Id, new[] { new Einbau("generator") }); // seit 0.8: ein Technikraum mit Einbauten
        Assert.True(w.Versorgung.Angeschlossen(w.Raumplan.Finde(r.Id)!, Medium.Strom));
        Assert.Equal(vorher + 10, w.Versorgung.Gesamtleistung(Medium.Strom), 6);
        double mehr = w.Versorgung.Tagesposten(1).Sum(p => p.Betrag) - kostenVorher;
        Assert.InRange(mehr, 3, 3.5); // Diesel 3 € (+ Bereitschaft fällt weg/kommt dazu je nach Raum)
        Assert.Contains("10 kW", w.Auskunft.Raum(w.Raumplan.Finde(r.Id)!, w.Kalender.Jahreszeit));
    }

    [Fact]
    public void Fall87_Technikraum_ohne_Leitung_bringt_nichts()
    {
        var w = Motel();
        var r = Kaputtes(w);
        w.Raumplan.Aendern(r with { Kaputt = false, ArtId = Einbauplan.Technikraum });
        w.Einbauten.Setzen(r.Id, new[] { new Einbau("wassertank") });
        w.Leitungen.Leeren();
        Assert.Equal(0, w.Versorgung.Zusatzleistung(Medium.Wasser));
        Assert.Contains("nicht angeschlossen", w.Auskunft.Raum(w.Raumplan.Finde(r.Id)!, w.Kalender.Jahreszeit));
    }

    [Fact]
    public void Fall88_Kellerraum_2_m_auf_Fels_kostet_600_Euro_Aushub_und_dauert_anderthalbmal_so_lang()
    {
        var w = Leer(Bodenkarte.Einheitlich("fels"));
        w.Raumplan.Erforscht = id => id != "felsbohrer"; // ohne Felsbohrer (Paket Welt und Untergrund, Teil C)
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 4;
        var a = w.Raumbau.Anbieten(Einbauplan.Technikraum, x, x + 2, Raumplan.KellerStockwerk);
        Assert.True(a.Moeglich, a.Grund);
        Assert.Equal(600, a.AushubEuro, 6);
        Assert.Equal(150 + 600, a.AusbauEuro, 6);
        Assert.Empty(a.NeueTeile);
        Assert.Equal(4 * 1.5, a.BauzeitStunden, 6);
        var oben = w.Raumbau.Anbieten(Einbauplan.Technikraum, x, x + 2, 0);
        Assert.Equal(0, oben.AushubEuro);
    }

    [Fact]
    public void Fall89_Keller_nur_ueber_eine_Treppe_im_Keller_erreichbar()
    {
        // Technikräume brauchen keinen Weg (N8, Normans Test 0.7b); ein Abstellraum schon.
        var w = Motel();
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 5;
        var technik = w.Raumplan.Einrichten("abstellraum", x, x + 2, -1, out var grund)!;
        Assert.Null(grund);
        Assert.False(w.Raumplan.Erreichbar(technik));
        Assert.NotNull(w.Raumplan.Wegproblem(technik));
        w.Raumplan.Einrichten("treppe", x + 2, x + 4, -1, out grund);
        Assert.Null(grund);
        Assert.True(w.Raumplan.Erreichbar(w.Raumplan.Finde(technik.Id)!));
        Assert.True(w.Raumplan.Getragen(technik));
    }

    [Fact]
    public void Fall90_Gaestezimmer_im_Keller_geht_nicht()
    {
        var w = Motel();
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 5;
        var p = w.Raumplan.Pruefe("zimmer_einfach", x, x + 3, -1);
        Assert.Contains("Keller", p.Grund);
        Assert.Contains("Außerhalb", w.Raumplan.Pruefe("abstellraum", x, x + 2, -6).Grund); // tiefstes Geschoss −5 (Teil C)
    }

    [Fact]
    public void Fall91_Imbiss_bringt_11_Euro_je_Gast() // Norman R23-1 16.12.2026 (vorher 8 €)
    {
        var g = Gaesteregeln.Standard();
        Assert.Equal(11, g.Imbiss.Umsatz - g.Imbiss.Wareneinsatz, 6);
    }
}

public class ForschungsbaumTests
{
    [Fact]
    public void Spalte_ist_die_Tiefe_der_Voraussetzungen()
    {
        var felder = Uprise.Core.Wissen.Forschungsbaum.Anordnen(Uprise.Core.Wissen.Forschungsregeln.Standard().Projekte);
        var nachId = felder.ToDictionary(f => f.Projekt.Id);
        foreach (var f in felder)
        {
            if (f.Projekt.Voraussetzungen.Count == 0) Assert.Equal(0, f.Spalte);
            foreach (var v in f.Projekt.Voraussetzungen) Assert.True(nachId[v].Spalte < f.Spalte);
        }
        Assert.Equal(felder.Count, felder.Select(f => (f.Spalte, f.Zeile)).Distinct().Count());
    }
}

/// <summary>Normans Test 0.7b (13.12.2026), Spielstand „Hotel Kranich“: T-152 Technikräume, T-156 Installationswand, T-157 Keller.</summary>
public class Test07bRueckmeldungTests
{
    private static Spielwelt Kranich()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "kranich_07b.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        return w;
    }

    [Fact]
    public void T152_Technikraeume_liefern_auch_ohne_Weg_und_ein_zu_duennes_Rohr_meldet_sich()
    {
        var w = Kranich();
        Assert.Equal(10, w.Versorgung.Zusatzleistung(Medium.Strom), 6);
        Assert.Equal(30, w.Versorgung.Zusatzleistung(Medium.Wasser), 6); // 0.8: Wassertank 30 l/min (vorher 50); angeschlossen ist einer
        Assert.All(w.Raumplan.Raeume.Where(r => r.ArtId == Einbauplan.Technikraum), r => Assert.True(w.Raumplan.Erreichbar(r)));
        // Das alte Bleirohr (25 l/min) ist das Nadelöhr – das muss als Warnung kommen, sonst wirkt der Tank „nicht angeschlossen“.
        Assert.Contains(w.Versorgung.MeldungenAbholen(), m => m.Text.Contains("Wasserrohr zu dünn"));
    }

    [Fact]
    public void T156_T157_Leitung_ueber_die_Installationswand_in_den_Keller()
    {
        var w = Kranich();
        var keller = w.Raumplan.Raeume.Where(r => r.Stockwerk < 0).OrderBy(r => r.VonM).First();
        // Seit T-190 liegt im Technikraum mit Tank das Wasserrohr schon rundherum; hier geht es um den Weg von oben.
        foreach (var l in w.Leitungen.Alle.Where(l => l.Medium == Medium.Wasser && l.Start.Y <= 0 && l.Ende.Y <= 0).ToList())
            w.Leitungen.Entfernen(l.Id);
        var platz = w.Leitungen.Platz;
        // Senkrechte Leitung rastet in die Installationswand bei 0,5 m ein, nicht auf den vollen Meter daneben.
        var oben = platz.Fange(0.6, 3);
        Assert.Equal(2, oben.X);
        var unten = platz.FangeEnde(oben, 0.6, 0);
        var runter = Leitung.Gerade(900, Medium.Wasser, "verzinkt", oben, unten);
        Assert.Null(platz.Grund(runter, w.Leitungen.Alle));
        // Waagrecht von der Wand durch den Durchbruch in die Kellerdecke.
        var quer = Leitung.Gerade(901, Medium.Wasser, "verzinkt", unten, new Punkt(keller.BisM * Punkt.ViertelJeMeter, 0));
        Assert.Null(platz.Grund(quer, w.Leitungen.Alle.Append(runter)));
        // Und oben von der Wand in die Decke über dem Erdgeschoss.
        var rein = Leitung.Gerade(902, Medium.Wasser, "verzinkt", oben, new Punkt(1 * Punkt.ViertelJeMeter, oben.Y));
        Assert.Null(platz.Grund(rein, w.Leitungen.Alle.Append(runter)));
    }
}
