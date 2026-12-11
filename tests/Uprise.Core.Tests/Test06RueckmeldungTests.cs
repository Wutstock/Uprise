using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Fehler aus Normans Test von Stufe 0.6 (11.12.2026): Einsturz bis ganz links, Geldansicht im Minus.</summary>
public class Test06RueckmeldungTests
{
    private static Bauteil Teil(int id, BauteilArt art, int x1, int y1, int x2, int y2) =>
        new(id, art, "holz", new Punkt(x1, y1), new Punkt(x2, y2));

    /// <summary>Holzdecke über drei Stützen (0, 4, 8 m); die rechte Stütze steht auf Moor und ist 1,5 cm eingesunken.</summary>
    private static IReadOnlyList<Bauteil> Rahmen() => new[]
    {
        Teil(1, BauteilArt.Stuetze, 0, 0, 0, 12), Teil(2, BauteilArt.Stuetze, 16, 0, 16, 12), Teil(3, BauteilArt.Stuetze, 32, 0, 32, 12),
        Teil(4, BauteilArt.Decke, 0, 12, 32, 12),
    };

    [Fact]
    public void T104_Eingesunkener_Fuss_wird_nicht_vom_Boden_nach_unten_gezogen()
    {
        var e = Statikrechnung.Berechne(Rahmen(), Array.Empty<Testlast>(), Materialkatalog.Standard(), x => x == 32 ? 0.015 : 0,
            pauschaleNutzlast: false);
        Assert.Null(e.Fehler);
        double kraft = e.Bodenkraefte.Where(k => k.Ort.X == 32 && k.Ort.Y == 0).Sum(k => k.KN);
        Assert.True(kraft > -0.1, $"Boden zieht mit {kraft:0.0} kN");
        var fest = Statikrechnung.Berechne(Rahmen(), Array.Empty<Testlast>(), Materialkatalog.Standard(), _ => 0, pauschaleNutzlast: false);
        // Ohne Zug am Fuss bleibt die Decke weit unter der Last, die die alte Rechnung (Fuss fest auf −1,5 cm) ergab.
        Assert.True(e.Fuer(4)!.Auslastung < 1, $"Decke {e.Fuer(4)!.Auslastung:P0}");
        Assert.True(e.Fuer(4)!.Auslastung >= fest.Fuer(4)!.Auslastung - 1e-6);
    }

    [Fact]
    public void T104_Fuss_unter_Last_sinkt_voll_mit()
    {
        // Mit Sandsäcken auf der rechten Hälfte drückt der Fuß weiter auf den Boden: dann zählt die ganze Setzung.
        var lasten = new[] { new Testlast(1, new Punkt(24, 12), 5) };
        var e = Statikrechnung.Berechne(Rahmen(), lasten, Materialkatalog.Standard(), x => x == 32 ? 0.002 : 0, pauschaleNutzlast: false);
        Assert.True(e.Bodenkraefte.Where(k => k.Ort.X == 32 && k.Ort.Y == 0).Sum(k => k.KN) > 1);
    }

    [Fact]
    public void T105_Eingestuerzter_Raum_drueckt_nicht_mehr_auf_Reste_der_Decke()
    {
        var w = SpielsimulationTests.Motel(3);
        // Motel-Decke reicht von 1 bis 15 m: ein Raum von 13 bis 17 m im ersten Stock hat nur halb Boden.
        var halb = new Raum(w.Raumplan.NaechsteId, "imbiss", 13, 17, 1, 0, Kaputt: true);
        w.Raumplan.Einsetzen(halb);
        Assert.True(w.Raumplan.Eingestuerzt(halb));
        Assert.Empty(w.Raumplan.LastenVon(halb));
        var ganz = new Raum(w.Raumplan.NaechsteId, "imbiss", 5, 9, 1, 0, Kaputt: true);
        w.Raumplan.Einsetzen(ganz);
        Assert.False(w.Raumplan.Eingestuerzt(ganz)); // kaputt, aber getragen: Möbel stehen noch, die Last zählt
        Assert.NotEmpty(w.Raumplan.LastenVon(ganz));
    }

    [Fact]
    public void T103_Geldansicht_heute_passt_zur_Kopfleiste()
    {
        var w = SpielsimulationTests.Motel(3);
        w.Zeit.Voranschreiten(20); // erste Gäste sind da
        var heute = Raumbilanz.Heute(w);
        // Summe über alle Räume = Hochrechnung der Kopfleiste ohne Posten, die zu keinem Raum gehören.
        double ohneRaum = w.Betriebskosten.Tageskosten() - w.Raumplan.Raeume.Sum(r => w.Betriebskosten.Raumkosten(r));
        var belegt = w.Gaeste.BelegteZimmer.Select(id => w.Raumplan.Finde(id)).OfType<Raum>().ToList();
        double nachtOhneRaum = w.Betriebskosten.Nachtkosten(belegt).Where(p => p.RaumId is null).Sum(p => p.Betrag);
        double imbiss = w.Gaeste.EinnahmenJeNachtJetzt() - w.Gaeste.Gaeste.Sum(g => g.PreisJeNacht);
        Assert.Equal(w.Hochrechnung(), heute.Values.Sum() - ohneRaum - nachtOhneRaum + imbiss, 6);
        foreach (var g in w.Gaeste.Gaeste) Assert.True(heute[g.ZimmerId] > 0, $"Zimmer {g.ZimmerId} mit Gast im Minus");
    }

    [Fact]
    public void T114_Zu_teuer_nennt_das_Wunschzimmer()
    {
        var w = SpielsimulationTests.Motel(3);
        var zimmer = w.Raumplan.Raeume.Where(r => w.Raumplan.Katalog[r.ArtId].IstZimmer).Take(2).ToList();
        var angebote = new[]
        {
            new Uprise.Core.Gaeste.Zimmerangebot(zimmer[0], 40, 30, false), // 75 % des Preises
            new Uprise.Core.Gaeste.Zimmerangebot(zimmer[1], 40, 36, false), // 90 %: das will er
        };
        Assert.Equal(zimmer[1].Id, Uprise.Core.Gaeste.Zimmermarkt.Wunsch(angebote)!.Raum.Id);
    }
}
