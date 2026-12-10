using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Zweiter Spieltest 0.5 (Norman 10.12.2026 abends, T-83 bis T-100).</summary>
public class Spieltest05bTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void T95_Hochrechnung_ohne_Gaeste_sind_die_Tageskosten_mit_Gaesten_mehr()
    {
        var w = Motel();
        Assert.Empty(w.Gaeste.Gaeste);
        Assert.Equal(-w.Betriebskosten.Tageskosten(), w.Hochrechnung(), 6);
        // Einen Tag laufen lassen: wer eincheckt, zählt sofort mit seinem Preis je Nacht.
        for (int h = 0; h < 7 * 24 && w.Gaeste.Gaeste.Count == 0; h++) w.Zeit.Voranschreiten(1);
        Assert.NotEmpty(w.Gaeste.Gaeste);
        Assert.True(w.Hochrechnung() > -w.Betriebskosten.Tageskosten());
    }

    [Fact]
    public void T98_Eine_Kraft_hat_die_Rezeption_nachts_zu_und_der_Grund_nennt_die_Zeiten()
    {
        var w = Motel();
        Assert.Equal(1, w.Gaeste.Rezeptionskraefte);
        Assert.False(w.Gaeste.RezeptionOffen(23));
        Assert.True(w.Gaeste.RezeptionOffen(12));
        w.Zeit.Voranschreiten((23 * 60 - w.Kalender.Spielminuten % Kalender.MinutenJeTag + Kalender.MinutenJeTag) % Kalender.MinutenJeTag / 60 + 0.1);
        Assert.False(w.Gaeste.RezeptionJetztOffen); // 23 Uhr
        Assert.Contains("6–22 Uhr", w.Gaeste.RezeptionZuGrund);
        Assert.Contains("6–22 Uhr", w.Gaeste.RezeptionNachtsSchild);
    }

    [Fact]
    public void T88_Installationswand_rastet_direkt_neben_eine_Wand()
    {
        var w = Motel();
        int links = w.Start.MotelLinksM;
        // Maus 0,4 m links neben der Außenwand: landet 0,5 m daneben, nicht auf der Wand.
        var fang = Fangen.Start(w.Bauwerk, BauteilArt.Installationswand, links - 0.4, 0, 1);
        Assert.Equal(links * Punkt.ViertelJeMeter - 2, fang.Punkt.X);
    }
}
