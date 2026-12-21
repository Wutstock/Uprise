using Uprise.Core;
using Uprise.Core.Belegschaft;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Uprise.Core.Versorgung;
using Uprise.Core.Wissen;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 12 und Pruefung 43: Startteam, Bewerber, Hausmeister, Forschung, Uebung.</summary>
public class PersonalForschungTests
{
    private static Spielwelt Motel(int startzahl = 3)
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(startzahl);
        welt.Zeit.SetzeTempo(1);
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Polster", 20_000);
        return welt;
    }

    private static void Tage(Spielwelt welt, int n)
    {
        for (int i = 0; i < n; i++)
            welt.Zeit.Voranschreiten((Kalender.MinutenJeTag - welt.Bauwerk.Spielminuten % Kalender.MinutenJeTag) / 60 + 0.01);
    }

    private static Mitarbeiter Forscher(Spielwelt welt, int id = 900) =>
        new(id, "forscher", "Frieda Formel", 1, null, welt.Personal.Regeln.Lohn("forscher", 1, null));

    [Fact]
    public void Startteam_mit_Namen_und_drei_Bewerbern()
    {
        var welt = Motel();
        Assert.Equal(new[] { "rezeption", "hausmeister" }, welt.Personal.Team.Select(m => m.Rolle));
        Assert.Equal(42, welt.Betriebskosten.Personal.Sum(m => m.LohnJeTag));
        Assert.Equal(3, welt.Personal.Bewerber.Count);
        Assert.Equal(3, welt.Personal.Bewerber.Select(b => b.Rolle).Distinct().Count());
        var nochmal = Motel();
        Assert.Equal(welt.Personal.Bewerber, nochmal.Personal.Bewerber);
    }

    [Fact]
    public void Lohn_nach_Stufe_und_Eigenschaft()
    {
        var r = Personalregeln.Standard();
        Assert.Equal(80, r.Lohn("forscher", 1, null));
        Assert.Equal(100, r.Lohn("forscher", 2, null));
        Assert.Equal(160, r.Lohn("forscher", 5, null));
        Assert.Equal(19.8, r.Lohn("rezeption", 1, "langsam"), 6);
        Assert.Equal(8, r.ForscherPunkte(new Mitarbeiter(1, "forscher", "", 5, null, 0)), 6);
    }

    [Fact]
    public void Einstellen_und_Entlassen_aendert_die_Lohnkosten()
    {
        var welt = Motel();
        double vorher = welt.Betriebskosten.Tageskosten();
        var b = welt.Personal.Bewerber[0];
        Assert.True(welt.Personal.Einstellen(b.Id, out _));
        Assert.Equal(vorher + b.LohnJeTag, welt.Betriebskosten.Tageskosten(), 6);
        Assert.DoesNotContain(welt.Personal.Bewerber, x => x.Id == b.Id);
        Assert.True(welt.Personal.Entlassen(b.Id));
        Assert.Equal(vorher, welt.Betriebskosten.Tageskosten(), 6);
        Tage(welt, 7);
        Assert.Equal(3, welt.Personal.Bewerber.Count); // neue Jahreszeit, neuer Pool
    }

    [Fact]
    public void Zweite_Rezeptionskraft_deckt_die_Nacht_ab()
    {
        var welt = Motel();
        Assert.False(welt.Gaeste.RezeptionOffen(23));
        welt.Personal.Setzen(welt.Personal.Team.Append(new Mitarbeiter(99, "rezeption", "Nora Nacht", 1, null, 22)),
            welt.Personal.Bewerber, 100);
        Assert.True(welt.Gaeste.RezeptionOffen(23));
        Assert.Equal(24, welt.Gaeste.CheckinsMoeglich);
    }

    [Fact]
    public void Hausmeister_senkt_Wartung_um_30_Prozent_und_bessert_den_schlechtesten_Raum_aus()
    {
        var welt = Motel();
        var wartung = welt.Betriebskosten.Raumkosten(welt.Raumplan.Raeume.First());
        var ohne = Motel();
        ohne.Personal.Entlassen(ohne.Personal.Team.Single(m => m.Rolle == "hausmeister").Id);
        Assert.Equal(1.5 * 0.3, ohne.Betriebskosten.Raumkosten(ohne.Raumplan.Raeume.First()) - wartung, 6);

        var zimmer = welt.Raumplan.Raeume.Where(r => !r.Kaputt).ToList();
        welt.Raumplan.Aendern(zimmer[1] with { Zustand = 0.3 });
        Tage(welt, 1);
        // gruendlicher Hausmeister: +2 % × 1,15, abzueglich Alterung (5 % im Jahr = 0,18 % am Tag)
        Assert.InRange(welt.Raumplan.Finde(zimmer[1].Id)!.Zustand, 0.3 + 0.023 - 0.003, 0.3 + 0.023);
    }

    [Fact]
    public void Pruefung_43_Grundforschung_allein_ist_zaeh()
    {
        var welt = Motel();
        Assert.Equal(3.0, welt.Forschungsrate, 6); // Startteam: 2 × 1,5 (R17-1, Norman 12.12.2026: Grundtempo × 3)
        Assert.True(welt.Forschung.Einreihen("statik", out _));
        Assert.Equal(-150, welt.Kasse.Buchungen.Last().Betrag);
        Tage(welt, 4);
        Assert.False(welt.Forschung.Erforscht("statik")); // seit R17-1 rund 5 Tage statt 2 Jahreszeiten
        Tage(welt, 1);
        welt.Zeit.Voranschreiten(8.1); // T-197: Punkte laufen stündlich, das Spiel beginnt um 8 Uhr → 5 volle Tage = Tag 6, 8 Uhr
        Assert.True(welt.Forschung.Erforscht("statik"));
        Assert.Contains(welt.Kasse.Buchungen, b => b.Gruppe == Buchungsgruppe.Forschung);
    }

    [Fact]
    public void T197_Forschung_waechst_im_Laufe_des_Tages()
    {
        var welt = Motel();
        Assert.True(welt.Forschung.Einreihen("statik", out _));
        welt.Zeit.Voranschreiten(6); // 8 → 14 Uhr, noch kein Tageswechsel
        Assert.Equal(3.0 * 6 / 24, welt.Forschung.PunkteVon("statik"), 3);
    }

    [Fact]
    public void T208_Abgebrochene_Forschung_ist_kein_Ertrag()
    {
        var welt = Motel();
        Assert.True(welt.Forschung.Einreihen("statik", out _));
        Assert.True(welt.Forschung.Abbrechen("statik"));
        var guv = Gewinnrechnung.Erstellen(welt.Kasse, welt.Zeit.Tag, welt.Zeit.Tag);
        Assert.DoesNotContain(guv.Ertraege, p => p.Euro > 0 && p.Name.Contains("Forschung"));
        Assert.DoesNotContain(guv.Aufwendungen, p => p.Euro > 0 && p.Name.Contains("Forschung"));
    }

    [Fact]
    public void Pruefung_43_Mit_Forscher_ist_Mauerwerk_nach_etwa_8_Tagen_da()
    {
        var welt = Motel();
        Assert.False(welt.MaterialErforscht("mauerwerk", BauteilArt.Stuetze));
        Assert.True(welt.MaterialErforscht("mauerwerk", BauteilArt.Fundament));
        Assert.True(welt.MaterialErforscht("holz", BauteilArt.Stuetze));
        welt.Raumbau.Bauen(welt.Raumbau.Anbieten("planungsbuero", 15, 19, 0), out _);
        welt.Zeit.Voranschreiten(welt.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);
        Assert.Equal(2, welt.Forscherplaetze);
        welt.Personal.Setzen(welt.Personal.Team.Append(Forscher(welt)), welt.Personal.Bewerber, 1000);
        Assert.Equal(6, welt.Forschungsrate, 6); // Stufe 0.5: Buero ohne Strom bringt die Haelfte (3 × 1,5 + 3 × 0,5)
        // Je Decke nur ein Stromkabel (T-97): das Kabel des Motels bis zum Büro verlängern.
        int ende = welt.Leitungen.Alle.Where(l => l.Medium == Medium.Strom && !l.IstSenkrecht).Max(l => l.Ende.X);
        var kabel = welt.Baufirma.Leitung("kupfer_duenn", welt.Versorgung.Haus.Ort with { X = ende }, Punkt.AusMetern(19, 3), out var grund);
        Assert.True(kabel is not null, grund);
        welt.Zeit.Voranschreiten(welt.Baufirma.Auftraege.Sum(a => a.RestStunden) + 0.01);
        Assert.Equal(7.5, welt.Forschungsrate, 6); // mit Strom: 3 × 1,5 + 3
        Assert.True(welt.Forschung.Einreihen("mauerwerk", out _));
        int tage = 0;
        while (!welt.Forschung.Erforscht("mauerwerk") && tage < 30)
        {
            Tage(welt, 1);
            tage++;
        }
        Assert.InRange(tage, 3, 5); // seit R17-1 (Grundtempo × 3) rund 4 statt 8 Tage
        Assert.True(welt.MaterialErforscht("mauerwerk", BauteilArt.Stuetze));
    }

    [Fact]
    public void Ohne_Planungsbuero_forscht_der_Forscher_nicht()
    {
        var welt = Motel();
        welt.Personal.Setzen(welt.Personal.Team.Append(Forscher(welt)), welt.Personal.Bewerber, 1000);
        Assert.Equal(4.5, welt.Forschungsrate, 6);
        Assert.Equal(1, welt.Personal.ForscherOhnePlatz(welt.Forscherplaetze));
    }

    [Fact]
    public void Warteschlange_Voraussetzungen_und_Abbrechen()
    {
        var welt = Motel();
        var f = welt.Forschung;
        Assert.Contains("Statik-Grundlagen", f.Grund("stahl"));
        Assert.True(f.Einreihen("statik", out _));
        Assert.True(f.Einreihen("stahl", out _));
        Assert.True(f.Einreihen("buchhaltung1", out _));
        Assert.Contains("voll", f.Grund("mauerwerk"));
        double geld = welt.Kasse.Kontostand;
        Assert.True(f.Abbrechen("statik")); // Stahl fliegt mit raus
        Assert.Equal(new[] { "buchhaltung1" }, f.Schlange);
        Assert.Equal(geld + 150 + 1500, welt.Kasse.Kontostand, 2);
    }

    [Fact]
    public void Haltestelle_Stufe_2_nach_der_Forschung()
    {
        var welt = Motel();
        Assert.True(welt.Aussenanlagen.HaltestelleBauen(out _));
        Assert.False(welt.Aussenanlagen.HaltestelleBauen(out _));
        welt.Forschung.Einreihen("haltestelle2", out _);
        Tage(welt, 10);
        Assert.True(welt.Aussenanlagen.Stufe2Erlaubt);
        Assert.True(welt.Aussenanlagen.HaltestelleBauen(out _));
    }

    [Fact]
    public void Uebung_Holz_bringt_Punkte_auf_Mauerwerk_hoechstens_die_Haelfte()
    {
        var f = new Forschungsabteilung(Forschungsregeln.Standard(), new Kasse(() => 1));
        var meldungen = new List<Versagen.Meldung>();
        f.Tagesabschluss(0, new Dictionary<string, double> { ["holz"] = 160 }, meldungen);
        Assert.Equal(10, f.PunkteVon("mauerwerk"), 6);
        f.Tagesabschluss(0, new Dictionary<string, double> { ["holz"] = 1000 }, meldungen);
        Assert.Equal(15, f.PunkteVon("mauerwerk"), 6); // Haelfte von 30
        Assert.False(f.Erforscht("mauerwerk"));
    }

    [Fact]
    public void Personal_und_Forschung_werden_gespeichert()
    {
        var welt = Motel();
        welt.Personal.Einstellen(welt.Personal.Bewerber[1].Id, out _);
        welt.Forschung.Einreihen("statik", out _);
        welt.Forschung.Einreihen("haltestelle2", out _);
        Tage(welt, 3);
        var json = Spielstand.Speichern(welt);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal(json, Spielstand.Speichern(neu));
        Assert.Equal(welt.Personal.Team, neu.Personal.Team);
        Assert.Equal(welt.Forschung.PunkteVon("statik"), neu.Forschung.PunkteVon("statik"), 6);
    }

    [Fact]
    public void T46_Warteschlange_ziehen_Punkte_bleiben_Voraussetzung_bleibt_davor()
    {
        var welt = Motel();
        var f = welt.Forschung;
        Assert.True(f.Einreihen("statik", out _));
        Assert.True(f.Einreihen("stahl", out _));
        Assert.True(f.Einreihen("buchhaltung1", out _));
        f.Tagesabschluss(5, new Dictionary<string, double>(), new List<Uprise.Core.Versagen.Meldung>());
        double punkte = f.PunkteVon("statik");
        Assert.True(punkte > 0);
        Assert.True(f.Verschieben("buchhaltung1", 0, out _));
        Assert.Equal(new[] { "buchhaltung1", "statik", "stahl" }, f.Schlange);
        Assert.Equal(punkte, f.PunkteVon("statik"), 6);
        Assert.False(f.Verschieben("stahl", 0, out var grund));
        Assert.Contains("Statik-Grundlagen", grund);
        Assert.False(f.Verschieben("statik", 2, out _));
        Assert.Equal(new[] { "buchhaltung1", "statik", "stahl" }, f.Schlange);
    }
}
