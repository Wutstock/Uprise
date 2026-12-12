using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.6, Prueffall 69 (Teil F, Leyla): der ordentliche Spieler aus Fall 60 spielt das erste Jahr mit Betrieb und
/// Komfort (Sauberkeit, Muell, Stimmung, Laerm, Waerme, Fenster, Ruf). Vergleich: dieselbe Spielweise mit abgeschalteten
/// 0.6-Wirkungen auf Gaeste („wie 0.5“).
/// </summary>
public class Balance06Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance06Tests(ITestOutputHelper aus) => _aus = aus;

    /// <summary>Schaltet alle 0.6-Wirkungen auf Gaeste und Personal ab (Vergleichslauf wie in 0.5).</summary>
    private static void WieNull5(Spielwelt w)
    {
        w.Gaeste.Ruhe = _ => null;
        w.Gaeste.Gesundheit = _ => null;
        w.Gaeste.Komfortabzug = _ => 0;
        w.Gaeste.Zufriedenheitsabzug = _ => 0;
        w.Gaeste.Arbeitsfaktor = _ => 1;
        w.Gaeste.RufWirkt = false;
    }

    private (Spielwelt W, List<Messtag> Tage, double Sauber) Spielen(int startzahl, bool mit06)
    {
        var w = SpielsimulationTests.Motel(startzahl);
        if (!mit06) WieNull5(w);
        var v = new Balance05Tests.Versorger(w);
        var sauber = new List<double>();
        var tage = SpielsimulationTests.ErstesJahrSpielen(w, (_, welt) =>
        {
            var zimmer = welt.Raumplan.Raeume.Where(r => r.Benutzbar && welt.Sauberkeit.Betroffen(r)).ToList();
            if (zimmer.Count > 0) sauber.Add(zimmer.Average(r => welt.Sauberkeit.Wert(r.Id)));
        }, dritteKraft: false, vorTag: (tag, _) => v.Tag(tag), bauenErlaubt: v.BauenErlaubt);
        return (w, tage, sauber.Average());
    }

    [Fact]
    public void Fall69_Jahrestest_Betrieb_und_Komfort()
    {
        for (int startzahl = 1; startzahl <= 6; startzahl++)
        {
            var (w, tage, sauber) = Spielen(startzahl, mit06: true);
            var (_, alt, _) = Spielen(startzahl, mit06: false);
            double ruf = tage.Average(t => t.Ruf), rufAlt = alt.Average(t => t.Ruf);
            _aus.WriteLine($"Start {startzahl}: Zimmer {tage[^1].Zimmer}, Kasse {w.Kasse.Kontostand:0} €, Sauberkeit Ø {sauber:P0}, " +
                $"Ruf Ø {ruf:0.00} (wie 0.5: {rufAlt:0.00}), Belegt Ø {tage.Average(t => t.Belegt):0.0} (wie 0.5: {alt.Average(t => t.Belegt):0.0}), " +
                $"Personal {w.Personal.Anzahl("hausmeister")} HM, {w.Personal.Anzahl("reinigung")} Rein.");
            Assert.False(w.Pleite.Pleite);
            Assert.True(w.Kasse.Kontostand > 0, $"Start {startzahl}: Kasse {w.Kasse.Kontostand:0} €");
            // R17-1 (Norman 12.12.2026): schnellere Forschung → Mauerwerk früher, Räume teurer; Startzahl 1 kommt auf 7 Zimmer.
            Assert.True(tage[^1].Zimmer >= 7, $"Start {startzahl}: nur {tage[^1].Zimmer} Zimmer");
            Assert.True(sauber > 0.70, $"Start {startzahl}: Sauberkeit Ø {sauber:P0}");
            Assert.True(ruf >= rufAlt - 0.05, $"Start {startzahl}: Ruf Ø {ruf:0.00} schlechter als wie 0.5 ({rufAlt:0.00})");
        }
    }
}
