using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Normans Test 0.8, Teil 4 (16.12.2026, 4 Bilder): T-186–T-190 mit seinem Spielstand (stock_08c.json).</summary>
public class Test08Teil4Tests
{
    private static Spielwelt Stock()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_08c.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        w.Kasse.Buchen(Buchungsgruppe.Bau, "Test", 2000);
        return w;
    }

    private static Punkt P(double xM, double yM) => new((int)(xM * Punkt.ViertelJeMeter), (int)(yM * Punkt.ViertelJeMeter));

    [Fact]
    public void T189_Kabel_mit_Luecke_ist_tot_und_der_Raum_sagt_warum()
    {
        var w = Stock();
        var e = w.Versorgung.Ergebnis(Medium.Strom);
        // Normans Kabel in der EG-Decke: 0,5–1 m und 18–28 m, dazwischen fehlt es (1–18 m).
        var hinten = w.Leitungen.Fertige(Medium.Strom).Where(l => l.Start.Y == P(0, 3).Y && l.Start.X >= P(18, 0).X).ToList();
        Assert.NotEmpty(hinten);
        Assert.All(hinten, l => Assert.DoesNotContain(l.Id, e.AmNetz));
        Assert.Contains(w.Leitungen.Fertige(Medium.Strom), l => e.AmNetz.Contains(l.Id)); // Rezeption-Strang hängt dran
        var zimmer = w.Raumplan.Raeume.Single(r => r.VonM == 19 && r.Stockwerk == 0);
        Assert.Equal("Leitung ohne Netz", w.Versorgung.FehltWeil(zimmer, Medium.Strom));
        Assert.Contains("keine Verbindung zum Netz", w.Auskunft.Raum(zimmer, w.Kalender.Jahreszeit));
        var einfach = w.Raumplan.Raeume.Single(r => r.VonM == 4 && r.Stockwerk == 0);
        Assert.Equal("keine Leitung", w.Versorgung.FehltWeil(einfach, Medium.Strom));
        Assert.Null(w.Versorgung.FehltWeil(einfach, Medium.Wasser));
    }

    [Fact]
    public void T188_Bilanz_zeigt_gebraucht_verfuegbar_und_wie_viele_leer_ausgehen()
    {
        var w = Stock();
        var strom = w.Versorgung.Bilanz(Medium.Strom);
        Assert.Equal(25, strom.Leistung, 3); // Hausanschluss 15 + Generator 10
        Assert.Equal(15, strom.Hausanschluss, 3);
        Assert.True(strom.Bedarf > strom.Ankommt);
        Assert.True(strom.OhneAnschluss >= 8);
        Assert.False(strom.AllesGut);
        var wasser = w.Versorgung.Bilanz(Medium.Wasser);
        Assert.True(wasser.AllesGut);
        Assert.Equal(90, wasser.Leistung, 3);
    }

    [Fact]
    public void T187_Reparieren_bestellt_die_fehlende_Decke_darueber_mit()
    {
        var w = Stock();
        var imbiss = w.Raumplan.Raeume.Single(r => r.ArtId == "imbiss");
        var decke = w.Bauwerk.Bauteile.Single(b => b.Art == Uprise.Core.BauteilArt.Decke && b.Start.Y == P(0, 6).Y && b.Ende.X == P(22, 0).X);
        Assert.True(w.Bauwerk.Entfernen(decke.Id));
        w.Raumplan.Aendern(w.Raumplan.Finde(imbiss.Id)! with { Kaputt = true, Zustand = 0 });
        Assert.Single(w.Raumplan.DeckenLuecken(imbiss.VonM, imbiss.BisM, 6, w.Baufirma.GeplanteTeile));
        double euro = w.RaumReparieren(imbiss.Id, out var grund, out var hinweis);
        Assert.True(euro > 0, grund);
        Assert.False(w.Raumplan.Finde(imbiss.Id)!.Kaputt);
        Assert.Contains("mit in Auftrag", hinweis);
        Assert.Empty(w.Raumplan.DeckenLuecken(imbiss.VonM, imbiss.BisM, 6, w.Baufirma.GeplanteTeile));
    }

    [Fact]
    public void T190_Technikraum_mit_Generator_hat_das_Kabel_rundherum_und_neue_Einbauten_bringen_ihren_Ring()
    {
        var w = Stock();
        var technik = w.Raumplan.Raeume.Single(r => r.ArtId == Einbauplan.Technikraum);
        var strom = w.Leitungen.Fertige(Medium.Strom).ToList();
        // Technikraum-Wände sind Versorgungswände: neben dem Wasserrohr hat auch das Kabel Platz.
        Assert.Contains(strom, l => l.IstSenkrecht && l.Start.X == P(4, 0).X && l.Start.Y == P(0, -3).Y); // rechte Wand
        Assert.Contains(strom, l => l.IstSenkrecht && l.Start.X == P(1, 0).X && l.Start.Y == P(0, -3).Y); // linke Wand
        Assert.Contains(strom, l => !l.IstSenkrecht && l.Start.Y == P(0, -3).Y);                          // Boden
        // Kein zweites Kabel dort, wo schon eins lag (Decke 1–4 m).
        Assert.Single(strom, l => !l.IstSenkrecht && l.Start.Y == 0 && l.Start.X >= P(1, 0).X);
        // Der ganze Ring hängt am Netz (über das Kabel in der Kellerdecke), keine toten Stücke.
        Assert.True(w.Versorgung.Angeschlossen(technik, Medium.Strom));
        var amNetz = w.Versorgung.Ergebnis(Medium.Strom).AmNetz;
        Assert.All(strom.Where(l => l.Start.Y < 0), l => Assert.Contains(l.Id, amNetz));
        // Ein zweites Mal Laden legt nichts doppelt.
        int vorher = w.Leitungen.Alle.Count;
        Assert.Equal(0, w.Technik.Legen());
        Assert.Equal(vorher, w.Leitungen.Alle.Count);
    }
}
