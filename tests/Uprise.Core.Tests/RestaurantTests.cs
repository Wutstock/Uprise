using Uprise.Core.Belegschaft;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.9 Teil C (Norman R24-1, 17.12.2026): Restaurant mit Küchenpersonal, Vorrang vor dem Imbiss, mehr Soziales (Prüffall 102).</summary>
public class RestaurantTests
{
    private static Spielwelt LeeresMotel()
    {
        var w = SpielsimulationTests.Motel(1);
        foreach (var r in w.Raumplan.Raeume.ToList()) w.Raumplan.Entfernen(r.Id);
        return w;
    }

    [Fact]
    public void Restaurant_braucht_die_Forschung_Gastronomie()
    {
        var w = SpielsimulationTests.Motel(1);
        int x = w.Raumplan.Raeume.Max(r => r.BisM) + 1;
        var p = w.Raumplan.Pruefe("restaurant", x, x + 6, 0);
        Assert.False(p.Erlaubt);
        Assert.Contains("Gastronomie", p.Grund);
    }

    [Fact]
    public void Restaurant_oeffnet_erst_mit_zwei_Koechen_und_hat_Vorrang_vor_dem_Imbiss()
    {
        var w = LeeresMotel();
        var plan = w.Raumplan;
        var imbiss = new Raum(1, "imbiss", 0, 4, 0);
        var restaurant = new Raum(2, "restaurant", 20, 26, 0);
        var zimmer = new Raum(3, "zimmer_einfach", 6, 9, 0); // 3,5 m zum Imbiss, 15,5 m zum Restaurant
        foreach (var r in new[] { imbiss, restaurant, zimmer }) plan.Einsetzen(r);
        int koeche = 1;
        var reichweite = new Imbissreichweite(plan, w.Gaeste.Naehe, _ => true, () => 1, () => koeche);
        Assert.Equal(imbiss.Id, reichweite.Fuer(zimmer)?.Id);       // ein Koch reicht nicht
        koeche = 2;
        Assert.Equal(restaurant.Id, reichweite.Fuer(zimmer)?.Id);   // offen: Gäste essen lieber dort, auch wenn es weiter ist
        Assert.Equal(40, w.Gaeste.Naehe.Reichweite(restaurant), 6);                    // 6 m = Grundbreite
        Assert.Equal(40 + 2 * 4, w.Gaeste.Naehe.Reichweite(restaurant with { BisM = 28 }), 6); // 8 m
        Assert.True(Imbissreichweite.IstEssen("restaurant"));
    }

    [Fact]
    public void Prueffall102_Restaurant_traegt_sich_spaeter_als_der_Imbiss_bringt_aber_mehr_Ruf()
    {
        var g = Gaesteregeln.Standard();
        var p = Personalregeln.Standard();
        double lohnKoch = p.Rollen.First(r => r.Id == "koch").Grundlohn;
        double lohnImbiss = p.Rollen.First(r => r.Id == "imbiss").Grundlohn;
        double gewinnR = g.Restaurant.Umsatz - g.Restaurant.Wareneinsatz;
        double gewinnI = g.Imbiss.Umsatz - g.Imbiss.Wareneinsatz;
        Assert.Equal(16, gewinnR, 6);
        // Gewinnschwelle in Essensgästen je Tag, umgerechnet auf belegte Zimmer über den Anteil der Esser.
        double zimmerR = g.Restaurant.KraefteJeRaum * lohnKoch / gewinnR / g.Restaurant.Anteil;
        double zimmerI = lohnImbiss / gewinnI / g.Imbiss.Anteil;
        // Balance 0.8: Imbiss trägt sich ab ≈6 Zimmern → Restaurant entsprechend ab ≈8–10 Zimmern.
        double faktor = zimmerR / zimmerI;
        Assert.InRange(6 * faktor, 7.5, 11);
        Assert.True(g.Soziales.MitRestaurant > g.Soziales.MitImbiss);
    }
}
