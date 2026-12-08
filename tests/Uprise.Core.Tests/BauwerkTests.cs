using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class BauwerkTests
{
    [Fact]
    public void Setzen_ordnet_Start_und_Ende_und_vergibt_IDs()
    {
        var bw = NeuesBauwerk();
        var a = bw.Setze(BauteilArt.Stuetze, "holz", M(2, 3), M(2, 0));
        bw.Setze(BauteilArt.Stuetze, "holz", M(5, 0), M(5, 3));
        var b = bw.Setze(BauteilArt.Traeger, "holz", M(5, 3), M(2, 3));
        Assert.Equal(1, a.Id);
        Assert.Equal(3, b.Id);
        Assert.Equal(M(2, 0), a.Start);
        Assert.Equal(M(2, 3), b.Start);
        Assert.Equal(3, b.LaengeMeter);
    }

    [Fact]
    public void Ueberlappung_ist_verboten_Beruehren_erlaubt()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 0), M(4, 0));
        Assert.Null(bw.Hinzufuegen(BauteilArt.Decke, "holz", M(3, 0), M(6, 0), out var grund));
        Assert.Contains("Überlappt", grund);
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(4, 0), M(6, 0), out _));
    }

    [Fact]
    public void Kreuzen_ist_erlaubt()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(2, 0), M(2, 6));
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 3), M(3, 3), out var grund));
        Assert.Null(grund);
    }

    [Fact]
    public void Stuetze_und_Wand_auf_derselben_Linie_ueberlappen()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Wand, "holz", M(2, 0), M(2, 3));
        Assert.Null(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(2, 1), M(2, 2), out _));
    }

    [Fact]
    public void Verbotenes_Material_wird_abgelehnt()
    {
        var bw = NeuesBauwerk();
        Assert.Null(bw.Hinzufuegen(BauteilArt.Traeger, "mauerwerk", M(0, 3), M(3, 3), out var grund));
        Assert.Contains("Druck", grund);
    }

    [Fact]
    public void Schraeg_oder_zu_kurz_wird_abgelehnt()
    {
        var bw = NeuesBauwerk();
        Assert.Null(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(0, 0), M(1, 3), out _));
        Assert.Null(bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 3), M(0, 3), out _));
    }

    [Fact]
    public void Wand_muss_auf_1m_Raster_liegen()
    {
        var bw = NeuesBauwerk();
        Assert.Null(bw.Hinzufuegen(BauteilArt.Wand, "holz", M(0.25, 0), M(0.25, 3), out _));
    }

    [Fact]
    public void Loeschen_und_IDs_werden_nicht_wiederverwendet()
    {
        var bw = NeuesBauwerk();
        var a = bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        Assert.True(bw.Entfernen(a.Id));
        var b = bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        Assert.Equal(2, b.Id);
    }

    [Fact]
    public void Auswahl_findet_naechstes_Bauteil()
    {
        var bw = NeuesBauwerk();
        var s = bw.Setze(BauteilArt.Stuetze, "holz", M(2, 0), M(2, 3));
        Assert.Equal(s, bw.AmPunkt(2.2, 1.5, 0.3));
        Assert.Null(bw.AmPunkt(3, 1.5, 0.3));
    }
}
