using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Prueffaelle 6, 7, 10, 17, 18 und 19 aus Bauplan 0.3, Abschnitt 7: Vorwarnung, Versagen, Einsturzkette, Zeit.</summary>
public class VersagenTests
{
    private static readonly Regelwerk Regeln = Regelwerk.Standard();

    /// <summary>Holzstuetze 3 m mit Testlast oben, so dass sie etwa die gewuenschte Auslastung hat.</summary>
    private static (Bauwerk Bw, Bauteil Stuetze) UeberlasteteStuetze(double ziel, string material = "holz")
    {
        var bw = NeuesBauwerk();
        var s = bw.Setze(BauteilArt.Stuetze, material, M(0, 0), M(0, 3));
        var q = bw.Katalog[material].QuerschnittFuer(BauteilArt.Stuetze)!;
        double tragkraft = q.DruckKN / (1 + Math.Pow(3 / q.KnicklaengeM, 2));
        double eigen = Statikrechnung.LastJeMeterKN(s, bw.Katalog) * 3;
        double tonnen = (ziel * tragkraft - eigen) / Statikrechnung.Erdbeschleunigung;
        Assert.NotNull(bw.TestlastSetzen(M(0, 3), tonnen, out var grund));
        Assert.Null(grund);
        return (bw, s);
    }

    [Theory]
    [InlineData(0.99, "holz", double.PositiveInfinity)]
    [InlineData(1.0, "holz", 24)] // R15-1 (Norman 11.12.2026): viermal so lange
    [InlineData(1.1, "holz", 24 - 20 * 0.1 / 0.15)]
    [InlineData(1.15, "holz", 4)]
    [InlineData(1.5, "holz", 1)]
    [InlineData(1.0, "stahl", 36)]
    [InlineData(1.0, "mauerwerk", 12)]
    public void Haltezeit_nach_Zahlenpaket(double auslastung, string material, double stunden)
    {
        double ist = Regeln.HaltezeitStunden(auslastung, material);
        if (double.IsInfinity(stunden)) Assert.True(double.IsInfinity(ist));
        else Assert.Equal(stunden, ist, 6);
    }

    [Fact]
    public void Fall06_UeberlasteteStuetze_warnt_und_bricht_nach_ihrer_Haltezeit()
    {
        var (bw, s) = UeberlasteteStuetze(1.10);
        double auslastung = bw.Statik.Fuer(s.Id)!.Auslastung;
        Assert.InRange(auslastung, 1.09, 1.11);
        double erwartet = Regeln.HaltezeitStunden(auslastung, "holz");

        var zeit = new Zeitlauf(bw);
        var meldungen = zeit.Voranschreiten(0.05);
        var warnung = Assert.Single(meldungen);
        Assert.Equal(Meldungsart.Warnung, warnung.Art);
        Assert.Contains($"Stütze Nr. {s.Id}", warnung.Text);
        Assert.Contains("knarz", warnung.Text);
        Assert.Contains(s.Id, zeit.Gewarnt);

        double vergangen = 0.05;
        while (bw.Finde(s.Id) is not null && vergangen < 40)
        {
            zeit.Voranschreiten(0.05);
            vergangen += 0.05;
        }
        Assert.Null(bw.Finde(s.Id));
        Assert.InRange(vergangen, erwartet - 0.1, erwartet + 0.1);
        Assert.Single(bw.Grundstueck.Truemmer);
        Assert.Empty(bw.Testlasten); // der Sandsack ist mitgefallen
    }

    [Fact]
    public void Fall06_Stahl_haelt_anderthalbmal_so_lange_wie_Holz()
    {
        double Bruchzeit(string material)
        {
            var (bw, s) = UeberlasteteStuetze(1.05, material);
            var zeit = new Zeitlauf(bw);
            double t = 0;
            while (bw.Finde(s.Id) is not null && t < 80) { zeit.Voranschreiten(0.2); t += 0.2; }
            return t;
        }
        double holz = Bruchzeit("holz"), stahl = Bruchzeit("stahl");
        Assert.InRange(stahl / holz, 1.4, 1.6);
    }

