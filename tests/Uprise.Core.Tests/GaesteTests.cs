using Uprise.Core;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 11 und Pruefungen 36, 37, 39 bis 42: Anreise, Rezeption, Bad, Bezahlen, Bewertung, Ruf.</summary>
public class GaesteTests
{
    private static Spielwelt Motel(int startzahl = 3)
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(startzahl);
        welt.Zeit.SetzeTempo(1);
        return welt;
    }

    private static void Bauen(Spielwelt welt, string art, int von, int bis, int stockwerk = 0)
    {
        var angebot = welt.Raumbau.Anbieten(art, von, bis, stockwerk);
        Assert.True(angebot.Moeglich, angebot.Grund);
        Assert.NotNull(welt.Raumbau.Bauen(angebot, out var grund));
        welt.Zeit.Voranschreiten(welt.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);
    }

    /// <summary>Bis kurz nach Mitternacht (Tagesabschluss gebucht).</summary>
    private static void BisMitternacht(Spielwelt welt) =>
        welt.Zeit.Voranschreiten((Kalender.MinutenJeTag - welt.Bauwerk.Spielminuten % Kalender.MinutenJeTag) / 60 + 0.01);

    private static Ankunft Um(double stunde, string klasse = "rucksack") => new(stunde * 60, klasse, Anreiseart.Zufall);

    [Fact]
    public void Pruefung_39_Bus_bei_3_Sternen_im_Fruehling_bringt_etwa_3_Interessenten()
    {
        var anreise = new Anreise(Gaesteregeln.Standard());
        double bus = Enumerable.Range(1, 100).Average(tag => anreise.Plan(42, tag, Jahreszeit.Fruehling, 3.0, 1, 0).Count(a => a.Art == Anreiseart.Bus));
        Assert.InRange(bus, 2.8, 3.6);
        double ohne = Enumerable.Range(1, 100).Average(tag => anreise.Plan(42, tag, Jahreszeit.Fruehling, 2.0, 0, 0).Count);
        Assert.InRange(ohne, 0.6, 1.0); // ~1 Zufallsgast × 0,8 bei 2 Sternen
        Assert.Equal(1.25 * 0.75, anreise.Faktor(4, Jahreszeit.Winter), 6);
        Assert.Equal(anreise.Plan(7, 5, Jahreszeit.Sommer, 3, 1, 4), anreise.Plan(7, 5, Jahreszeit.Sommer, 3, 1, 4));
    }

    [Fact]
    public void Gast_checkt_ein_wohnt_und_zahlt_bei_der_Abreise()
    {
        var welt = Motel();
        var g = welt.Gaeste;
        g.Setzen(Array.Empty<Gast>(), new[] { Um(9) }, 1, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        welt.Zeit.Voranschreiten(1.01);
        var gast = Assert.Single(g.Gaeste);
        var zimmer = welt.Raumplan.Finde(gast.ZimmerId)!;
        Assert.Equal("zimmer_einfach", zimmer.ArtId);
        Assert.Equal(40, gast.PreisJeNacht);
        Assert.False(gast.Mangelhaft);
        double vorher = welt.Kasse.Summe(1, 99, b => b.Gruppe == Buchungsgruppe.Zimmer);
        for (int i = 0; i < gast.Naechte; i++) BisMitternacht(welt);
        welt.Zeit.Voranschreiten(10.01);
        Assert.DoesNotContain(g.Gaeste, x => x.Id == gast.Id);
        Assert.Equal(40 * gast.Naechte, welt.Kasse.Summe(1, 99, b => b.Gruppe == Buchungsgruppe.Zimmer && b.RaumId == zimmer.Id) - vorher, 2);
        Assert.Contains(welt.Kasse.Buchungen, b => b.Text == "Reinigung" && b.RaumId == zimmer.Id && b.Betrag == -3);
        Assert.NotEmpty(welt.Bewertung.Stimmen);
    }

    [Fact]
    public void T72_Kommen_und_Gehen_der_letzten_24_Stunden()
    {
        var welt = Motel();
        var g = welt.Gaeste;
        g.Setzen(Array.Empty<Gast>(), new[] { Um(9) }, 1, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        Assert.Equal((0, 0), g.Veraenderung());
        welt.Zeit.Voranschreiten(1.01);
        var gast = Assert.Single(g.Gaeste);
        Assert.Equal((1, 0), g.Veraenderung());
        var neu = Assert.Single(g.BewegungenAbholen());
        Assert.True(neu.Ankunft);
        Assert.Equal(gast.ZimmerId, neu.RaumId);
        Assert.Empty(g.BewegungenAbholen()); // schon abgeholt
        for (int i = 0; i < gast.Naechte; i++) BisMitternacht(welt);
        welt.Zeit.Voranschreiten(10.01);
        Assert.Empty(g.Gaeste);
        Assert.Equal(1, g.Veraenderung().Gegangen);
        Assert.Equal(gast.Naechte > 1 ? 0 : 1, g.Veraenderung().Angekommen); // nur die letzten 24 Std. zaehlen
    }

    [Fact]
    public void Pruefung_40_Rezeption_nachts_zu_und_12_Check_ins_je_Kraft()
    {
        var welt = Motel();
        var g = welt.Gaeste;
        Assert.Equal(12, g.CheckinsMoeglich);
        Assert.True(g.RezeptionOffen(6) && g.RezeptionOffen(21));
        Assert.False(g.RezeptionOffen(22) || g.RezeptionOffen(3));
        g.Setzen(Array.Empty<Gast>(), new[] { Um(23) }, 1, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        welt.Zeit.Voranschreiten(15.01);
        Assert.Empty(g.Gaeste);
        Assert.Equal(1, g.Weitergezogen["Rezeption nicht besetzt"]);
        var meldungen = new List<Uprise.Core.Versagen.Meldung>();
        meldungen.AddRange(welt.Zeit.Voranschreiten(1));
        Assert.Contains(meldungen, m => m.Text.Contains("weitergezogen") && m.Text.Contains("Rezeption nicht besetzt"));

        g.Setzen(Array.Empty<Gast>(), new[] { Um(9) }, 1, 12, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        welt.Zeit.Voranschreiten(9);
        Assert.Empty(g.Gaeste);
        Assert.Equal(1, g.Weitergezogen["Rezeption überlastet"]);
    }

    [Fact]
    public void Pruefung_41_Fuenftes_Zimmer_am_selben_Bad_ist_mangelhaft()
    {
        var welt = Motel();
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Test", 5000);
        welt.Instandhaltung.Reparieren(welt.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        foreach (int x in new[] { 15, 18, 21 }) Bauen(welt, "zimmer_einfach", x, x + 3);
        var markt = welt.Gaeste.Markt;
        Assert.Equal(5, markt.Zimmer.Count());
        Assert.Equal(4, markt.MitBad().Count);
        var ohne = markt.Zimmer.Single(z => !markt.MitBad().Contains(z.Id));
        Assert.Equal(21, ohne.VonM); // das am weitesten entfernte
        Assert.Equal(40 * 0.4, markt.Preis(ohne, true), 6);
        var klasse = welt.Gaeste.Regeln.Klasse("rucksack");
        var z = new Zufriedenheit(welt.Gaeste.Regeln);
        var e = z.Erfuellung(ohne, 0, 14, 38.5, 0, 0, false);
        Assert.Equal(30, z.Wert(klasse, e, mangelhaft: true));
    }

    [Fact]
    public void Groessere_Zimmer_kosten_mehr_hoechstens_25_Prozent()
    {
        var welt = Motel();
        var markt = welt.Gaeste.Markt;
        Assert.Equal(1.0, markt.Groessenfaktor(new Raum(99, "zimmer_einfach", 0, 3, 0)), 6);
        Assert.Equal(1.1, markt.Groessenfaktor(new Raum(99, "zimmer_einfach", 0, 5, 0)), 6);
        Assert.Equal(1.25, markt.Groessenfaktor(new Raum(99, "zimmer_einfach", 0, 12, 0)), 6);
    }

    [Fact]
    public void Pruefung_42_Eckwerte_der_Bewertung_und_Weg_des_Rufs()
    {
        var b = new Bewertungssystem(Gaesteregeln.Standard());
        Assert.Equal(2.0, b.Sterne(30), 6);
        Assert.Equal(3.0, b.Sterne(50), 6);
        Assert.Equal(4.0, b.Sterne(65), 6);
        Assert.Equal(5.0, b.Sterne(80), 6);
        Assert.Equal(1.5, b.Sterne(15), 6);
        Assert.Equal(2.0, b.Ruf);
        int tag = 0;
        while (b.RufGerundet < 3.0 && tag < 200)
        {
            tag++;
            b.Eintragen(tag, 50);
            b.Tagesabschluss(tag);
        }
        Assert.InRange(tag, 54, 62); // „rund 58 Tage“
        Assert.Equal(3.0, b.Bewertung, 6);
        Assert.Equal(3.0, b.HalbeSterne);
    }

    [Fact]
    public void Ohne_Abreisen_bleibt_die_Bewertung_stehen()
    {
        var b = new Bewertungssystem(Gaesteregeln.Standard());
        b.Eintragen(1, 65);
        b.Tagesabschluss(1);
        Assert.Equal(4.0, b.Bewertung, 6);
        for (int t = 2; t < 10; t++) b.Tagesabschluss(t);
        Assert.Equal(4.0, b.Bewertung, 6);
    }

    [Fact]
    public void Zufriedenheit_Rucksacktourist_im_Startmotel_ergibt_knapp_unter_3_Sternen()
    {
        var regeln = Gaesteregeln.Standard();
        var z = new Zufriedenheit(regeln);
        var zimmer = new Raum(1, "zimmer_einfach", 0, 3, 0, Zustand: 0.6);
        double ohne = z.Wert(regeln.Klasse("rucksack"), z.Erfuellung(zimmer, 0, 35, 38.5, 0, 0, false), false);
        double mitBus = z.Wert(regeln.Klasse("rucksack"), z.Erfuellung(zimmer, 0, 35, 38.5, 1, 0, false), false);
        Assert.InRange(ohne, 38, 46);
        Assert.True(mitBus > ohne + 5);
        Assert.True(z.Wert(regeln.Klasse("rucksack"), z.Erfuellung(zimmer, 0, 35, 38.5, 0, 0, false), false, ansprueche: 1.2) < ohne);
    }

    [Fact]
    public void Abgerissenes_Zimmer_Gast_geht_ohne_zu_zahlen()
    {
        var welt = Motel();
        welt.Gaeste.Setzen(Array.Empty<Gast>(), new[] { Um(9) }, 1, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        welt.Zeit.Voranschreiten(1.01);
        var gast = Assert.Single(welt.Gaeste.Gaeste);
        welt.RaumAbreissen(gast.ZimmerId);
        var meldungen = welt.Zeit.Voranschreiten(0.5);
        Assert.Empty(welt.Gaeste.Gaeste);
        Assert.Contains(meldungen, m => m.Text.Contains("ohne zu zahlen"));
    }

    [Fact]
    public void Haltestelle_und_Parkplatz_kosten_und_bringen_Unterhalt()
    {
        var welt = Motel();
        var a = welt.Aussenanlagen;
        Assert.True(a.HaltestelleBauen(out _));
        Assert.False(a.HaltestelleBauen(out var grund));
        Assert.Contains("Forschung", grund);
        Assert.True(a.StellplaetzeBauen(out _));
        Assert.True(a.StellplaetzeBauen(out _));
        Assert.Equal(3000 - 400 - 300 - 200, welt.Kasse.Kontostand, 2);
        Assert.Equal(2 + 8 * 0.5, a.UnterhaltJeTag, 6);
    }

    [Fact]
    public void Pruefung_36_Startmotel_verliert_40_bis_60_Euro_am_Tag()
    {
        // Zahlenpaket 7.4: 1 Zimmer, ~60 % belegt, ≈ −50 € am Tag. Mittel ueber 8 Spiele à 4 Wochen.
        var bilanzen = new List<double>();
        foreach (int startzahl in Enumerable.Range(1, 8))
        {
            var welt = Motel(startzahl);
            welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Polster gegen Pleite", 10_000);
            for (int t = 0; t < 28; t++) BisMitternacht(welt);
            bilanzen.AddRange(Enumerable.Range(2, 27).Select(welt.Kasse.Tagesbilanz));
        }
        Assert.InRange(bilanzen.Average(), -60, -40);
    }

    [Fact]
    public void Pruefung_37_Nach_dem_ersten_Ausbau_im_Plus()
    {
        // Zahlenpaket 7.4: Haltestelle, Reparatur, 4 Einfachzimmer, zweites Bad → etwa +65 € am Tag (Ziel +40 bis +90).
        var bilanzen = new List<double>();
        foreach (int startzahl in Enumerable.Range(1, 6))
        {
            var welt = Motel(startzahl).OhneVersorgungspflicht(); // Ziel aus 0.4; mit Leitungen: Fall 60
            Assert.True(welt.Aussenanlagen.HaltestelleBauen(out _));
            welt.Instandhaltung.Reparieren(welt.Raumplan.Raeume.Single(r => r.Kaputt), out _);
            foreach (int x in new[] { 15, 18, 21, 24 }) Bauen(welt, "zimmer_einfach", x, x + 3);
            Bauen(welt, "gemeinschaftsbad", 27, 30);
            Assert.True(welt.Kasse.Kontostand > 0, $"Ausbau kostet zu viel: {welt.Kasse.Kontostand}");
            welt.Bewertung.Setzen(3.0, 3.0, Array.Empty<Stimme>());
            int ab = welt.Kalender.Tag + 7;
            for (int t = 0; t < 35; t++) BisMitternacht(welt);
            bilanzen.AddRange(Enumerable.Range(ab, 21).Select(welt.Kasse.Tagesbilanz));
        }
        // Stand Teil F (mit Hausmeister-Rabatt auf die Wartung): rund +42 €, also knapp im Ziel. Hinweis an Leyla, Abschnitt 12a.
        Assert.InRange(bilanzen.Average(), 40, 90);
    }

    [Fact]
    public void Ueber_Mitternacht_in_einem_Rutsch_kommen_die_Gaeste_zur_richtigen_Uhrzeit()
    {
        // Fehler aus der Eingabeprobe: Die Uhr stand nach vielen Schritten bei 23:59,9999; alle Gaeste des neuen Tages
        // kamen „um Mitternacht“ an und fanden die Rezeption zu.
        var welt = Motel(99);
        welt.Aussenanlagen.HaltestelleBauen(out _);
        welt.Zeit.Voranschreiten(24 * 6);
        Assert.Contains(welt.Gaeste.Belegung, b => b.Belegt > 0);
        Assert.Contains(welt.Kasse.Buchungen, b => b.Gruppe == Buchungsgruppe.Zimmer);
    }

    [Fact]
    public void Gaeste_werden_gespeichert_und_geladen()
    {
        var welt = Motel();
        welt.Aussenanlagen.HaltestelleBauen(out _);
        for (int t = 0; t < 5; t++) BisMitternacht(welt);
        welt.Zeit.Voranschreiten(13);
        var json = Spielstand.Speichern(welt);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal(json, Spielstand.Speichern(neu));
        Assert.Equal(welt.Gaeste.Gaeste.Count, neu.Gaeste.Gaeste.Count);
        Assert.Equal(1, neu.Aussenanlagen.HaltestelleStufe);
        neu.Zeit.SetzeTempo(1);
        welt.Zeit.Voranschreiten(30);
        neu.Zeit.Voranschreiten(30);
        Assert.Equal(welt.Kasse.Kontostand, neu.Kasse.Kontostand, 2);
    }

    [Fact]
    public void T47_Reiter_Zufriedenheit_zeigt_jedes_Beduerfnis_wichtigstes_zuerst()
    {
        var regeln = Gaesteregeln.Standard();
        var klasse = regeln.Klasse("rucksack");
        var z = new Zufriedenheit(regeln);
        var e = z.Erfuellung(new Raum(1, "zimmer_einfach", 0, 3, 0, Zustand: 0.6), 0, 35, 38.5, 0, 0, false);
        var punkte = Zufriedenheit.Punkte(e, klasse);
        Assert.Equal(8, punkte.Count);
        var imSpiel = punkte.Where(p => p.ImSpiel).ToList();
        Assert.Equal(4, imSpiel.Count);
        Assert.True(punkte.Take(4).All(p => p.ImSpiel)); // was schon zaehlt, steht oben
        Assert.Equal(imSpiel.OrderByDescending(p => p.Gewicht).Select(p => p.Name), imSpiel.Select(p => p.Name));
        Assert.All(punkte.Where(p => !p.ImSpiel), p => Assert.False(p.Fehlt)); // neutral 50, kein Rot
        var anbindung = punkte.Single(p => p.Name == "Anbindung");
        Assert.True(anbindung.Fehlt); // ohne Haltestelle
        var dringend = Zufriedenheit.Dringendstes(punkte);
        Assert.NotNull(dringend);
        Assert.True(dringend!.Fehlt);
        Assert.Null(Zufriedenheit.Dringendstes(punkte.Where(p => !p.Fehlt)));
    }

    [Fact]
    public void T47_Freies_Zimmer_zeigt_was_es_bietet_ohne_Preis_Leistung()
    {
        var welt = Motel();
        var zimmer = welt.Gaeste.Markt.Zimmer.First();
        var punkte = welt.Gaeste.Beduerfnisse(zimmer, null);
        Assert.DoesNotContain(punkte, p => p.Name == "Preis-Leistung");
        Assert.Contains(punkte, p => p.Name == "Komfort");
    }
}
