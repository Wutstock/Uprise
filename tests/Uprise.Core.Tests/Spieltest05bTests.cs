using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Zweiter Spieltest 0.5 (Norman 10.12.2026 abends, T-83 bis T-100).</summary>
public class Spieltest05bTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void T95_Hochrechnung_ohne_Gaeste_sind_die_Tageskosten_mit_Gaesten_mehr()
    {
        var w = Motel();
        Assert.Empty(w.Gaeste.Gaeste);
        Assert.Equal(-w.Betriebskosten.Tageskosten(), w.Hochrechnung(), 6);
        // Einen Tag laufen lassen: wer eincheckt, zählt sofort mit seinem Preis je Nacht.
        for (int h = 0; h < 7 * 24 && w.Gaeste.Gaeste.Count == 0; h++) w.Zeit.Voranschreiten(1);
        Assert.NotEmpty(w.Gaeste.Gaeste);
        Assert.True(w.Hochrechnung() > -w.Betriebskosten.Tageskosten());
    }

    [Fact]
    public void T98_Eine_Kraft_hat_die_Rezeption_nachts_zu_und_der_Grund_nennt_die_Zeiten()
    {
        var w = Motel();
        Assert.Equal(1, w.Gaeste.Rezeptionskraefte);
        Assert.False(w.Gaeste.RezeptionOffen(23));
        Assert.True(w.Gaeste.RezeptionOffen(12));
        w.Zeit.Voranschreiten((23 * 60 - w.Kalender.Spielminuten % Kalender.MinutenJeTag + Kalender.MinutenJeTag) % Kalender.MinutenJeTag / 60 + 0.1);
        Assert.False(w.Gaeste.RezeptionJetztOffen); // 23 Uhr
        Assert.Contains("6–22 Uhr", w.Gaeste.RezeptionZuGrund);
        Assert.Contains("6–22 Uhr", w.Gaeste.RezeptionNachtsSchild);
    }

    [Fact]
    public void T88_Installationswand_rastet_direkt_neben_eine_Wand()
    {
        var w = Motel();
        int links = w.Start.MotelLinksM;
        // Maus 0,4 m links neben der Außenwand: landet 0,5 m daneben, nicht auf der Wand.
        var fang = Fangen.Start(w.Bauwerk, BauteilArt.Installationswand, links - 0.4, 0, 1);
        Assert.Equal(links * Punkt.ViertelJeMeter - 2, fang.Punkt.X);
    }

    [Fact]
    public void T92_Geld_je_Tag_trennt_Einnahmen_und_Ausgaben_und_laesst_den_Kredit_weg()
    {
        var kasse = new Kasse(() => 5) { Unbegrenzt = false };
        kasse.Buchen(Buchungsgruppe.Zimmer, "a", 80, tag: 3);
        kasse.Buchen(Buchungsgruppe.Personal, "b", -30, tag: 3);
        kasse.Buchen(Buchungsgruppe.Finanzierung, "Kredit", 1000, tag: 3);
        var (rein, raus) = Verlaufszahlen.GeldJeTag(kasse, 2, 4);
        Assert.Equal(new[] { 0.0, 80, 0 }, rein.Punkte.Select(p => p.Wert));
        Assert.Equal(new[] { 0.0, 30, 0 }, raus.Punkte.Select(p => p.Wert));
        Assert.Equal((1, 4), Verlaufszahlen.Zeitraum(5));
        Assert.Equal((6, 19), Verlaufszahlen.Zeitraum(20));
    }

    [Fact]
    public void T92_Kuchen_zeigt_hoechstens_sechs_Stuecke_der_Rest_ist_Sonstiges()
    {
        var acht = Enumerable.Range(1, 8).Select(i => new Anteil($"P{i}", i)).Append(new Anteil("Null", 0));
        var k = Verlaufszahlen.Zusammenfassen(acht);
        Assert.Equal(Verlaufszahlen.HoechstensStuecke, k.Count);
        Assert.Equal("P8", k[0].Name);
        Assert.Equal("Sonstiges", k[^1].Name);
        Assert.Equal(3 + 2 + 1, k[^1].Wert, 6); // 8..4 einzeln, 3+2+1 zusammen
    }

    [Fact]
    public void T92_Motel_liefert_Belegung_Zufriedenheit_und_Loehne_je_Aufgabe()
    {
        var w = Motel();
        for (int h = 0; h < 10 * 24; h++) w.Zeit.Voranschreiten(1);
        var (von, bis) = Verlaufszahlen.Zeitraum(w.Kalender.Tag);
        var belegung = Verlaufszahlen.BelegungJeTag(w.Gaeste.Belegung, von, bis);
        Assert.NotEmpty(belegung.Punkte);
        Assert.All(belegung.Punkte, p => Assert.InRange(p.Wert, 0, 100));
        var zufrieden = Verlaufszahlen.ZufriedenheitJeTag(w.Bewertung.Stimmen, von, bis);
        Assert.All(zufrieden.Punkte, p => Assert.InRange(p.Wert, 0, 100));
        Assert.NotEmpty(zufrieden.Punkte);
        var lohn = Verlaufszahlen.LohnJeAufgabe(w.Personal.Team, w.Personal.Regeln);
        Assert.Equal(w.Personal.Team.Sum(m => m.LohnJeTag), lohn.Sum(a => a.Wert), 6);
        Assert.NotEmpty(Verlaufszahlen.Ausgabenanteile(w.Kasse, von, bis));
    }

    [Fact]
    public void Figurenweg_Figur_laeuft_im_Schritttempo_zum_naechsten_Platz_und_bleibt_dann_stehen()
    {
        var plaetze = new[] { 0.2, 0.8 };
        // Nummer 0: Takt 1 beginnt bei 5000 ms, Weg 0,6 × 5 m = 3 m → 2500 ms Laufen nach rechts.
        var anfang = Gaeste.Figurenweg.Berechnen(5000, 0, plaetze, 5, 6);
        Assert.True(anfang.Laeuft);
        Assert.Equal(0.2, anfang.Anteil, 6);
        var mitte = Gaeste.Figurenweg.Berechnen(6250, 0, plaetze, 5, 6);
        Assert.True(mitte.Laeuft);
        Assert.False(mitte.NachLinks);
        Assert.Equal(0.5, mitte.Anteil, 6);
        Assert.InRange(mitte.Bild, 0, 5);
        var angekommen = Gaeste.Figurenweg.Berechnen(7600, 0, plaetze, 5, 6);
        Assert.False(angekommen.Laeuft);
        Assert.Equal(0.8, angekommen.Anteil, 6);
        // Danach zurück nach links; gleiche Uhr = gleiches Ergebnis (Pause friert ein).
        Assert.True(Gaeste.Figurenweg.Berechnen(10500, 0, plaetze, 5, 6).NachLinks);
        Assert.Equal(mitte, Gaeste.Figurenweg.Berechnen(6250, 0, plaetze, 5, 6));
    }
}
