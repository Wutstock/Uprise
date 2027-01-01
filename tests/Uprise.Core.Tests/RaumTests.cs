using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Abschnitt 7: Raumarten, Regeln, Nutzlast in der Statik, Startmotel und Spielstand.</summary>
public class RaumTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    private static void Decke(Bauwerk bw, int von, int bis, int hoehe) =>
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Decke, "holz", Punkt.AusMetern(von, hoehe), Punkt.AusMetern(bis, hoehe), out _));

    private static void Stuetze(Bauwerk bw, int x, int unten, int oben) =>
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", Punkt.AusMetern(x, unten), Punkt.AusMetern(x, oben), out _));

    [Fact]
    public void Raumarten_kommen_aus_der_Datei()
    {
        var k = Raumkatalog.Standard();
        Assert.Equal(20, k.Alle.Count); // Bauformen: Terrasse; 0.8: ein Technikraum mit Einbauten; 0.9: Aufzug, Restaurant; Welt und Untergrund: Vitrine, Tiefgarage; R31: Ausstellungsraum; R32: Skylobby; Heizarten: Öltank
        Assert.Equal(3, k["zimmer_einfach"].MinBreiteM);
        Assert.Equal(520, k["zimmer_komfort"].AusbauEuro + k["zimmer_komfort"].FensterEuro);
        Assert.True(k["treppe"].IstTreppe);
        Assert.True(k["flur"].IstWeg && k["treppe"].IstWeg && !k["flur"].IstTreppe);
        Assert.Equal(1, k["flur"].MinBreiteM);
        Assert.Equal(3, k.RaumhoeheM);
    }

    [Fact]
    public void Startmotel_hat_fuenf_Raeume_mit_60_Prozent_und_ein_kaputtes_Zimmer()
    {
        var plan = Motel().Raumplan;
        Assert.Equal(new[] { "rezeption", "zimmer_einfach", "zimmer_einfach", "gemeinschaftsbad", "abstellraum" }, plan.Raeume.Select(r => r.ArtId));
        Assert.All(plan.Raeume, r => Assert.Equal(0.6, r.Zustand));
        Assert.Single(plan.Raeume, r => r.Kaputt);
        Assert.Equal(15, plan.Raeume.Max(r => r.BisM));
    }

    [Fact]
    public void Regeln_Mindestbreite_Ueberlappung_Decke_und_Grundstueck()
    {
        var welt = Motel();
        var plan = welt.Raumplan;
        Assert.Contains("mindestens 3 m", plan.Pruefe("zimmer_einfach", 16, 18, 0).Grund);
        Assert.Contains("Hier steht schon: Abstellraum (13–15 m). Der Raum müsste dafür verkleinert oder abgerissen werden.", plan.Pruefe("zimmer_einfach", 13, 17, 0).Grund);
        Assert.Contains("Diese Räume müssten", plan.Pruefe("treppe", 3, 5, 0).Grund);
        Assert.True(plan.Pruefe("zimmer_einfach", 16, 19, 0).Erlaubt);
        Assert.Contains("Baugelände", plan.Pruefe("zimmer_einfach", 28, 31, 0).Grund);
        Assert.Contains("Decke", plan.Pruefe("zimmer_einfach", 16, 19, 1).Grund);
        Assert.True(plan.Pruefe("zimmer_einfach", 1, 4, 1).Erlaubt); // auf der Motel-Decke
    }

    [Fact]
    public void Komfortzimmer_braucht_eine_freie_Seite_fuer_das_Fenster()
    {
        var plan = Motel().Raumplan;
        Assert.True(plan.Pruefe("zimmer_komfort", 15, 20, 0).Erlaubt); // rechts frei
        Assert.NotNull(plan.Einrichten("zimmer_einfach", 20, 23, 0, out _));
        Assert.Contains("Fenster", plan.Pruefe("zimmer_komfort", 15, 20, 0).Grund); // links Abstellraum, rechts Zimmer
    }

    [Fact]
    public void Oberes_Stockwerk_ist_nur_mit_Treppe_erreichbar()
    {
        var plan = Motel().Raumplan;
        var oben = plan.Einrichten("zimmer_einfach", 1, 4, 1, out var grund);
        Assert.NotNull(oben);
        Assert.False(plan.Erreichbar(oben!));
        plan.Abreissen(plan.Raeume.First(r => r.ArtId == "abstellraum").Id);
        Assert.NotNull(plan.Einrichten("treppe", 13, 15, 0, out _));
        // Bauplan 0.7 (M2): Die Treppe führt bei x = 14 nach oben, dort steht noch nichts – Lücke bis zum Zimmer (M1).
        Assert.False(plan.Erreichbar(oben!));
        Assert.True(plan.ErreichbarNachAlterRegel(oben!));
        var flur = plan.Einrichten("flur", 4, 15, 1, out var warum);
        Assert.True(flur is not null, warum);
        Assert.True(plan.Erreichbar(oben!));
    }

    [Fact]
    public void Raum_oben_belastet_die_Decke_darunter_im_Sandkasten_bleibt_die_Pauschale()
    {
        var welt = Motel();
        var bw = welt.Bauwerk;
        var decke = bw.Bauteile.Single(b => b.Art == BauteilArt.Decke);
        double leer = bw.Statik.Fuer(decke.Id)!.Auslastung;
        Assert.False(bw.PauschaleNutzlast);
        welt.Raumplan.Einrichten("abstellraum", 5, 10, 1, out _); // 500 kg/m², schwerste Raumart
        double voll = bw.Statik.Fuer(decke.Id)!.Auslastung;
        Assert.True(voll > leer * 1.5, $"leer {leer:P0}, voll {voll:P0}");
        Assert.Equal(5, bw.Nutzlasten.Count);
        welt.Sandkasten();
        Assert.True(bw.PauschaleNutzlast);
        Assert.Empty(bw.Nutzlasten);
    }

    [Fact]
    public void Abriss_gibt_30_Prozent_zurueck_und_das_Tragwerk_bleibt()
    {
        var welt = Motel();
        int teile = welt.Bauwerk.Anzahl;
        var bad = welt.Raumplan.Raeume.First(r => r.ArtId == "gemeinschaftsbad");
        Assert.Equal(120, welt.Raumplan.Abreissen(bad.Id), 6);
        Assert.Equal(4, welt.Raumplan.Anzahl);
        Assert.Equal(teile, welt.Bauwerk.Anzahl);
        Assert.Equal(-1, welt.Raumplan.Abreissen(bad.Id));
    }

    [Fact]
    public void Raum_auf_neuer_Decke_im_zweiten_Stock()
    {
        var welt = Motel();
        var bw = welt.Bauwerk;
        foreach (int x in new[] { 16, 20 }) Stuetze(bw, x, 0, 3);
        Decke(bw, 16, 20, 3);
        Assert.NotNull(welt.Raumplan.Einrichten("zimmer_standard", 16, 20, 1, out var grund));
        Assert.True(welt.Raumplan.Getragen(welt.Raumplan.Raeume.Last()));
    }

    [Fact]
    public void Raeume_kommen_mit_dem_Spielstand_zurueck()
    {
        var welt = Motel();
        welt.Raumplan.Einrichten("zimmer_einfach", 1, 4, 1, out _);
        var json = Spielstand.Speichern(welt);
        var neu = Motel();
        neu.Sandkasten();
        Spielstand.Laden(neu, json);
        Assert.Equal(6, neu.Raumplan.Anzahl);
        Assert.Equal(welt.Raumplan.Raeume, neu.Raumplan.Raeume);
        Assert.Equal(json, Spielstand.Speichern(neu));
        Assert.Equal(3, neu.Bauwerk.Nutzlasten.Count); // 3 m Zimmer oben, je Meter eine Punktlast
    }

    [Fact]
    public void Raum_ohne_Decke_stuerzt_nach_einem_Einsturz_mit_ein()
    {
        // Spieltest 09.12.2026 (T-36): Die Decke bricht, der Raum darauf darf nicht in der Luft stehen bleiben.
        var welt = Motel();
        var bw = welt.Bauwerk;
        foreach (int x in new[] { 16, 20 }) Stuetze(bw, x, 0, 3);
        Decke(bw, 16, 20, 3);
        var zimmer = welt.Raumplan.Einrichten("zimmer_standard", 16, 20, 1, out _)!;
        var decke = bw.Bauteile.Last(b => b.Art == BauteilArt.Decke);
        Uprise.Core.Versagen.Versagensrechnung.Kette(bw, new[] { decke.Id });
        var danach = welt.Raumplan.Finde(zimmer.Id)!;
        Assert.True(danach.Kaputt);
        Assert.Equal(0, danach.Zustand);
        Assert.True(welt.Raumplan.Eingestuerzt(danach));
        Assert.All(welt.Raumplan.Raeume.Where(r => r.Id != zimmer.Id), r => Assert.False(welt.Raumplan.Eingestuerzt(r)));
        Assert.Equal(-1, welt.Instandhaltung.Reparieren(danach, out var grund));
        Assert.NotNull(grund);
    }

    [Fact]
    public void Gaestezimmer_ist_ein_Eintrag_mit_drei_Stufen()
    {
        // Norman 09.12.2026 (R5-1, T-38): erst Rahmen ziehen, dann Einfach/Standard/Komfort waehlen.
        var k = Raumkatalog.Standard();
        Assert.Equal(new[] { "zimmer_einfach", "zimmer_standard", "zimmer_komfort" }, k.Auswahl(Raumkatalog.Gaestezimmer).Select(a => a.Id));
        Assert.Equal(new[] { "rezeption" }, k.Auswahl("rezeption").Select(a => a.Id));
        Assert.DoesNotContain(k.Auswahl(null), a => a.IstWeg);
        var leiste = k.Bauleiste();
        Assert.Equal(Raumkatalog.Gaestezimmer, leiste[0]);
        Assert.DoesNotContain("zimmer_einfach", leiste);
        Assert.DoesNotContain("treppe", leiste);
        Assert.Contains("rezeption", leiste);
        Assert.Equal("Gästezimmer", k.AuswahlName(Raumkatalog.Gaestezimmer));
    }
}
