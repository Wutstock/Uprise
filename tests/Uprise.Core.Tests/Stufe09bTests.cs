using System.Text.Json.Nodes;
using Uprise.Core.Gaeste;
using Uprise.Core.Hilfe;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Stufe 0.9b „Mehr Gäste für den Turm“ (R27, Norman 19.12.2026).</summary>
public class Stufe09bTests
{
    private static string Stock09() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_09.json"));

    [Fact]
    public void Turm_bringt_ab_dem_2_Stock_mehr_Zufallsgaeste()
    {
        var a = Gaesteregeln.Standard().Anreise;
        Assert.Equal(0, a.Turmgaeste(0));
        Assert.Equal(0, a.Turmgaeste(1));
        Assert.Equal(0.5, a.Turmgaeste(2));
        Assert.Equal(1.5, a.Turmgaeste(4));
    }

    /// <summary>N-3 (Norman 26.12.2026): Bis zum 4. Stock bleibt alles wie bisher, ab dem 5. zählt jedes Stockwerk fünfmal so viel.</summary>
    [Fact]
    public void Prueffall215_Hochhaus_ab_dem_5_Stock_lockt_deutlich_mehr_Gaeste()
    {
        var a = Gaesteregeln.Standard().Anreise;
        Assert.Equal(1.5, a.Turmgaeste(4));
        Assert.Equal(4, a.Turmgaeste(5));
        Assert.Equal(6.5, a.Turmgaeste(6));
        Assert.Equal(14, a.Turmgaeste(9));
        Assert.Equal(16.5, a.Turmgaeste(10));
        Assert.Equal(91.5, a.Turmgaeste(40)); // Paket Hochbau (R45-1): Deckel 120 statt 15
        Assert.Equal(120, a.Turmgaeste(60));
    }

    [Fact]
    public void Hoeheres_Haus_bekommt_im_Schnitt_mehr_Ankuenfte()
    {
        var anreise = new Anreise(Gaesteregeln.Standard());
        double Schnitt(int stockwerk) => Enumerable.Range(1, 400)
            .Average(t => anreise.Plan(7, t, Jahreszeit.Fruehling, 3, 0, 0, null, stockwerk).Count);
        double flach = Schnitt(1), hoch = Schnitt(6);
        Assert.InRange(hoch - flach, 6.0, 7.0); // N-3: im 6. Stock +6,5 Zufallsgäste am Tag (Bewertung 3 = Faktor 1)
    }

    [Fact]
    public void Hoechstes_Stockwerk_zaehlt_nur_fertige_Raeume()
    {
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, Stock09());
        Assert.Equal(1, w.Gaeste.HoechstesStockwerk);
    }

    [Fact]
    public void Hausmeister_raet_zu_Parkplatz_wenn_viele_Zimmer_leer_stehen()
    {
        var tipp = new Tippgeber("Erwin", new[] { new Tipp("mehrgaeste", "…") });
        var json = JsonNode.Parse(Stock09())!;
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json.ToJsonString());
        Assert.Null(tipp.Naechster(w)); // nur 7 Zimmer
        foreach (var b in json["gaeste"]!["belegung"]!.AsArray().TakeLast(3))
        {
            b!["zimmer"] = 10;
            b["belegt"] = 4;
        }
        w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json.ToJsonString());
        Assert.Equal("mehrgaeste", tipp.Naechster(w)?.Id);
    }
}
