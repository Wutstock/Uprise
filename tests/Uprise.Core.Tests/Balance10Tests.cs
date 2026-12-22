using Uprise.Core.Welt;
using Xunit;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Paket Welt und Untergrund, Teil I, Prüffall 113: Balance auf 6 Karten. Die drei Spieljahre mit Turm laufen schon in Prüffall 105
/// (jetzt mit dem neuen Boden je Spiel). Hier misst Leyla, was der Untergrund je Karte ändert: Wie teuer ist der Aushub, wie tief liegen
/// Fels und Grundwasser, und was bringen Funde, wenn man den ganzen Keller bis −5 ausgräbt? Bericht docs/Leyla_Inhalt/Balance_Welt_und_Untergrund.md.
/// </summary>
public class Balance10Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance10Tests(ITestOutputHelper aus) => _aus = aus;

    private sealed record Messung(int Startzahl, double AushubEuro, double AushubFlachEuro, double BauEuro, double FundEuro, int Funde, int Raeume, double? Grundwasser, int MoorMeter);

    /// <summary>Gräbt überall, wo es geht (unter dem Haus), Abstellräume (3 m) von −1 bis −5 und zählt Baupreis, Aushub und Fundwert.</summary>
    private static Messung Graben(int startzahl)
    {
        var w = SpielsimulationTests.Motel(startzahl);
        w.Raumplan.Erforscht = _ => true;
        var boden = w.Bauwerk.Grundstueck.Boden;
        double bau = 0, aushub = 0, flach = 0;
        int raeume = 0;
        for (int stock = -1; stock >= -5; stock--)
            for (int x = 1; x + 3 <= boden.BreiteMeter - 1; x += 3)
            {
                var angebot = w.Raumbau.Anbieten("abstellraum", x, x + 3, stock);
                if (!angebot.Moeglich) continue;
                double a = w.Raumbau.Aushub(x, x + 3, stock);
                if (w.Raumplan.Einrichten("abstellraum", x, x + 3, stock, out _) is null) continue;
                bau += angebot.GesamtEuro;
                aushub += a;
                if (stock >= -2) flach += a;
                raeume++;
            }
        var funde = w.Funde.Offen;
        int moor = Enumerable.Range(0, boden.BreiteMeter).Count(m => boden.SchichtenBei(m + 0.5).Any(s => s.ArtId == "moor"));
        // Blindgänger (Fundliste Nr. 10) ziehen ihren Räumdienst vom Fundwert ab.
        double raeumdienst = w.Kasse.Buchungen.Where(b => b.Text.StartsWith("Kampfmittel")).Sum(b => b.Betrag);
        return new Messung(startzahl, aushub, flach, bau, funde.Sum(f => w.Funde.Art(f).WertEuro) + raeumdienst, funde.Count, raeume, boden.GrundwasserTiefeM, moor);
    }

    [Fact]
    public void Prueffall113_Untergrund_je_Karte_verschieden_Funde_hoechstens_10_Prozent()
    {
        var m = Enumerable.Range(1, 6).Select(Graben).ToList();
        foreach (var x in m)
            _aus.WriteLine($"Start {x.Startzahl}: {x.Raeume} Kellerräume, Bau {x.BauEuro:0} € (davon Aushub {x.AushubEuro:0} €, in −1/−2 {x.AushubFlachEuro:0} €), Funde {x.Funde} = {x.FundEuro:0} € " +
                $"({x.FundEuro / x.BauEuro * 100:0.0} %), Grundwasser ab {x.Grundwasser:0} m, Moor auf {x.MoorMeter} m");

        // Jede Karte lässt einen Keller zu, keine ist unspielbar.
        Assert.All(m, x => Assert.True(x.Raeume > 0, $"Start {x.Startzahl}: kein Keller möglich"));
        // Karten fühlen sich verschieden an: Der Aushub der ersten beiden Kellergeschosse streut spürbar (teuerste Karte mindestens
        // 15 % über der billigsten). Tiefer liegt überall Fels, dort gleicht der Felsbohrer die Karten an.
        double je = m.Max(x => x.AushubFlachEuro) / m.Min(x => x.AushubFlachEuro);
        _aus.WriteLine($"Aushub −1/−2: teuerste / billigste Karte = {je:0.00}");
        Assert.True(je >= 1.15, $"Aushub streut nur {je:0.00}");
        // Funde sind ein Bonus, kein Geschäftsmodell: im Schnitt höchstens 10 % des Bau-Geldes.
        double anteil = m.Sum(x => x.FundEuro) / m.Sum(x => x.BauEuro);
        _aus.WriteLine($"Funde im Schnitt {anteil * 100:0.0} % des Bau-Geldes");
        Assert.True(anteil <= 0.10, $"Funde bringen {anteil * 100:0.0} %");
    }
}
