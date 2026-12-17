using Uprise.Core.Wege;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.9 Teil A/B (Norman R24-1, 17.12.2026): Aufzug im Wegenetz, Strom, Forschung, Preis (Prüffälle 99, 101).</summary>
public class AufzugTests
{
    private static Raum R(int id, string art, int von, int bis, int stock, bool imBau = false) => new(id, art, von, bis, stock, ImBau: imBau);

    private static Wegenetz Netz(Func<Raum, bool>? faehrt, params Raum[] raeume) =>
        new(raeume, _ => true, r => r.ArtId == "treppe" && !r.ImBau, 6, r => r.ArtId == "aufzug" && !r.ImBau && (faehrt?.Invoke(r) ?? true), 4, 1);

    /// <summary>Haus mit Treppen bei 0–2 m und Aufzug bei 10–11 m über 4 Stockwerke, oben je ein Flur 0–12 m.</summary>
    private static Raum[] Haus(bool mitAufzug)
    {
        var liste = new List<Raum>();
        int id = 1;
        for (int k = 0; k < 4; k++)
        {
            if (k < 3) liste.Add(R(id++, "treppe", 0, 2, k));
            if (k > 0) liste.Add(R(id++, "flur", k == 3 ? 0 : 2, 10, k));
            if (mitAufzug) liste.Add(R(id++, "aufzug", 10, 11, k));
            else if (k > 0) liste.Add(R(id++, "flur", 10, 11, k));
            if (k > 0) liste.Add(R(id++, "zimmer_einfach", 11, 14, k));
        }
        return liste.ToArray();
    }

    [Fact]
    public void Fall99_Aufzug_ueber_drei_Stockwerke_ist_kuerzer_als_die_Treppe()
    {
        var ohne = Netz(null, Haus(mitAufzug: false));
        var mit = Netz(null, Haus(mitAufzug: true));
        Wegenetz.Ort strasse = new(0, 10.5), zimmer = new(3, 12.5);
        double treppe = ohne.Wegmeter(strasse, zimmer)!.Value;
        double aufzug = mit.Wegmeter(strasse, zimmer)!.Value;
        Assert.Equal(9.5 + 3 * 6 + 11.5, treppe, 6);  // zur Treppe (x = 1), 3 × 6, oben zurück
        Assert.Equal(4 + 3 * 1 + 2, aufzug, 6);          // warten, 3 Stockwerke fahren, 2 m zur Zimmermitte
        Assert.Single(mit.Aufzuege);
        Assert.Equal((0, 3), (mit.Aufzuege[0].VonStockwerk, mit.Aufzuege[0].BisStockwerk));
        Assert.True(mit.ImAufzug(new(0, 10.5), new(3, 10.5)));
    }

    [Fact]
    public void Aufzug_allein_macht_obere_Stockwerke_erreichbar()
    {
        var netz = Netz(null, R(1, "aufzug", 5, 6, 0), R(2, "aufzug", 5, 6, 1), R(3, "zimmer_einfach", 6, 9, 1));
        Assert.True(netz.Erreichbar(1, 6, 9));
        // Ein Aufzugstück allein (ohne zweites Stockwerk) fährt nirgendwohin.
        Assert.False(Netz(null, R(1, "aufzug", 5, 6, 0), R(3, "zimmer_einfach", 6, 9, 1)).Erreichbar(1, 6, 9));
    }

    [Fact]
    public void Fall101_Aufzug_ohne_Strom_faehrt_nicht_Gaeste_nehmen_die_Treppe()
    {
        var netz = Netz(_ => false, Haus(mitAufzug: true));
        Assert.Empty(netz.Aufzuege);
        Assert.Equal(9.5 + 3 * 6 + 11.5, netz.Wegmeter(new(0, 10.5), new(3, 12.5))!.Value, 6);
    }

    [Fact]
    public void Aufzug_braucht_Forschung_und_kostet_am_Schachtfuss_den_Antrieb()
    {
        var w = SpielsimulationTests.Motel(1);
        var plan = w.Raumplan;
        int x = plan.Raeume.Max(r => r.BisM) + 1; // freie Stelle rechts neben dem Haus
        var p = plan.Pruefe("aufzug", x, x + 1, 0);
        Assert.False(p.Erlaubt);
        Assert.Contains("Aufzug 1", p.Grund);
        plan.Erforscht = _ => true;
        Assert.Null(plan.Pruefe("aufzug", x, x + 1, 0, deckePruefen: false).Grund);
        var k = plan.Katalog;
        Assert.Equal(k.Aufzug.GrundEuro, plan.Schachtfuss("aufzug", x, x + 1, 0));
        Assert.NotNull(plan.Einrichten("aufzug", x, x + 1, 0, out _, imBau: true));
        Assert.Equal(0, plan.Schachtfuss("aufzug", x, x + 1, 1)); // darüber: nur das Schachtstück
        Assert.Equal(0, plan.Schachtfuss("zimmer_einfach", x, x + 3, 1));
    }
}
