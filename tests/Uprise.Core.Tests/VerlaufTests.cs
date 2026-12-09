using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class VerlaufTests
{
    [Fact]
    public void Rueckgaengig_und_Wiederholen_stellen_genau_wieder_her()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        var a = v.Setzen(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3), out _)!;
        v.Setzen(BauteilArt.Stuetze, "holz", M(5, 0), M(5, 3), out _);
        var b = v.Setzen(BauteilArt.Traeger, "stahl", M(0, 3), M(5, 3), out _)!;
        var vorher = Spielstand.Speichern(bw);

        // Abriss der tragenden Stuetze: der Traeger stuerzt mit ein, alles ist ein Schritt (Bauplan 0.3, A3).
        Assert.True(v.Loeschen(a.Id, out _));
        Assert.Equal(1, bw.Anzahl);
        Assert.Single(bw.Grundstueck.Truemmer);
        Assert.Equal(b.Id, Assert.Single(v.LetzterEinsturz.Teile).Id);
        Assert.True(v.Zurueck());
        Assert.Equal(vorher, Spielstand.Speichern(bw));
        Assert.Empty(bw.Grundstueck.Truemmer);
        Assert.True(v.Vor());
        Assert.Equal(1, bw.Anzahl);
        Assert.Single(bw.Grundstueck.Truemmer);
        Assert.True(v.Zurueck());
        Assert.Equal(vorher, Spielstand.Speichern(bw));

        Assert.True(v.Loeschen(b.Id, out _));
        Assert.Equal(2, bw.Anzahl);
        Assert.True(v.Zurueck());
        Assert.Equal(vorher, Spielstand.Speichern(bw));

        Assert.True(v.Zurueck()); // Traeger weg
        Assert.Null(bw.Finde(b.Id));
        Assert.True(v.Vor());
        Assert.Equal(b, bw.Finde(b.Id));
        Assert.Equal(vorher, Spielstand.Speichern(bw));
    }

    [Fact]
    public void Neuer_Schritt_loescht_Wiederholen()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        v.Setzen(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3), out _);
        v.Zurueck();
        Assert.True(v.KannVor);
        v.Setzen(BauteilArt.Stuetze, "holz", M(2, 0), M(2, 3), out _);
        Assert.False(v.KannVor);
    }

    [Fact]
    public void Fehlgeschlagenes_Setzen_wird_nicht_gemerkt()
    {
        var bw = NeuesBauwerk();
        var v = new Verlauf(bw);
        Assert.Null(v.Setzen(BauteilArt.Wand, "stahl", M(0, 0), M(0, 3), out _));
        Assert.False(v.KannZurueck);
    }
}