    [Fact]
    public void Entlastung_stoppt_den_Schaden_aber_er_bleibt()
    {
        var (bw, s) = UeberlasteteStuetze(1.10);
        var zeit = new Zeitlauf(bw);
        zeit.Voranschreiten(4); // R15-1: Haltezeiten viermal so lang
        double schaden = bw.SchadenVon(s.Id);
        Assert.InRange(schaden, 0.3, 0.45);
        bw.TestlastEntfernen(bw.Testlasten.Single().Id);
        zeit.Voranschreiten(24);
        Assert.NotNull(bw.Finde(s.Id));
        Assert.Equal(schaden, bw.SchadenVon(s.Id), 9);
        Assert.Empty(zeit.Gewarnt);
    }

    [Fact]
    public void Fall17_ExtremeUeberlast_bricht_sofort_auch_in_der_Pause()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        var s = v.Setzen(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3), out _)!;
        bw.TestlastSetzen(M(0, 3), 40, out _); // weit ueber 150 %
        var zeit = new Zeitlauf(bw);
        zeit.SetzeTempo(0);
        Assert.Empty(zeit.Takt(1)); // Pause: nichts laeuft
        var meldungen = zeit.NachAenderung();
        Assert.Null(bw.Finde(s.Id));
        Assert.Equal(Meldungsart.Einsturz, Assert.Single(meldungen).Art);
    }

    [Fact]
    public void Fall17_Teil_ueber_150_Prozent_setzen_bricht_im_selben_Schritt()
    {
        // Eine 12 m weit gespannte Stahlbeton-Decke traegt sich selbst und die Zimmerlast nicht.
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        v.Setzen(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3), out _);
        v.Setzen(BauteilArt.Stuetze, "holz", M(12, 0), M(12, 3), out _);
        var vorher = Spielstand.Speichern(bw);
        var traeger = v.Setzen(BauteilArt.Decke, "stahlbeton", M(0, 3), M(12, 3), out _);
        Assert.NotNull(traeger);
        Assert.True(v.LetzterEinsturz.Teile.Count >= 1, "Die Decke bricht sofort.");
        Assert.Null(bw.Finde(traeger!.Id));
        Assert.True(v.Zurueck());
        // Wie vorher, nur die ID-Zaehlung laeuft weiter (IDs werden nie wiederverwendet, L2).
        Assert.Equal(vorher.Replace("\"naechsteId\": 3", "\"naechsteId\": 4"), Spielstand.Speichern(bw));
        Assert.Empty(bw.Grundstueck.Truemmer);
    }

    [Fact]
    public void Fall18_Einsturzkette_reisst_alles_mit_was_nur_darauf_lag()
    {
        var bw = NeuesBauwerk();
        var links = bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(4, 0), M(4, 3));
        var traeger = bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3));
        var oben = bw.Setze(BauteilArt.Stuetze, "holz", M(2, 3), M(2, 6));
        bw.TestlastSetzen(M(2, 6), 0.5, out _);

        var einsturz = Versagensrechnung.Kette(bw, new[] { links.Id });
        var ids = einsturz.Teile.Select(b => b.Id).ToHashSet();
        Assert.Contains(links.Id, ids);
        Assert.Contains(traeger.Id, ids);
        Assert.Contains(oben.Id, ids);
        Assert.Equal(1, bw.Anzahl); // nur die rechte Stuetze steht noch
        Assert.Equal(3, bw.Grundstueck.Truemmer.Count());
        Assert.Single(einsturz.Lasten);
    }

    [Fact]
    public void Fall07_Stuetze_entfernen_verteilt_die_Last_auf_die_Nachbarn()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        var links = v.Setzen(BauteilArt.Stuetze, "stahl", M(0, 0), M(0, 3), out _)!;
        var mitte = v.Setzen(BauteilArt.Stuetze, "stahl", M(4, 0), M(4, 3), out _)!;
        var rechts = v.Setzen(BauteilArt.Stuetze, "stahl", M(8, 0), M(8, 3), out _)!;
        var decke = v.Setzen(BauteilArt.Decke, "stahl", M(0, 3), M(8, 3), out _)!;
        var vorher = bw.Statik;
        double nLinks = -vorher.Fuer(links.Id)!.NormalkraftKN, mDecke = vorher.Fuer(decke.Id)!.MomentKNm;

        Assert.Empty(bw.MitEinsturz(mitte.Id)); // die Decke liegt noch auf zwei Stuetzen
        Assert.True(v.Loeschen(mitte.Id, out _));
        Assert.True(v.LetzterEinsturz.Leer);
        var nachher = bw.Statik;
        Assert.True(-nachher.Fuer(links.Id)!.NormalkraftKN > 1.5 * nLinks, "Die Nachbarn tragen mehr.");
        Assert.True(-nachher.Fuer(rechts.Id)!.NormalkraftKN > 1.5 * nLinks);
        Assert.True(nachher.Fuer(decke.Id)!.MomentKNm > 2 * mDecke, "Die Decke biegt sich staerker.");
    }

    [Fact]
    public void Fall19_Abriss_mit_Rueckgaengig_stellt_alles_wieder_her()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        var links = v.Setzen(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3), out _)!;
        v.Setzen(BauteilArt.Stuetze, "holz", M(4, 0), M(4, 3), out _);
        v.Setzen(BauteilArt.Decke, "holz", M(0, 3), M(4, 3), out _);
        v.Setzen(BauteilArt.Stuetze, "holz", M(2, 3), M(2, 6), out _);
        bw.TestlastSetzen(M(2, 6), 1, out _);
        var vorher = Spielstand.Speichern(bw);

        Assert.Equal(2, bw.MitEinsturz(links.Id).Count);
        Assert.True(v.Loeschen(links.Id, out _));
        Assert.Equal(2, v.LetzterEinsturz.Teile.Count); // abgerissene Stuetze zaehlt nicht als Einsturz
        Assert.Equal(1, bw.Anzahl);
        Assert.Empty(bw.Testlasten);
        Assert.Equal(2, bw.Grundstueck.Truemmer.Count()); // keine Truemmer fuer das geplant abgerissene Teil

        Assert.True(v.Zurueck());
        Assert.Equal(vorher, Spielstand.Speichern(bw));
    }

    [Fact]
    public void Fall10_Pause_und_Tempo()
    {
        var bw = NeuesBauwerk();
        var zeit = new Zeitlauf(bw);
        Assert.Equal(1, zeit.Tempo);
        Assert.Equal("Tag 1 · 08:00", zeit.Uhrzeit);
        zeit.Takt(30); // 1×: 2 Spielminuten je Sekunde
        Assert.Equal(8 * 60 + 60, bw.Spielminuten, 6);
        zeit.SetzeTempo(4);
        zeit.Takt(30);
        Assert.Equal(8 * 60 + 60 + 240, bw.Spielminuten, 6);
        zeit.PauseUmschalten();
        Assert.True(zeit.Pausiert);
        zeit.Takt(100);
        Assert.Equal(8 * 60 + 300, bw.Spielminuten, 6);
        zeit.PauseUmschalten();
        Assert.Equal(4, zeit.Tempo); // weiter mit dem letzten Tempo
        zeit.Takt(16 * 60 * 60 / 8.0 / 60); // 16 Spielstunden spaeter ...
        Assert.Equal("Tag 2 · 05:00", zeit.Uhrzeit);
    }

    [Fact]
    public void Fall10_Warnung_bremst_auf_1x()
    {
        var (bw, _) = UeberlasteteStuetze(1.05);
        var zeit = new Zeitlauf(bw);
        zeit.SetzeTempo(4);
        var meldungen = zeit.Takt(1);
        Assert.Contains(meldungen, m => m.Art == Meldungsart.Warnung);
        Assert.Equal(1, zeit.Tempo);
        Assert.True(zeit.Gebremst);
    }

    [Fact]
    public void Mauerwerksriss_zaehlt_wie_100_Prozent()
    {
        var bw = NeuesBauwerk();
        var mauer = bw.Setze(BauteilArt.Stuetze, "mauerwerk", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "stahl", M(2, 0), M(2, 3));
        bw.Setze(BauteilArt.Traeger, "stahl", M(0, 3), M(4, 3)); // 2 m Ueberstand, Statik haelt ihn
        bw.TestlastSetzen(M(4, 3), 5, out _);
        var t = bw.Statik.Fuer(mauer.Id)!;
        Assert.True(t.Riss);
        Assert.True(Versagensrechnung.Wirksam(t, Regeln) >= 1.0);
        Assert.Equal(12, Versagensrechnung.RestStunden(bw, mauer, t), 6); // 24 Std. × 0,5 (spröde, R15-1)
    }

    [Fact]
    public void T37_Restzeit_am_Teil_kurz_und_klar()
    {
        Assert.Null(Versagensrechnung.BrichtInText(double.PositiveInfinity));
        Assert.Equal("bricht gleich!", Versagensrechnung.BrichtInText(0.4));
        Assert.Equal("bricht in ~3 Std.", Versagensrechnung.BrichtInText(2.7));
        Assert.Equal("bricht in ~2 Tagen", Versagensrechnung.BrichtInText(50));
    }
}
