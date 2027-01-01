using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Prüffall 258 (Bauplan Bauformen, Teil F): Lohnt sich verwinkeltes Bauen? Zwei Häuser mit gleich vielen Zimmern und Bädern neben dem
/// Motel, eins gerade, eins mit Überständen, Eckzimmern und Terrassen; zwei Spieljahre mit Wetter, das zweite zählt.
/// Vereinfachung wie in <see cref="Balance12Tests"/>: alles erforscht, Strom und Wasser reichen.
/// </summary>
public class Balance13Tests
{
    private const int Jahr = 28;
    private readonly ITestOutputHelper _aus;

    public Balance13Tests(ITestOutputHelper aus) => _aus = aus;

    private sealed record Lauf(string Form, int Zimmer, double Baupreis, double Belegt, double Ueberschuss, double Bonus, int Einstuerze);

    /// <summary>Art, von, bis, Stockwerk in Bau-Reihenfolge. 7 Zimmer, 2 Bäder.</summary>
    private static readonly (string, int, int, int)[] Gerade =
    {
        ("gemeinschaftsbad", 18, 21, 0), ("treppe", 21, 24, 0), ("zimmer_einfach", 24, 27, 0),
        ("zimmer_einfach", 18, 21, 1), ("treppe", 21, 24, 1), ("zimmer_einfach", 24, 27, 1),
        ("zimmer_einfach", 18, 21, 2), ("treppe", 21, 24, 2), ("zimmer_einfach", 24, 27, 2),
        ("gemeinschaftsbad", 18, 21, 3), ("treppe", 21, 24, 3), ("zimmer_einfach", 24, 27, 3),
        ("zimmer_einfach", 21, 24, 4),
    };

    private static readonly (string, int, int, int)[] Verwinkelt =
    {
        ("zimmer_einfach", 18, 21, 0), ("treppe", 21, 24, 0),
        ("gemeinschaftsbad", 18, 21, 1), ("treppe", 21, 24, 1), ("zimmer_einfach", 24, 27, 1), ("terrasse", 27, 29, 1),
        ("zimmer_einfach", 18, 21, 2), ("treppe", 21, 24, 2), ("zimmer_einfach", 15, 18, 2), ("terrasse", 13, 15, 2), ("zimmer_einfach", 24, 27, 2),
        ("gemeinschaftsbad", 18, 21, 3), ("treppe", 21, 24, 3), ("zimmer_einfach", 24, 27, 3),
        ("zimmer_einfach", 20, 23, 4), ("terrasse", 18, 20, 4),
    };

    /// <summary>Stufen wie eine Treppe: Terrassen liegen auf dem Dach darunter und brauchen kein eigenes Tragwerk.</summary>
    private static readonly (string, int, int, int)[] Stufen =
    {
        ("gemeinschaftsbad", 18, 21, 0), ("treppe", 21, 24, 0), ("zimmer_einfach", 24, 27, 0), ("zimmer_einfach", 27, 30, 0),
        ("zimmer_einfach", 18, 21, 1), ("treppe", 21, 24, 1), ("zimmer_einfach", 24, 27, 1), ("terrasse", 27, 30, 1),
        ("zimmer_einfach", 18, 21, 2), ("treppe", 21, 24, 2), ("gemeinschaftsbad", 24, 27, 2),
        ("zimmer_einfach", 21, 24, 3), ("terrasse", 18, 21, 3), ("terrasse", 24, 27, 3),
    };

