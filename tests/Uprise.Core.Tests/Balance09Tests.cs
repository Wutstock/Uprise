using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.9 Teil G, Prüffall 105: ein ordentlicher Spieler über zwei Spieljahre (56 Tage). Im ersten Jahr wie 0.8
/// (Bauliste08 ohne Imbiss), im zweiten Jahr geht er mit einem Aufzug in die Höhe: Schacht am rechten Hausende, oben je
/// Stockwerk Zimmer und ein Bad. Ergebnisse in docs/Leyla_Inhalt/Balance_Stufe_0_9.md.
/// </summary>
public class Balance09Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance09Tests(ITestOutputHelper aus) => _aus = aus;

    internal const int SchachtM = 29;
    private const int Tage = 56;

    /// <summary>Bauliste 0.9: Bauliste08, dann Aufzug 29–30 m vom EG bis zum 4. Stock, darüber je Stockwerk 4 Zimmer + Bad.</summary>
    internal static (string Art, int Von, int Bis, int Stock)[] Bauliste09()
    {
        var liste = Balance08Tests.Bauliste08(mitImbiss: false).ToList();
        for (int k = 0; k <= 4; k++) liste.Add(("aufzug", SchachtM, SchachtM + 1, k));
        for (int k = 2; k <= 4; k++)
            liste.AddRange(new[] { ("zimmer_einfach", 26, 29, k), ("zimmer_einfach", 23, 26, k), ("gemeinschaftsbad", 20, 23, k),
                ("zimmer_einfach", 17, 20, k), ("zimmer_einfach", 14, 17, k) });
        return liste.ToArray();
    }

    /// <summary>Spieler 0.9: wie 0.8, forscht nach Mauerwerk Elektrik 1 und Aufzug 1; der Aufzug wartet auf seine Forschung.</summary>
    private sealed class Spieler09
    {
        private readonly Spielwelt _w;
        private readonly Balance08Tests.Spieler08 _s;

        public Spieler09(Spielwelt w)
        {
            _w = w;
            _s = new Balance08Tests.Spieler08(w);
        }

        public void Tag(int tag)
        {
            _s.Tag(tag);
            if (tag == 0) return;
            foreach (var f in new[] { "elektrik1", "aufzug1" })
                if (_w.Forschung.Erforscht("mauerwerk") && !_w.Forschung.Erforscht(f) && !_w.Forschung.Schlange.Contains(f))
                    _w.Forschung.Einreihen(f, out _);
        }


        public bool BauenErlaubt(string art) => (art != "aufzug" || _w.Forschung.Erforscht("aufzug1")) && _s.BauenErlaubt(art);
    }

    private static bool Erlaubt(Spielwelt w, string art) => new Spieler09(w).BauenErlaubt(art);

    internal sealed record Lauf(Spielwelt W, List<Messtag> Tage, int Einstuerze, double Tiefster, int AufzugTag);

    private static readonly List<string> Bericht = new();

    private static Lauf Spielen(int startzahl)
    {
        var w = SpielsimulationTests.Motel(startzahl);
        var s = new Spieler09(w);
        int einstuerze = 0, aufzugTag = 0;
        double tief = double.MaxValue;
        w.Bauwerk.Eingestuerzt += () =>
        {
            einstuerze++;
            var st = w.Bauwerk.Statik;
            var teile = w.Bauwerk.Bauteile.ToDictionary(b => b.Id);
            Bericht.Add($"Einsturz Tag {w.Kalender.Tag}: " + string.Join(", ", st.Teile.Where(t => t.Value.Auslastung > 0.9 && teile.ContainsKey(t.Key))
                .Select(t => $"{teile[t.Key].Art} {teile[t.Key].MaterialId} {teile[t.Key].Start}-{teile[t.Key].Ende} {t.Value.Auslastung * 100:0}%").Take(6)));
        };
        var tage = SpielsimulationTests.ErstesJahrSpielen(w, (tag, welt) =>
        {
            tief = Math.Min(tief, welt.Kasse.Kontostand);
            if (aufzugTag == 0 && welt.Raumplan.Wege.Aufzuege.Count > 0) aufzugTag = tag;
        }, dritteKraft: false, vorTag: (tag, _) => s.Tag(tag), bauenErlaubt: s.BauenErlaubt, bauliste: Bauliste09(), tageAnzahl: Tage);
        return new Lauf(w, tage, einstuerze, tief, aufzugTag);
    }

    [Fact]
    public void Prueffall105_Zwei_Spieljahre()
    {
        for (int sz = 1; sz <= 6; sz++)
        {
            var l = Spielen(sz);
            var w = l.W;
            var zimmer = w.Raumplan.Raeume.Where(r => r.ArtId.StartsWith("zimmer") && !r.ImBau).ToList();
            int hoechstes = w.Raumplan.Raeume.Where(r => !r.ImBau).Max(r => r.Stockwerk);
            var j1 = l.Tage[27];
            _aus.WriteLine($"Start {sz}: Jahr 1 Zimmer {j1.Zimmer}, Kasse {j1.Konto:0} € | Jahr 2 Zimmer {zimmer.Count}, höchstes Stockwerk {hoechstes}, " +
                $"Aufzug ab Tag {l.AufzugTag}, Kasse {w.Kasse.Kontostand:0} € (tiefster {l.Tiefster:0}), Ruf {l.Tage[^1].Ruf:0.0}, Einstürze {l.Einstuerze}, " +
                $"belegt Ø Jahr 2 {l.Tage.Skip(28).Average(t => (double)t.Belegt):0.0}, " +
                $"oben belegt {zimmer.Count(r => r.Stockwerk >= 2 && w.Gaeste.BelegteZimmer.Contains(r.Id))}/{zimmer.Count(r => r.Stockwerk >= 2)}, " +
                $"Forschung E1 {w.Forschung.Erforscht("elektrik1")} A1 {w.Forschung.Erforscht("aufzug1")}");
            var fehlt = Bauliste09().FirstOrDefault(b => !w.Raumplan.Raeume.Any(r => r.ArtId == b.Art && r.VonM == b.Von && r.Stockwerk == b.Stock));
            _aus.WriteLine($"   nächstes: {fehlt}, Angebot {w.Raumbau.Anbieten(fehlt.Art, fehlt.Von, fehlt.Bis, fehlt.Stock).GesamtEuro:0} €, erlaubt {Erlaubt(w, fehlt.Art)}, Strom {w.Versorgung.Gesamtleistung(Uprise.Core.Versorgung.Medium.Strom):0} kW, " +
                "Einstürze: " + string.Join(" ", w.Raumplan.Raeume.Where(r => r.Kaputt).Select(r => $"{r.ArtId}:{r.VonM}-{r.BisM}/S{r.Stockwerk}")) + $" Gewinn/Tag J1 {l.Tage.Take(28).Average(t => t.Bilanz):0} J2 {l.Tage.Skip(28).Average(t => t.Bilanz):0}, Zimmer S2 kostet {w.Raumbau.Anbieten("zimmer_einfach", 26, 29, 2).GesamtEuro:0} € (möglich {w.Raumbau.Anbieten("zimmer_einfach", 26, 29, 2).Moeglich}), Bad S2 {w.Raumbau.Anbieten("gemeinschaftsbad", 20, 23, 2).GesamtEuro:0} €" + $" Aufgerüstet-Ausgaben {-w.Kasse.Buchungen.Where(b => b.Text.Contains("ufrüst")).Sum(b => b.Betrag):0} €");
            foreach (var b in Bericht) _aus.WriteLine("   " + b);
            Bericht.Clear();
            if (sz == 1)
                foreach (var g in w.Kasse.Buchungen.Where(b => b.Tag > 28).GroupBy(b => b.Gruppe))
                    _aus.WriteLine($"   J2 {g.Key}: {g.Sum(b => b.Betrag):0} €  [{string.Join("; ", g.GroupBy(b => System.Text.RegularExpressions.Regex.Replace(b.Text, @"\d+", "#")).Select(t => $"{t.Key} {t.Sum(b => b.Betrag):0}").Take(8))}]");
            // Was gilt: zwei Jahre ohne Pleite, Aufzug erforscht. Ziel „4 Stockwerke nach 2 Jahren“ wird noch nicht erreicht
            // (Befund Leyla 17.12.2026, Runde R25 an Norman) – siehe docs/Leyla_Inhalt/Balance_Stufe_0_9.md.
            Assert.False(w.Pleite.Pleite, $"Start {sz}: pleite");
            Assert.True(w.Forschung.Erforscht("aufzug1"), $"Start {sz}: Aufzug nicht erforscht");
        }
    }
}
