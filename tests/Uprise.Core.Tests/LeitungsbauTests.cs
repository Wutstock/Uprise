using Uprise.Core;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.5, Teil B: Leitungen bauen (Prueffaelle 47, 48), Installationswand, Zwischendecke, Abriss, Spielstand.</summary>
public class LeitungsbauTests
{
    private static Punkt P(double x, double y) => Punkt.AusMetern(x, y);

    private static Spielwelt Welt()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.Sandkasten();
        return welt;
    }

    /// <summary>Sandkasten: Stuetzen bei 0 und 12, Decke darueber, normale Wand bei 4, Installationswand bei 8.</summary>
    private static Spielwelt Gestell()
    {
        var welt = Welt();
        var v = welt.Verlauf;
        Assert.NotNull(v.Setzen(BauteilArt.Stuetze, "holz", P(0, 0), P(0, 3), out _));
        Assert.NotNull(v.Setzen(BauteilArt.Stuetze, "holz", P(12, 0), P(12, 3), out _));
        Assert.NotNull(v.Setzen(BauteilArt.Wand, "mauerwerk", P(4, 0), P(4, 3), out var g1));
        Assert.NotNull(v.Setzen(BauteilArt.Installationswand, "mauerwerk", P(8, 0), P(8, 3), out var g2));
        Assert.NotNull(v.Setzen(BauteilArt.Decke, "holz", P(0, 3), P(12, 3), out var g3));
        return welt;
    }

    private static Leitung? Lege(Spielwelt w, string mat, (double, double) a, (double, double) b, out string? grund) =>
        w.Baufirma.Leitung(mat, P(a.Item1, a.Item2), P(b.Item1, b.Item2), out grund);

    [Fact]
    public void Installationswand_kostet_1_6_und_wiegt_1_5_der_Wand()
    {
        var k = Materialkatalog.Standard();
        var wand = k.Berechne(BauteilArt.Wand, "mauerwerk", 3);
        var iw = k.Berechne(BauteilArt.Installationswand, "mauerwerk", 3);
        Assert.Equal(wand.PreisEuro * 1.6, iw.PreisEuro, 6);
        Assert.Equal(wand.GewichtKg * 1.5, iw.GewichtKg, 6);
        Assert.True(Bauteil.IstSenkrechteArt(BauteilArt.Installationswand));
        Assert.Equal(Punkt.ViertelJeMeter / 2, Raster.Schritt(BauteilArt.Installationswand)); // 0,5 m, direkt neben die Wand (T-88)
        Assert.NotNull(k["mauerwerk"].QuerschnittFuer(BauteilArt.Installationswand));
    }

    [Fact]
    public void Fall47_Platz_in_Decke_Wand_und_Installationswand()
    {
        var w = Gestell();
        // Je Decke oder Wand nur eine Leitung je Art (Norman 10.12.2026, T-97).
        Assert.NotNull(Lege(w, "kupfer_duenn", (1, 3), (11, 3), out _));
        Assert.NotNull(Lege(w, "verzinkt", (1, 3), (11, 3), out _));
        Assert.Null(Lege(w, "kupfer_duenn", (2, 3), (3, 3), out var voll));
        Assert.Contains("schon ein Stromkabel", voll);
        Assert.NotNull(Lege(w, "kupfer_duenn", (11, 3), (12, 3), out _)); // anschließen ans Ende geht

        Assert.Null(Lege(w, "kupfer_dick", (4, 0), (4, 3), out var dick));
        Assert.Contains("normale Wand", dick);
        Assert.NotNull(Lege(w, "kupfer_duenn", (4, 0), (4, 3), out _));
        Assert.Null(Lege(w, "verzinkt", (4, 1), (4, 2), out var wandVoll));
        Assert.Contains("Kein Platz", wandVoll);

        Assert.NotNull(Lege(w, "kupfer_dick", (8, 0), (8, 3), out _));
        Assert.NotNull(Lege(w, "verzinkt_dick", (8, 0), (8, 3), out _));
        Assert.Null(Lege(w, "kupfer_duenn", (8, 0), (8, 1), out var iwStrom));
        Assert.Contains("schon ein Stromkabel", iwStrom);

        Assert.Null(Lege(w, "kupfer_duenn", (1, 5), (3, 5), out var luft));
        Assert.Contains("nicht frei in der Luft", luft);
        Assert.Null(Lege(w, "kupfer_duenn", (2, 0), (2, 3), out _)); // keine Wand bei 2 m
        Assert.Null(Lege(w, "blei", (1, 3), (2, 3), out var blei));
        Assert.Contains("nicht mehr zu kaufen", blei);
    }

    [Fact]
    public void Zwischendecke_bietet_sechs_Plaetze_wiegt_und_verschwindet_mit_dem_Raum()
    {
        var w = Gestell();
        var raum = w.Raumplan.Einrichten("zimmer_einfach", 4, 8, 0, out var g);
        Assert.NotNull(raum);
        Assert.True(w.Baufirma.Zwischendecke(raum!.Id, out _));
        Assert.True(w.Raumplan.Finde(raum.Id)!.Zwischendecke);
        Assert.False(w.Baufirma.Zwischendecke(raum.Id, out var doppelt));
        Assert.NotNull(doppelt);
        w.Raumplan.PauschalSetzen(false);
        Assert.Contains(w.Raumplan.LastenVon(w.Raumplan.Finde(raum.Id)!), l => l.Ort.Y == P(0, 3).Y);

        double y = 2.75;
        Assert.NotNull(Lege(w, "kupfer_duenn", (4, y), (8, y), out _));
        Assert.NotNull(Lege(w, "verzinkt", (4, y), (8, y), out _));
        Assert.Null(Lege(w, "kupfer_duenn", (4, y), (5, y), out _)); // eine je Art
        Assert.Null(Lege(w, "kupfer_duenn", (3, y), (5, y), out _)); // ragt aus dem Raum

        w.RaumAbreissen(raum.Id);
        Assert.DoesNotContain(w.Leitungen.Alle, l => l.Start.Y == P(0, y).Y);
    }

    [Fact]
    public void Leitung_verschwindet_mit_ihrem_Bauteil_und_Abriss_gibt_30_Prozent()
    {
        var w = Gestell();
        var l = Lege(w, "kupfer_duenn", (4, 0), (4, 3), out _)!;
        var wand = w.Bauwerk.Bauteile.First(b => b.Art == BauteilArt.Wand);
        Assert.Single(w.Leitungen.Im(wand));
        IReadOnlyList<Leitung>? weg = null;
        w.Leitungen.Zerstoert += x => weg = x;
        w.Bauwerk.Entfernen(wand.Id);
        Assert.Null(w.Leitungen.Finde(l.Id));
        Assert.Single(weg!);

        var d = Lege(w, "verzinkt", (1, 3), (6, 3), out _)!;
        Assert.Equal(5 * 6 * 0.3, w.Leitungen.Abreissen(d.Id), 6);
        Assert.Empty(w.Leitungen.Alle);
    }

    [Fact]
    public void Fall48_Kosten_je_Meter_ueber_die_Baufirma_zaehlt_erst_fertig()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        welt.Leitungen.Leeren(); // ohne die Altleitungen des Motels, damit in der Decke Platz ist
        var decke = welt.Bauwerk.Bauteile.First(b => b.Art == BauteilArt.Decke && b.LaengeMeter >= 4);
        double vorher = welt.Kasse.Kontostand;
        var a = decke.Start;
        var l = welt.Baufirma.Leitung("verzinkt", a, a with { X = a.X + 4 * Punkt.ViertelJeMeter }, out var grund);
        Assert.True(l is not null, grund);
        Assert.Equal(vorher - 4 * 6, welt.Kasse.Kontostand, 6);
        Assert.False(welt.Leitungen.Finde(l!.Id)!.Fertig);
        Assert.Empty(welt.Leitungen.Fertige(Medium.Wasser));
        var auftrag = Assert.Single(welt.Baufirma.Auftraege);
        Assert.Equal(1.0, auftrag.GesamtStunden, 6); // 4 m × 0,25 h im Erdgeschoss
        welt.Zeit.Voranschreiten(auftrag.RestStunden + 0.01);
        Assert.True(welt.Leitungen.Finde(l.Id)!.Fertig);

        // Dickes Kabel braucht im Motel die Forschung Elektrik 1.
        Assert.Null(welt.Baufirma.Leitung("kupfer_dick", a, a with { X = a.X + 4 }, out var forschung));
        Assert.Contains("erforscht", forschung);

        // Abbruch: Ungebautes ganz zurueck, Leitung weg.
        var zweite = welt.Baufirma.Leitung("kupfer_duenn", a, a with { X = a.X + 8 }, out _)!;
        double mitte = welt.Kasse.Kontostand;
        welt.Baufirma.Abbrechen(welt.Baufirma.Auftraege.Single().Id);
        Assert.Equal(mitte + 2 * 3, welt.Kasse.Kontostand, 6);
        Assert.Null(welt.Leitungen.Finde(zweite.Id));
    }

    [Fact]
    public void Leitungen_und_Zwischendecke_im_Spielstand()
    {
        var w = Gestell();
        var raum = w.Raumplan.Einrichten("zimmer_einfach", 4, 8, 0, out _)!;
        w.Baufirma.Zwischendecke(raum.Id, out _);
        Lege(w, "kupfer_duenn", (1, 3), (11, 3), out _);
        Lege(w, "verzinkt", (4, 2.75), (8, 2.75), out _);
        string json = Spielstand.Speichern(w);
        var neu = Gestell();
        Spielstand.Laden(neu, json);
        Assert.Equal(2, neu.Leitungen.Alle.Count);
        Assert.True(neu.Raumplan.Raeume.Single().Zwischendecke);
        Assert.Equal(w.Leitungen.NaechsteId, neu.Leitungen.NaechsteId);
    }

    [Fact]
    public void Einrasten_auf_vollen_Meter_oder_Zwischendecke()
    {
        var w = Gestell();
        var raum = w.Raumplan.Einrichten("zimmer_einfach", 4, 8, 0, out _)!;
        var platz = w.Leitungen.Platz;
        Assert.Equal(P(5, 3), platz.Fange(5.3, 3.2));
        w.Baufirma.Zwischendecke(raum.Id, out _);
        Assert.Equal(P(5, 2.75), platz.Fange(5.3, 2.8));
        Assert.Equal(P(2, 3), platz.Fange(2.2, 2.8)); // ausserhalb des Raums keine Zwischendecke
        Assert.Equal(P(9, 3), platz.FangeEnde(P(5, 3), 9.2, 3.6));
        Assert.Equal(P(4, 2.75), platz.FangeEnde(P(4, 0), 4.3, 2.8));
        var l = Lege(w, "kupfer_duenn", (1, 3), (11, 3), out _)!;
        Assert.Equal(l.Id, w.Leitungen.Am(6, 3.1, 0.2)!.Id);
        Assert.Null(w.Leitungen.Am(6, 3.5, 0.2));
        Assert.NotNull(Lege(w, "verzinkt", (1, 3), (11, 3), out _));
        // Je Art eine: In derselben Decke liegen Kabel und Rohr, das Kontextmenü fragt nach (Paket Stromnetz).
        Assert.Equal(new[] { Medium.Strom, Medium.Wasser }, w.Leitungen.AlleAm(6, 3.1, 0.2).Select(x => x.Medium));
    }
}
