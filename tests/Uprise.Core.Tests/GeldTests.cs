using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 10 und Pruefungen 36 bis 38 und 44: Kasse, laufende Kosten, Kredit, Pleite, Schwierigkeit.</summary>
public class GeldTests
{
    private static Spielwelt Motel(string grad = "normal")
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3, Schwierigkeit.Finde(grad));
        welt.Zeit.SetzeTempo(1);
        return welt;
    }

    /// <summary>Bis kurz nach Mitternacht des naechsten Tages (Start ist 8:00).</summary>
    private static void TageVorspulen(Spielwelt welt, int tage) => welt.Zeit.Voranschreiten(16 + 24 * (tage - 1) + 0.01);

    [Fact]
    public void Startgeld_nach_Schwierigkeit_und_Sandkasten_ohne_Geld()
    {
        Assert.Equal(3000, Motel().Kasse.Kontostand);
        Assert.Equal(4500, Motel("entspannt").Kasse.Kontostand);
        Assert.Equal(1800, Motel("anspruchsvoll").Kasse.Kontostand);
        var welt = Motel();
        welt.Sandkasten();
        Assert.True(welt.Kasse.Unbegrenzt);
        Assert.Null(welt.Kasse.Grund(1_000_000));
        Assert.Empty(welt.Kasse.Buchungen);
    }

    [Fact]
    public void Pruefung_44_Schwierigkeitsgrade()
    {
        var (grade, standard) = Schwierigkeit.Katalog();
        Assert.Equal("normal", standard.Id);
        Assert.Equal(new[] { 8000.0, 5000, 3000 }, grade.Select(g => g.Kreditrahmen));
        Assert.Equal(new[] { 14, 7, 4 }, grade.Select(g => g.PleiteTage));
        Assert.True(grade[0].OhnePleite);
        Assert.True(Motel("entspannt").Pleite.OhnePleite);
        Assert.Equal(0.9 * Motel().Betriebskosten.Tageskosten(), Motel("entspannt").Betriebskosten.Tageskosten(), 6);
    }

    [Fact]
    public void Betriebsbilanz_zaehlt_Bau_und_Forschung_nicht_mit()
    {
        // T-24 (Norman 09.12.2026): Oben steht nur der laufende Betrieb, Baukosten stehen getrennt in der Verwaltung.
        var kasse = new Kasse(() => 1);
        kasse.Leeren(3000, unbegrenzt: false);
        kasse.Buchen(Buchungsgruppe.Zimmer, "Miete", 40);
        kasse.Buchen(Buchungsgruppe.Betrieb, "Wartung", -15);
        kasse.Buchen(Buchungsgruppe.Bau, "Zimmer gebaut", -2000);
        kasse.Buchen(Buchungsgruppe.Forschung, "Statik", -300);
        Assert.Equal(25, kasse.Betriebsbilanz(1), 2);
        Assert.Equal(-2275, kasse.Tagesbilanz(1), 2);
    }

    [Fact]
    public void Pruefung_36_Startmotel_kostet_ohne_Gaeste_rund_70_Euro_am_Tag()
    {
        // Zahlenpaket 7.4: Kosten ≈ 75 € inkl. Kosten je belegter Nacht; Einnahmen (≈ 21 €) und Nachtkosten kommen mit den Gaesten (Teil E).
        var welt = Motel();
        double kosten = welt.Betriebskosten.Tageskosten();
        Assert.InRange(kosten, 65, 75);
        // R28-1: alle 4 Stunden ein Sechstel; Tag 1 beginnt um 8 Uhr (4 von 6 Abschnitten), Tag 2 ist ganz.
        TageVorspulen(welt, 2);
        Assert.Equal(-kosten * 4 / 6, welt.Kasse.Tagesbilanz(1), 0);
        Assert.Equal(-kosten, welt.Kasse.Summe(2, 2, b => b.Text != "Müllabfuhr"), 2); // Müllabfuhr kommt alle 2 Tage extra
        Assert.Contains(welt.Kasse.Buchungen, b => b.Tag == 2 && b.Gruppe == Buchungsgruppe.Personal && b.Betrag == -22);
        Assert.Equal(5, welt.Kasse.Buchungen.Count(b => b.Tag == 2 && b.Text == "Wartung" && b.RaumId is not null));
    }

    [Fact]
    public void Bauauftrag_wird_beim_Beauftragen_bezahlt_und_beim_Abbrechen_erstattet()
    {
        var welt = Motel();
        var angebot = welt.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0);
        Assert.True(angebot.Moeglich, angebot.Grund);
        Assert.NotNull(welt.Baufirma.Raum(angebot, out var grund));
        Assert.Equal(3000 - angebot.GesamtEuro, welt.Kasse.Kontostand, 2);
        Assert.Contains(welt.Kasse.Buchungen, b => b.Gruppe == Buchungsgruppe.Bau && b.RaumId is not null);
        double zurueck = welt.Baufirma.Abbrechen(welt.Baufirma.Auftraege[0].Id);
        Assert.Equal(angebot.GesamtEuro, zurueck, 2);
        Assert.Equal(3000, welt.Kasse.Kontostand, 2);
    }

    [Fact]
    public void Ohne_Geld_kein_Auftrag_und_im_Minus_gar_keiner()
    {
        var welt = Motel("anspruchsvoll");
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Test", -1700);
        var angebot = welt.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0);
        Assert.Null(welt.Baufirma.Raum(angebot, out var grund));
        Assert.Contains("Zu wenig Geld", grund);
        Assert.Empty(welt.Baufirma.Auftraege);
        Assert.Equal(0, welt.Raumplan.Raeume.Count(r => r.ImBau));
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Test", -200);
        Assert.Contains("Im Minus", welt.Kasse.Grund(1));
        Assert.False(welt.Bohren(20, out grund));
        Assert.NotNull(grund);
    }

    [Fact]
    public void Reparatur_Abriss_und_Bohrung_werden_gebucht()
    {
        var welt = Motel();
        var kaputt = welt.Raumplan.Raeume.Single(r => r.Kaputt);
        Assert.Equal(90, welt.Instandhaltung.Reparieren(kaputt, out _), 6);
        Assert.Equal(2910, welt.Kasse.Kontostand, 2);
        var lager = welt.Raumplan.Raeume.Single(r => r.ArtId == "abstellraum");
        Assert.True(welt.RaumAbreissen(lager.Id));
        Assert.Equal(2910 + 0.3 * 80, welt.Kasse.Kontostand, 2);
        Assert.True(welt.Bohren(20, out _));
        Assert.False(welt.Bohren(20, out var grund));
        Assert.Null(grund);
        Assert.Equal(2934 - 150, welt.Kasse.Kontostand, 2);
    }

    [Fact]
    public void T56_Abriss_zwischen_zwei_Raeumen_laesst_einen_Flur_stehen_am_Rand_nicht()
    {
        var welt = Motel();
        var bad = welt.Raumplan.Raeume.Single(r => r.ArtId == "gemeinschaftsbad");
        Assert.True(welt.Raumplan.Eingebettet(bad));
        double vorher = welt.Kasse.Kontostand;
        Assert.True(welt.RaumAbreissen(bad.Id));
        var flur = Assert.Single(welt.Raumplan.Raeume, r => r.VonM == bad.VonM && r.Stockwerk == bad.Stockwerk);
        Assert.Equal("flur", flur.ArtId);
        Assert.Equal(bad.BisM, flur.BisM);
        Assert.True(welt.Kasse.Kontostand > vorher); // nur Erstattung, der Flur kostet nichts

        var lager = welt.Raumplan.Raeume.Single(r => r.ArtId == "abstellraum");
        Assert.False(welt.Raumplan.Eingebettet(lager)); // Rand des Motels
        Assert.True(welt.RaumAbreissen(lager.Id));
        Assert.DoesNotContain(welt.Raumplan.Raeume, r => r.VonM == lager.VonM && r.Stockwerk == lager.Stockwerk);
        Assert.True(welt.RaumAbreissen(flur.Id)); // ein Flur selbst verschwindet ganz
        Assert.DoesNotContain(welt.Raumplan.Raeume, r => r.VonM == bad.VonM && r.Stockwerk == bad.Stockwerk);
    }

    [Fact]
    public void Pruefung_38_Kredit_Rahmen_Zinsen_Tilgung()
    {
        var welt = Motel();
        Assert.Equal(5000, welt.Kredit.Rahmen);
        welt.Ruf = 3.4;
        Assert.Equal(6000, welt.Kredit.Rahmen);
        welt.Ruf = 2.0;
        Assert.False(welt.Kredit.Aufnehmen(5001, out _));
        Assert.True(welt.Kredit.Aufnehmen(2000, out _));
        Assert.Equal(5000, welt.Kasse.Kontostand, 2);
        Assert.Equal(0, welt.Kasse.Tagesbilanz(1) + 0, 2); // Kredit zaehlt nicht als Gewinn
        TageVorspulen(welt, 7); // Jahreszeitende nach Tag 7
        var zinsen = welt.Kasse.Buchungen.Single(b => b.Gruppe == Buchungsgruppe.Kredit);
        Assert.Equal(-40, zinsen.Betrag, 2);
        Assert.Equal(7, zinsen.Tag);
        Assert.True(welt.Kredit.Tilgen(500, out _));
        Assert.Equal(1500, welt.Kredit.Schuld, 2);
    }

    [Fact]
    public void Pruefung_38_Warnungen_am_Tag_1_4_6_und_Pleite_am_Tag_7()
    {
        var welt = Motel();
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Test", -3000);
        var meldungen = new List<(int Tag, Meldung M)>();
        for (int i = 0; i < 7; i++)
            foreach (var m in welt.Zeit.Voranschreiten(i == 0 ? 16.01 : 24)) meldungen.Add((welt.Pleite.TageImMinus, m));
        Assert.Equal(new[] { 1, 4, 6 }, meldungen.Where(m => m.M.Art == Meldungsart.Warnung).Select(m => m.Tag));
        Assert.True(welt.Pleite.Pleite);
        Assert.Contains(meldungen, m => m.M.Art == Meldungsart.Einsturz && m.M.Text.Contains("Pleite"));
    }

    [Fact]
    public void Ohne_Pleite_geht_es_im_Minus_weiter()
    {
        var welt = Motel("entspannt");
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Test", -4500);
        TageVorspulen(welt, 20);
        Assert.False(welt.Pleite.Pleite);
        Assert.Equal(20, welt.Pleite.TageImMinus);
    }

    [Fact]
    public void Bericht_je_Jahreszeit_und_Jahresabschluss_nach_dem_Winter()
    {
        var welt = Motel();
        var neu = new List<Bericht>();
        welt.Berichte.Erstellt += neu.Add;
        TageVorspulen(welt, 28);
        Assert.Equal(5, welt.Berichte.Archiv.Count);
        Assert.Equal(4, neu.Count);
        var fruehling = welt.Berichte.Archiv[0];
        Assert.Equal((1, 7), (fruehling.VonTag, fruehling.BisTag));
        Assert.Equal(Jahreszeit.Fruehling, fruehling.Jahreszeit);
        Assert.InRange(fruehling.Ausgaben, 7 * 65, 7 * 75);
        var jahr = welt.Berichte.Archiv[^1];
        Assert.Null(jahr.Jahreszeit);
        Assert.Equal((1, 28), (jahr.VonTag, jahr.BisTag));
        Assert.Equal(welt.Berichte.Archiv.Take(4).Sum(b => b.Gewinn), jahr.Gewinn, 2);
        Assert.Same(fruehling, welt.Berichte.Vorher(welt.Berichte.Archiv[1]));
    }

    [Fact]
    public void Geld_wird_gespeichert_und_geladen()
    {
        var welt = Motel("anspruchsvoll");
        welt.Kredit.Aufnehmen(1000, out _);
        TageVorspulen(welt, 8);
        var json = Spielstand.Speichern(welt);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal(welt.Kasse.Kontostand, neu.Kasse.Kontostand);
        Assert.Equal("anspruchsvoll", neu.Schwierigkeit.Id);
        Assert.Equal(1000, neu.Kredit.Schuld);
        Assert.Single(neu.Berichte.Archiv);
        Assert.Equal(json, Spielstand.Speichern(neu));
    }

    [Fact]
    public void Geld_Ansicht_zeigt_je_Raum_die_Kosten_am_Tag()
    {
        var welt = Motel();
        var bad = welt.Raumplan.Raeume.Single(r => r.ArtId == "gemeinschaftsbad");
        var zimmer = welt.Raumplan.Raeume.First(r => r.ArtId == "zimmer_einfach");
        var vorher = Raumbilanz.JeTag(welt.Kasse, welt.Betriebskosten, welt.Raumplan.Raeume, 1);
        // Hausmeister: Wartung −30 %; Stufe 0.5: Bereitschaft 0,30 €, Bad-Betriebstag 1,50 € mit 3 % Bleirohr-Verlust.
        Assert.Equal(-(1.5 * 0.7 + 3 + 0.3 + 1.5 / 0.97), vorher[bad.Id], 6);
        Assert.Equal(-(1.5 * 0.7 + 0.3), vorher[zimmer.Id], 6);
        welt.Instandhaltung.Reparieren(welt.Raumplan.Raeume.Single(r => r.Kaputt), out _); // Reparatur zaehlt nicht
        TageVorspulen(welt, 3);
        var nachher = Raumbilanz.JeTag(welt.Kasse, welt.Betriebskosten, welt.Raumplan.Raeume, welt.Kalender.Tag);
        Assert.Equal(-(1.5 * 0.7 + 3 + 0.3 + 1.5 / 0.97), nachher[bad.Id], 2); // gebucht auf Cent gerundet
        Assert.All(nachher.Values, v => Assert.True(v < 0));
    }

    [Fact]
    public void Gewinnrechnung_trennt_Ertraege_und_Aufwendungen()
    {
        // Norman 09.12.2026 (R7-2, T-48): GuV im Buchhaltungsstil, Kredit selbst gehoert nicht hinein.
        int tag = 1;
        var kasse = new Kasse(() => tag);
        kasse.Leeren(3000, unbegrenzt: false);
        kasse.Buchen(Buchungsgruppe.Zimmer, "Gast", 120);
        kasse.Buchen(Buchungsgruppe.Personal, "Lohn", -42);
        kasse.Buchen(Buchungsgruppe.Bau, "Stütze", -100);
        kasse.Buchen(Buchungsgruppe.Bau, "Abriss", 30);
        kasse.Buchen(Buchungsgruppe.Finanzierung, "Kredit", 1000);
        var guv = Gewinnrechnung.Erstellen(kasse, 1, 1);
        Assert.Equal(150, guv.SummeErtraege, 6);
        Assert.Equal(142, guv.SummeAufwendungen, 6);
        Assert.Equal(8, guv.Ergebnis, 6);
        Assert.Equal(78, guv.Betriebsergebnis, 6);
        Assert.Contains(guv.Ertraege, p => p.Name == "Zimmererlöse" && p.Euro == 120);
        Assert.Contains(guv.Aufwendungen, p => p.Name == "Löhne" && p.Euro == 42);
        Assert.DoesNotContain(guv.Ertraege, p => p.Euro == 1000);
    }
}
