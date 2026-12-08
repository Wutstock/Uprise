using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class VerbindungTests
{
    [Fact]
    public void Traeger_ohne_Stuetze_haengt()
    {
        var bw = NeuesBauwerk();
        var t = bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3));
        Assert.Contains(t.Id, Verbindungspruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Traeger_auf_zwei_Stuetzen_steht()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(4, 0), M(4, 3));
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3));
        Assert.Empty(Verbindungspruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Stuetze_loeschen_laesst_Traeger_haengen()
    {
        var bw = NeuesBauwerk();
        var s = bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        var t = bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3));
        bw.Entfernen(s.Id);
        Assert.Contains(t.Id, Verbindungspruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Kette_bis_zum_Boden_und_Kreuzung_zaehlen()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(2, 0), M(2, 6));
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 3), M(4, 3));          // kreuzt die Stuetze
        bw.Setze(BauteilArt.Stuetze, "holz", M(4, 3), M(4, 6));           // steht auf dem Traeger
        bw.Setze(BauteilArt.Decke, "holz", M(4, 6), M(8, 6));             // haengt an der oberen Stuetze
        var frei = bw.Setze(BauteilArt.Stuetze, "holz", M(10, 3), M(10, 6));
        Assert.Equal(new[] { frei.Id }, Verbindungspruefung.HaengendeBauteile(bw.Bauteile));
    }

    [Fact]
    public void Decke_auf_dem_Boden_steht()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Decke, "holz", M(0, 0), M(6, 0));
        Assert.Empty(Verbindungspruefung.HaengendeBauteile(bw.Bauteile));
    }
}
