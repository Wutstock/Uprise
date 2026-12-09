using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>UI-Konzept 3.3 „Stützen ziehen · + Stütze“, Bauplan 0.4 Abschnitt 7.3 Punkt 3.</summary>
public class StuetzenplanTests
{
    private static Raumbau Bau()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt.Raumbau;
    }

    [Fact]
    public void Standard_hat_Stuetzen_an_beiden_Ecken()
    {
        var p = Stuetzenplan.Standard(20, 26);
        Assert.Equal(new[] { 20, 26 }, p.Positionen);
        Assert.True(p.IstStandard);
        Assert.Null(p.Grund);
    }

    [Fact]
    public void Dazu_setzt_in_die_groesste_Luecke_und_geht_nicht_unter_2_m()
    {
        var p = Stuetzenplan.Standard(20, 26).Dazu()!;
        Assert.Equal(new[] { 20, 23, 26 }, p.Positionen);
        Assert.Null(Stuetzenplan.Standard(20, 21).Dazu());
    }

    [Fact]
    public void Verschieben_bleibt_im_Raum_und_nicht_auf_einer_anderen()
    {
        var p = Stuetzenplan.Standard(20, 26);
        Assert.Equal(new[] { 21, 26 }, p.Verschieben(0, 1)!.Positionen);
        Assert.Null(p.Verschieben(0, -1));
        Assert.Null(Stuetzenplan.Mit(20, 22, new[] { 20, 21, 22 }).Verschieben(0, 1));
    }

    [Fact]
    public void Entfernen_laesst_mindestens_zwei()
    {
        var p = Stuetzenplan.Standard(20, 26).Dazu()!;
        Assert.Equal(new[] { 20, 26 }, p.Entfernen(1)!.Positionen);
        Assert.Null(Stuetzenplan.Standard(20, 26).Entfernen(0));
        Assert.NotNull(Stuetzenplan.Mit(20, 26, new[] { 23 }).Grund);
    }

    [Fact]
    public void Mittelstuetze_kostet_mehr_und_baut_drei_Stuetzen()
    {
        var bau = Bau();
        var standard = bau.Anbieten("zimmer_einfach", 20, 26, 0);
        var mitte = bau.Anbieten("zimmer_einfach", 20, 26, 0, stuetzen: Stuetzenplan.Standard(20, 26).Dazu());
        Assert.True(mitte.Moeglich, mitte.Grund);
        Assert.Equal(3, mitte.NeueTeile.Count(t => t.Art == BauteilArt.Stuetze));
        Assert.Contains(mitte.NeueTeile, t => t.Art == BauteilArt.Stuetze && t.Start.XMeter == 23);
        Assert.True(mitte.TragwerkEuro > standard.TragwerkEuro);
        Assert.Equal(new[] { 20, 23, 26 }, mitte.Stuetzenplan.Positionen);
    }

    [Fact]
    public void Eingerueckte_Stuetze_macht_einen_Kragarm_den_die_Statik_rechnet()
    {
        var bau = Bau();
        var a = bau.Anbieten("zimmer_einfach", 20, 24, 0, stuetzen: Stuetzenplan.Standard(20, 24).Verschieben(1, -1));
        Assert.True(a.Moeglich, a.Grund);
        Assert.Contains(a.NeueTeile, t => t.Art == BauteilArt.Stuetze && t.Start.XMeter == 23);
        Assert.DoesNotContain(a.NeueTeile, t => t.Art == BauteilArt.Stuetze && t.Start.XMeter == 24);
        Assert.Contains(a.NeueTeile, t => t.Art == BauteilArt.Decke && t.Ende.XMeter == 24); // Decke ueber die ganze Breite
    }

    [Fact]
    public void Plan_fuer_einen_anderen_Rahmen_gilt_nicht()
    {
        var a = Bau().Anbieten("zimmer_einfach", 20, 24, 0, stuetzen: Stuetzenplan.Standard(10, 30).Dazu());
        Assert.True(a.Stuetzenplan.IstStandard);
    }
}
