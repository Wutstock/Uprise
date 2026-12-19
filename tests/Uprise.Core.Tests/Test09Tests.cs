using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Normans Test 0.9 (19.12.2026, 2 Bilder): T-191–T-196 mit seinem Spielstand (stock_09.json).</summary>
public class Test09Tests
{
    private static Spielwelt Stock()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_09.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        return w;
    }

    [Fact]
    public void T196_Kopfleiste_zeigt_den_echten_Schnitt_der_letzten_drei_Tage()
    {
        var w = Stock();
        Assert.Equal(12, w.Kalender.Tag); // kurz nach Mitternacht, Tag 11 ist gerade abgerechnet
        Assert.Equal(-0.78, w.Kasse.Kontostand, 2);
        // Tage 9–11: Zimmer minus Löhne und Kosten = −97, −94, +92 € (ohne Bau, Kredit, Forschung).
        Assert.Equal((-97 - 94 + 92) / 3.0, w.Kasse.BetriebsSchnitt(12)!.Value, 0);
        Assert.Null(new Kasse(() => 1).BetriebsSchnitt(1));
    }

    [Fact]
    public void T192_Serviceraum_zeigt_Personal_und_leere_Plaetze()
    {
        var w = Stock();
        var imbiss = w.Raumplan.Raeume.First(r => r.ArtId == "imbiss");
        var b = w.Besetzung(imbiss)!;
        Assert.Equal("imbiss", b.Platz.Rolle);
        Assert.Equal(1, b.Da.Count + b.Fehlen);
        Assert.Equal(w.Personal.Anzahl("imbiss") > 0 ? 0 : 1, b.Fehlen);
        Assert.Null(w.Besetzung(w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer"))));
        // Restaurant: 2 Köche, wie die Gästeregeln (dort öffnet es erst mit 2)
        Assert.Equal(w.Gaeste.Regeln.Restaurant.KraefteJeRaum, w.Personal.Regeln.Arbeitsplaetze["restaurant"].Kraefte);
        var buero = new Raum(900, "planungsbuero", 0, 6, 0);
        Assert.Equal(3, w.Personal.Regeln.Arbeitsplaetze["planungsbuero"].KraefteFuer(buero));
    }
}
