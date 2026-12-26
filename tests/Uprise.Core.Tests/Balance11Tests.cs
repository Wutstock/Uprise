using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Balance über sechs Spieljahre (Norman 26.12.2026 „Balance messen und nachstellen“), Prüffälle 196–199, dazu 214 (Paket Stromnetz). Bericht:
/// docs/Leyla_Inhalt/Balance_Mehrere_Jahre.md. Verglichen werden je zwei Pläne, die bis zur Entscheidung gleich spielen.
/// </summary>
public class Balance11Tests
{
    private const int Jahre = 6;
    private static readonly int[] Karten = { 2, 3 };
    private readonly ITestOutputHelper _aus;

    public Balance11Tests(ITestOutputHelper aus) => _aus = aus;

    /// <summary>Was ein Lauf über alle Jahre ergibt; <paramref name="Ueberschuss"/> ist der Betrieb im letzten Jahr, ohne Bau und Forschung,
    /// <paramref name="Umbau"/> der Preis für Land und Heizung.</summary>
    private sealed record Lauf(double Ueberschuss, double Kasse, int Einstuerze, bool Pleite, int Heizkoerper, int Kalte, int Land, double Umbau,
        int Zimmer, int Unversorgt);

    private static Lauf Spielen(int karte, Spielplan plan, int jahre = Jahre)
    {
        var w = SpielsimulationTests.Motel(karte, wetter: true, belohnungen: true);
        var s = new Langzeitspieler(w, plan);
        int einstuerze = 0;
        w.Bauwerk.Eingestuerzt += () => einstuerze++;
        SpielsimulationTests.ErstesJahrSpielen(w, (_, _) => { }, dritteKraft: false, vorTag: (t, _) => s.Tag(t), bauenErlaubt: s.BauenErlaubt, tageAnzahl: jahre * 28);
        double betrieb = w.Kasse.Buchungen.Where(b => b.Tag > (jahre - 1) * 28
            && b.Gruppe is not (Buchungsgruppe.Bau or Buchungsgruppe.Forschung or Buchungsgruppe.Finanzierung)).Sum(b => b.Betrag);
        var mitHeizkoerper = w.Raumplan.Raeume.Where(r => r.Heizkoerper != Heizkoerper.Keiner).ToList();
        return new Lauf(betrieb, w.Kasse.Kontostand, einstuerze, w.Pleite.Pleite, mitHeizkoerper.Count,
            mitHeizkoerper.Count(r => !w.Heizung.HeizkoerperWarm(r)), w.Nachbarland.Gekauft, s.LandEuro + s.HeizungEuro,
            w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau), w.Raumplan.Raeume.Count(r => r.Benutzbar && !w.Gaeste.Versorgt(r)));
    }

    [Fact]
    public void Prueffall196_bis_199_Sechs_Spieljahre()
    {
        // Heizung: ab dem 5. Jahr im hohen Haus. Land: ab dem 4. Jahr statt weiterer Stockwerke.
        var plaene = new (string Name, Spielplan Plan)[]
        {
            ("Turm", new()), ("Turm mit Gas", new(Heizweg.Gas, AbTag: 113)),
            ("niedrig", new(BisStock: 2)), ("niedrig mit Land", new(Land: 1, BisStock: 2, AbTag: 85)),
        };
        var ergebnis = plaene.SelectMany(p => Karten.Select(k => (p.Name, p.Plan, Karte: k))).AsParallel().AsOrdered()
            .Select(x => (x.Name, x.Karte, Lauf: Spielen(x.Karte, x.Plan))).ToList();
        foreach (var e in ergebnis) _aus.WriteLine($"{e.Name}, Karte {e.Karte}: {e.Lauf}");
        double Ueberschuss(string name) => ergebnis.Where(e => e.Name == name).Average(e => e.Lauf.Ueberschuss);

        // 196: Wer verstärkt und Personal nachstellt, kommt ohne Einsturz und ohne Pleite durch.
        Assert.All(ergebnis, e => Assert.True(e.Lauf is { Einstuerze: 0, Pleite: false, Kasse: > 10_000 }, $"{e.Name}, Karte {e.Karte}"));
        // 197: In die Höhe bauen lohnt sich.
        Assert.True(Ueberschuss("Turm") > Ueberschuss("niedrig") + 2000);
        // 198: Gasheizung bringt mehr, als sie kostet, und kein Zimmer mit Heizkörper bleibt kalt.
        Assert.All(ergebnis.Where(e => e.Name == "Turm mit Gas"), e => Assert.True(e.Lauf is { Heizkoerper: >= 15, Kalte: 0 }));
        Assert.True(Ueberschuss("Turm mit Gas") > Ueberschuss("Turm") + 500);
        // 199: Ein bebautes Nachbargrundstück bringt mehr, als Personal und Unterhalt dort kosten.
        Assert.All(ergebnis.Where(e => e.Name == "niedrig mit Land"), e => Assert.Equal(1, e.Lauf.Land));
        Assert.True(Ueberschuss("niedrig mit Land") > Ueberschuss("niedrig") + 500);
    }

    /// <summary>Mit Starkstrom, Hauptrohr und Stahl wächst der Turm über die bisherige Grenze von etwa 32 Zimmern hinaus und verdient dort mehr.</summary>
    [Fact]
    public void Prueffall214_Starkstrom_traegt_ein_groesseres_Haus()
    {
        var laeufe = new[] { new Spielplan(), new Spielplan(Starkstrom: true, BisStock: 14) }.AsParallel().AsOrdered().Select(p => Spielen(3, p, jahre: 8)).ToList();
        foreach (var l in laeufe) _aus.WriteLine(l.ToString());
        var (bisher, stark) = (laeufe[0], laeufe[1]);
        Assert.True(stark is { Einstuerze: 0, Pleite: false, Unversorgt: 0 });
        Assert.True(bisher.Zimmer <= 34 && stark.Zimmer >= 42, $"{bisher.Zimmer} und {stark.Zimmer} Zimmer");
        // 216 (N-3, Norman 26.12.2026): Das hohe Haus lockt genug Gäste, damit sich der Ausbau lohnt (gemessen rund 12.000 € mehr).
        Assert.True(stark.Ueberschuss > bisher.Ueberschuss + 6000, $"{bisher.Ueberschuss:0} und {stark.Ueberschuss:0} Euro");
    }
}