    private Lauf Spielen(string form, (string Art, int Von, int Bis, int Stock)[] plan, string material, int saat)
    {
        var w = SpielsimulationTests.Motel(saat, wetter: true);
        w.Forschung.AllesFrei = true;
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Probe", 100_000);
        w.Aussenanlagen.HaltestelleBauen(out _);
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        w.Baufirma.Sofort = true;
        var boden = w.Bauwerk.Hinzufuegen(BauteilArt.Fundament, "stahlbeton", Punkt.AusMetern(18, 0), Punkt.AusMetern(form == "gerade" ? 27 : form == "stufen" ? 30 : 24, 0), out var tief, 3);
        Assert.True(boden is not null, tief);
        double preis = w.Bauwerk.Katalog.Berechne(boden!).PreisEuro;
        foreach (var (art, von, bis, stock) in plan)
        {
            var a = w.Raumbau.Anbieten(art, von, bis, stock, material);
            Assert.True(a.Moeglich, $"{form} {art} {von}–{bis} S{stock}: {a.Grund}");
            Assert.NotNull(w.Raumbau.Bauen(a, out _));
            preis += a.GesamtEuro;
        }
        w.Gaeste.Versorgt = _ => true;
        Balance12Tests.Stammpersonal(w);
        w.Betriebskosten.Versorgung = null;
        int einstuerze = 0;
        w.Bauwerk.Eingestuerzt += () => einstuerze++;
        double belegt = 0;
        var vermietet = new HashSet<int>();
        for (int tag = 1; tag <= 2 * Jahr; tag++)
        {
            Balance12Tests.Einstellen(w);
            w.Zeit.Voranschreiten(20);
            if (w.Schnee.HoeheCm >= 5) w.Schnee.Raeumen(w.Kasse, out _);
            foreach (var r in w.Raumplan.Raeume.Where(r => r.Zustand < 0.5).ToList()) w.Instandhaltung.Reparieren(r, out _);
            vermietet.UnionWith(w.Gaeste.BelegteZimmer);
            if (tag > Jahr) belegt += w.Gaeste.BelegteZimmer.Count / (double)Jahr;
            SpielsimulationTests.BisMitternacht(w);
        }
        // Auch die Zimmer im Überstand sind zu Fuß erreichbar und werden gemietet.
        Assert.All(w.Raumplan.Raeume.Where(r => w.Raumplan.Katalog[r.ArtId].IstZimmer), r => Assert.Contains(r.Id, vermietet));
        double gewinn = w.Kasse.Buchungen.Where(b => b.Tag > Jahr && b.Gruppe is not (Buchungsgruppe.Bau or Buchungsgruppe.Forschung or Buchungsgruppe.Finanzierung)).Sum(b => b.Betrag);
        return new Lauf($"{form} {material}", w.Gaeste.ZimmerAnzahl, preis, belegt, gewinn, w.Raumplan.Raeume.Sum(w.Bauformen.Euro), einstuerze);
    }

    [Fact]
    public void Prueffall258_Verwinkelt_lohnt_sich_aber_ist_keine_Gelddruckmaschine()
    {
        var formen = new[] { ("gerade", Gerade), ("verwinkelt", Verwinkelt), ("stufen", Stufen) };
        var laeufe = formen.SelectMany(f => new[] { 3, 4, 5, 6, 7, 8 }, (f, saat) => (f, saat))
            .AsParallel().AsOrdered().Select(x => Spielen(x.f.Item1, x.f.Item2, "stahl", x.saat)).ToList();
        foreach (var g in laeufe.GroupBy(l => l.Form))
            _aus.WriteLine($"{g.Key}: {g.First().Zimmer} Zimmer, Bau {g.First().Baupreis:0} €, belegt {g.Average(l => l.Belegt):0.0}, Überschuss {g.Average(l => l.Ueberschuss):0} €/Jahr");
        Assert.All(laeufe, l => Assert.Equal(0, l.Einstuerze));

        var gerade = laeufe.Where(l => l.Form == "gerade stahl").ToList();
        var verwinkelt = laeufe.Where(l => l.Form == "verwinkelt stahl").ToList();
        Assert.Equal(gerade[0].Zimmer, verwinkelt[0].Zimmer);
        double mehrkosten = verwinkelt[0].Baupreis - gerade[0].Baupreis;
        double mehrgewinn = verwinkelt.Average(l => l.Ueberschuss) - gerade.Average(l => l.Ueberschuss);
        Assert.InRange(mehrkosten, 500, 4000);
        Assert.InRange(mehrkosten / mehrgewinn, 1.5, 5); // Spieljahre, bis die Mehrkosten wieder da sind
    }
}
