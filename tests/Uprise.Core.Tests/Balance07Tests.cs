using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.7, Prüffall 85 (Teil G, Leyla): der ordentliche Spieler aus Fall 60/69 spielt das erste Jahr mit Wegen, Nähe,
/// Schlangen und Tagesablauf. Vergleich: dieselbe Spielweise ohne Nähe-Bonus und Warteabzug („wie 0.6“).
/// </summary>
public class Balance07Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance07Tests(ITestOutputHelper aus) => _aus = aus;

    private static (Spielwelt W, List<Messtag> Tage, double WarteImbiss, int Aufgegeben, int LaengsteSchlange, int Bediente) Spielen(int startzahl, bool mit07,
        bool mitImbiss = false)
    {
        // Beim Messen der Imbiss-Schlange zählt nicht, ob der Hausanschluss für den Imbiss reicht (das prüft Fall 60).
        var w = mitImbiss ? SpielsimulationTests.Motel(startzahl).OhneVersorgungspflicht() : SpielsimulationTests.Motel(startzahl);
        w.Gaeste.LebenWirkt = mit07;
        var v = new Balance05Tests.Versorger(w);
        double warteSumme = 0;
        int bediente = 0, aufgegeben = 0, laengste = 0;
        var tage = SpielsimulationTests.ErstesJahrSpielen(w, (_, welt) =>
        {
            foreach (var b in welt.Gaeste.Gestern.Berichte)
            {
                aufgegeben += b.Aufgegeben;
                laengste = Math.Max(laengste, b.LaengsteSchlange);
                if (welt.Raumplan.Finde(b.RaumId)?.ArtId != "imbiss") continue;
                warteSumme += b.WarteSchnitt * b.Gaeste;
                bediente += b.Gaeste;
            }
        }, dritteKraft: false, vorTag: (tag, welt) =>
        {
            v.Tag(tag);
            if (mitImbiss && welt.Raumplan.Finde(ImbissId) is null && welt.Raumplan.Raeume.Any(r => r.Stockwerk == 0 && r.BisM == 29 && !r.ImBau)) ImbissDazu(welt);
        }, bauenErlaubt: v.BauenErlaubt);
        return (w, tage, bediente == 0 ? 0 : warteSumme / bediente, aufgegeben, laengste, bediente);
    }

    private const int ImbissId = 990;

    /// <summary>
    /// Der Spieler aus Fall 60 baut im ersten Jahr keinen Imbiss. Für die Wartezeit am Imbiss (Prüffall 85) stellt Leyla
    /// ihm einen 4-m-Imbiss im Erdgeschoss rechts ans Haus und stellt eine Kraft ein (geschenkt, nur zum Messen).
    /// </summary>
    private static void ImbissDazu(Spielwelt w)
    {
        // Sobald das Erdgeschoss bis 29 m steht (Bauliste 0.8/0.9, Treppe 27–29 m): rechts daneben, damit er dem Spieler nichts
        // zubaut und an der Leitung liegt.
        w.Raumplan.Einsetzen(new Raum(ImbissId, "imbiss", 29, 33, 0));
        w.Personal.BewerberDazu("imbiss", w.Kalender);
        if (w.Personal.Bewerber.FirstOrDefault(b => b.Rolle == "imbiss") is { } kraft) w.Personal.Einstellen(kraft.Id, out _);
    }

    [Fact]
    public void Fall85_Wartezeit_am_Imbiss_unter_15_Minuten()
    {
        for (int startzahl = 1; startzahl <= 6; startzahl++)
        {
            var (w, tage, warte, aufgegeben, laengste, bediente) = Spielen(startzahl, mit07: true, mitImbiss: true);
            _aus.WriteLine($"Start {startzahl} mit Imbiss: Zimmer {tage[^1].Zimmer}, Imbisskraft {w.Personal.Anzahl("imbiss")}, Essen {bediente}, Imbiss {(w.Raumplan.Finde(ImbissId) is { } i ? w.Gaeste.GeschlossenWeil(i) ?? "offen" : "fehlt")}, " +
                $"Warten Imbiss Ø {warte:0.0} min, aufgegeben {aufgegeben}, längste Schlange {laengste}, Ruf Ø {tage.Average(t => t.Ruf):0.00}");
            Assert.True(bediente > 0, $"Start {startzahl}: niemand hat im Imbiss gegessen");
            Assert.True(warte < 15, $"Start {startzahl}: Warten am Imbiss Ø {warte:0.0} min");
        }
    }

    [Fact]
    public void Fall85_Jahrestest_Leben_im_Haus()
    {
        for (int startzahl = 1; startzahl <= 6; startzahl++)
        {
            var (w, tage, warte, aufgegeben, laengste, _) = Spielen(startzahl, mit07: true);
            var (_, alt, _, _, _, _) = Spielen(startzahl, mit07: false);
            double ruf = tage.Average(t => t.Ruf), rufAlt = alt.Average(t => t.Ruf);
            _aus.WriteLine($"Start {startzahl}: Zimmer {tage[^1].Zimmer}, Kasse {w.Kasse.Kontostand:0} €, Ruf Ø {ruf:0.00} (wie 0.6: {rufAlt:0.00}), " +
                $"Belegt Ø {tage.Average(t => t.Belegt):0.0}, aufgegeben {aufgegeben}, längste Schlange {laengste}");
            Assert.False(w.Pleite.Pleite);
            Assert.True(w.Kasse.Kontostand > 0, $"Start {startzahl}: Kasse {w.Kasse.Kontostand:0} €");
            // R17-1 (Norman 12.12.2026): schnellere Forschung → Mauerwerk früher, Räume teurer; Startzahl 1 kommt auf 7 Zimmer.
            Assert.True(tage[^1].Zimmer >= 7, $"Start {startzahl}: nur {tage[^1].Zimmer} Zimmer");
            Assert.True(ruf >= rufAlt - 0.05, $"Start {startzahl}: Ruf Ø {ruf:0.00} schlechter als wie 0.6 ({rufAlt:0.00})");
        }
    }
}
