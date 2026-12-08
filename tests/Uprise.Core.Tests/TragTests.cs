using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Auflager-Regel: nichts darf in der Luft haengen (Norman 08.12.2026).</summary>
public class TragTests
{
    private static Bauwerk ZweiStuetzen(double abstand = 6, double hoehe = 3)
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, hoehe));
        bw.Setze(BauteilArt.Stuetze, "holz", M(abstand, 0), M(abstand, hoehe));
        return bw;
    }

    [Fact]
    public void Traeger_ohne_Stuetze_wird_abgelehnt()
    {
        var bw = NeuesBauwerk();
        Assert.Null(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3), out var grund));
        Assert.Contains("Hängt in der Luft", grund);
    }

    [Fact]
    public void Traeger_auf_nur_einer_Stuetze_wird_abgelehnt()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        Assert.Null(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3), out var grund));
        Assert.Contains("nur auf einer", grund);
    }

    [Fact]
    public void Traeger_auf_zwei_Stuetzen_steht()
    {
        var bw = ZweiStuetzen();
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(6, 3));
        Assert.Empty(Tragpruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Durchlaufende_Stuetzen_tragen_einen_Riegel()
    {
        var bw = ZweiStuetzen(hoehe: 6);
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 3), M(6, 3), out _));
    }

    [Fact]
    public void Kragarm_bis_1m_erlaubt_darueber_nicht()
    {
        var bw = ZweiStuetzen();
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Decke, "holz", M(-0, 3), M(7, 3), out _));
        var bw2 = ZweiStuetzen();
        Assert.Null(bw2.Hinzufuegen(BauteilArt.Decke, "holz", M(0, 3), M(7.25, 3), out var grund));
        Assert.Contains("hinaus", grund);
    }

    [Fact]
    public void Stuetze_braucht_unten_Boden_oder_Traeger()
    {
        var bw = ZweiStuetzen();
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(6, 3));
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(3, 3), M(3, 6), out _));   // steht auf dem Traeger
        Assert.Null(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(4, 3.5), M(4, 6), out var grund)); // unten nichts
        Assert.Contains("unten", grund);
    }

    [Fact]
    public void Kreuzen_allein_traegt_nicht()
    {
        // Wie auf Normans Bild: eine Stuetze, die unten auf nichts steht, aber Traeger kreuzt.
        var bw = ZweiStuetzen(abstand: 12, hoehe: 9);
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 4), M(12, 4));
        bw.Einsetzen(new Bauteil(99, BauteilArt.Stuetze, "stahl", M(5, 3.5), M(5, 6.5))); // wie aus altem Spielstand
        Assert.Contains(99, Tragpruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Stuetze_auf_dem_Traeger_traegt_den_Traeger_nicht()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Einsetzen(new Bauteil(50, BauteilArt.Traeger, "holz", M(0, 3), M(4, 3)));
        bw.Einsetzen(new Bauteil(51, BauteilArt.Stuetze, "holz", M(4, 3), M(4, 6)));
        var haengend = Tragpruefung.HaengendeBauteile(bw.Bauteile);
        Assert.Contains(50, haengend);
        Assert.Contains(51, haengend);
    }

    [Fact]
    public void Decke_auf_dem_Boden_steht()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Decke, "holz", M(0, 0), M(6, 0));
        Assert.Empty(Tragpruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Abriss_einer_tragenden_Stuetze_wird_verweigert()
    {
        var bw = ZweiStuetzen();
        var t = bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(6, 3));
        var oben = bw.Setze(BauteilArt.Stuetze, "holz", M(3, 3), M(3, 6));
        var pruefung = bw.PruefeAbriss(1);
        Assert.False(pruefung.Erlaubt);
        Assert.Contains($"Träger Nr. {t.Id}", pruefung.Grund);
        Assert.Contains($"Stütze Nr. {oben.Id}", pruefung.Grund);
        Assert.True(bw.PruefeAbriss(oben.Id).Erlaubt);
    }

    [Fact]
    public void Abriss_ist_erlaubt_wenn_noch_genug_Auflager_bleiben()
    {
        var bw = ZweiStuetzen();
        var mitte = bw.Setze(BauteilArt.Stuetze, "holz", M(3, 0), M(3, 3));
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(6, 3));
        Assert.True(bw.PruefeAbriss(mitte.Id).Erlaubt);
    }
}
