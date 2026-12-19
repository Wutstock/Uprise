using Uprise.Core.Boden;
using Uprise.Core.Geld;
using Uprise.Core.Statik;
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
    public void T193_Keller_zaehlt_als_Fundament()
    {
        var w = Stock();
        var bw = w.Bauwerk;
        // Technikraum im Keller von 1 bis 4 m: Füße dort stehen auf dem Keller.
        Assert.Contains((Punkt.AusMetern(1, 0).X, Punkt.AusMetern(4, 0).X), bw.Kellerbereiche);
        Assert.True(bw.UeberKeller(Punkt.AusMetern(4, 0).X));
        Assert.False(bw.UeberKeller(Punkt.AusMetern(5, 0).X));
        // Ein Fundament über dem Keller wird abgelehnt, mit verständlichem Grund; daneben geht es.
        var p = bw.Pruefe(BauteilArt.Fundament, "mauerwerk", Punkt.AusMetern(3.5, 0), Punkt.AusMetern(4.5, 0), tiefeMeter: 1);
        Assert.False(p.Erlaubt);
        Assert.Contains("Keller", p.Grund);
        Assert.True(bw.Pruefe(BauteilArt.Fundament, "mauerwerk", Punkt.AusMetern(4, 0), Punkt.AusMetern(5, 0), tiefeMeter: 1).Erlaubt);
    }

    [Fact]
    public void T193_hoher_Bau_auf_Keller_braucht_kein_Fundament()
    {
        Gruendung Fuss(bool keller)
        {
            var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard(), Bodenkarte.Einheitlich("lehm"));
            for (int s = 0; s < 4; s++)
            {
                bw.Setze(BauteilArt.Stuetze, "holz", Punkt.AusMetern(30, s * 3), Punkt.AusMetern(30, s * 3 + 3));
                bw.Setze(BauteilArt.Stuetze, "holz", Punkt.AusMetern(34, s * 3), Punkt.AusMetern(34, s * 3 + 3));
                bw.Setze(BauteilArt.Decke, "holz", Punkt.AusMetern(30, s * 3 + 3), Punkt.AusMetern(34, s * 3 + 3));
            }
            if (keller) bw.NutzlastenSetzen(true, Array.Empty<Testlast>(), new[] { (Punkt.AusMetern(30, 0).X, Punkt.AusMetern(34, 0).X) });
            return bw.Gruendungen().Single(g => g.XVon == Punkt.AusMetern(30, 0).X);
        }
        var ohne = Fuss(false);
        var mit = Fuss(true);
        Assert.True(ohne.FehltFundament);
        Assert.False(mit.FehltFundament);
        Assert.True(mit.DruckKNm2 < ohne.DruckKNm2 / 3); // trägt wie ein 1-m-Fundament, nicht nur ohne Strafe
        Assert.True(mit.CmJeTag <= ohne.CmJeTag);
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
