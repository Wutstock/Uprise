using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.9 Teil D (Norman R24-2 + Auflage 17.12.2026): Aussicht macht obere Zimmer teurer und beliebter (Prüffälle 103, 103b).</summary>
public class AussichtTests
{
    private static (Spielwelt Welt, Raum Unten, Raum Oben) Haus()
    {
        var w = SpielsimulationTests.Motel(1);
        var plan = w.Raumplan;
        foreach (var r in plan.Raeume.ToList()) plan.Entfernen(r.Id);
        var unten = new Raum(1, "zimmer_einfach", 0, 3, 1);
        var oben = new Raum(2, "zimmer_einfach", 0, 3, 3);
        plan.Einsetzen(unten);
        plan.Einsetzen(oben);
        return (w, unten, oben);
    }

    [Fact]
    public void Aussicht_ab_dem_2_Stock_1_Euro_je_Stockwerk_hoechstens_5()
    {
        var a = new Aussicht();
        Assert.Equal(new[] { 0.0, 0, 1, 2, 3, 4, 5, 5, 5 }, Enumerable.Range(0, 9).Select(a.Euro).ToArray());
        Assert.Equal(new[] { 0.0, 0, 3, 6, 9, 12, 15, 15 }, Enumerable.Range(0, 8).Select(a.Komfort).ToArray());
        Assert.Equal(0, a.Euro(new Raum(9, "imbiss", 0, 4, 4)));
        Assert.Equal(2, Gaesteregeln.Standard().Aussicht.Euro(3));
    }

    [Fact]
    public void Prueffall103_gleiches_Zimmer_im_3_Stock_bringt_2_Euro_mehr_als_im_1()
    {
        var (w, unten, oben) = Haus();
        Assert.Equal(2, w.Gaeste.Markt.Preis(oben, false) - w.Gaeste.Markt.Preis(unten, false), 6);
    }

    [Fact]
    public void Prueffall103b_Gast_nimmt_das_obere_Zimmer_zuerst_und_es_ist_nicht_unbequemer()
    {
        var (w, unten, oben) = Haus();
        var markt = w.Gaeste.Markt;
        foreach (var klasse in w.Gaeste.Regeln.Klassen)
            foreach (double zahlung in new[] { 0.8, 1.0, 1.3 })
            {
                Zimmerangebot Angebot(Raum r) => new(r, markt.Preis(r, false), markt.Bereitschaft(r, klasse, zahlung), false);
                var a = new[] { Angebot(unten), Angebot(oben) };
                Assert.Equal(oben.Id, Zimmermarkt.Wunsch(a)!.Raum.Id);
                // Bereitschaft steigt mindestens so stark wie der Preis: das Verhältnis wird nicht schlechter.
                Assert.True(a[1].Verhaeltnis >= a[0].Verhaeltnis - 1e-9);
            }
        double Komfort(Raum r) => w.Gaeste.Beduerfnisse(r, null).First(b => b.Id == "komfort").Wert;
        Assert.True(Komfort(oben) >= Komfort(unten) + 5, $"oben {Komfort(oben)}, unten {Komfort(unten)}");
    }
}
