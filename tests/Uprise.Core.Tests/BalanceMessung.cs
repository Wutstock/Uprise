using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>
/// Messwerkzeug fuer Leyla (Balance Stufe 0.4, docs/Leyla_Inhalt/Balance_Stufe_0_4.md): spielt das erste Jahr wie Pruefung 46 und
/// schreibt Tag fuer Tag Kontostand, Einnahmen, Kosten je Posten, Belegung, Ruf und weitergezogene Gaeste in eine
/// Markdown-Datei. Laeuft nur mit UPRISE_BALANCE_BERICHT=PFAD (sonst sofort fertig), prueft keine Regel.
/// Damit laesst sich nach jeder Zahlenaenderung in den Daten nachmessen.
/// </summary>
public class BalanceMessung
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    [Fact]
    public void Erstes_Jahr_messen()
    {
        string? pfad = Environment.GetEnvironmentVariable("UPRISE_BALANCE_BERICHT");
        if (string.IsNullOrEmpty(pfad)) return;
        var sb = new StringBuilder();
        sb.AppendLine("# Messung erstes Jahr (Bauliste Pruefung 46)").AppendLine();
        var posten = new Dictionary<string, double>();
        var gruende = new Dictionary<string, double>();
        var jeJahreszeit = new Dictionary<string, (double Ank, double Weg, double Bel, double Zi)>();
        foreach (int startzahl in Enumerable.Range(1, 6))
        {
            var w = SpielsimulationTests.Motel(startzahl);
            var tage = SpielsimulationTests.ErstesJahrSpielen(w, (tag, welt) => { });
            sb.AppendLine($"## Startzahl {startzahl}").AppendLine();
            sb.AppendLine("| Tag | Jahreszeit | Konto | Bilanz | Zimmer | belegt | Ankünfte | weitergezogen | Ruf |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var t in tage)
                sb.AppendLine($"| {t.Tag} | {t.Jahreszeit} | {t.Konto:0} | {t.Bilanz:+0;-0} | {t.Zimmer} | {t.Belegt} | {t.Ankuenfte} | {t.Weitergezogen} | {t.Ruf.ToString("0.0", De)} |");
            sb.AppendLine();
            foreach (var t in tage)
            {
                foreach (var (g, n) in t.Gruende) gruende[g] = gruende.GetValueOrDefault(g) + n / 6.0;
                var j = jeJahreszeit.GetValueOrDefault(t.Jahreszeit);
                jeJahreszeit[t.Jahreszeit] = (j.Ank + t.Ankuenfte / 6.0, j.Weg + t.Weitergezogen / 6.0, j.Bel + t.Belegt / 6.0, j.Zi + t.Zimmer / 6.0);
            }
            foreach (var b in w.Kasse.Buchungen.Where(b => b.Gruppe != Buchungsgruppe.Finanzierung))
            {
                string schluessel = $"{b.Gruppe}: {Regex.Replace(b.Text, @"\d+", "N")}";
                posten[schluessel] = posten.GetValueOrDefault(schluessel) + b.Betrag / 6;
            }
        }
        sb.AppendLine("## Kurzfassung Jahresende (Mittel 6 Startzahlen)").AppendLine();
        sb.AppendLine("| Spielweise | Zimmer | Konto | Kreditschuld | Konto minus Schuld | tiefster Kontostand | Bilanz Winter je Tag |").AppendLine("|---|---|---|---|---|---|---|");
        foreach (var (name, kredit, dritte) in new[]
                 {
                     ("Bauliste ohne Kredit", 0.0, true), ("Bauliste, Kredit 2.000 € am Tag 1", 2000.0, true),
                     ("Bauliste ohne dritte Kraft", 0.0, false), ("ohne dritte Kraft, Kredit 2.000 €", 2000.0, false),
                 })
        {
            var ende = Enumerable.Range(1, 6).Select(sz =>
            {
                var w = SpielsimulationTests.Motel(sz);
                if (kredit > 0) w.Kredit.Aufnehmen(kredit, out _);
                var t = SpielsimulationTests.ErstesJahrSpielen(w, (_, _) => { }, dritte);
                return (Zimmer: t[^1].Zimmer, Konto: w.Kasse.Kontostand, Schuld: w.Kredit.Schuld, Tief: t.Min(x => x.Konto),
                    Winter: t.Where(x => x.Tag > 21).Average(x => x.Bilanz));
            }).ToList();
            sb.AppendLine($"| {name} | {ende.Average(e => e.Zimmer):0.0} | {ende.Average(e => e.Konto):0} | {ende.Average(e => e.Schuld):0} | " +
                $"{ende.Average(e => e.Konto - e.Schuld):0} | {ende.Average(e => e.Tief):0} | {ende.Average(e => e.Winter):+0;-0} |");
        }
        sb.AppendLine();
        sb.AppendLine("## Gäste je Jahreszeit (Mittel 6 Startzahlen, Summe über 7 Tage)").AppendLine();
        sb.AppendLine("| Jahreszeit | Ankünfte | weitergezogen | Belegung (Zimmernächte / Zimmer) |").AppendLine("|---|---|---|---|");
        foreach (var (j, v) in jeJahreszeit)
            sb.AppendLine($"| {j} | {v.Ank:0.0} | {v.Weg:0.0} | {v.Bel:0.0} / {v.Zi:0.0} = {(v.Bel / v.Zi * 100):0} % |");
        sb.AppendLine().AppendLine("| Grund fürs Weiterziehen | Gäste im Jahr |").AppendLine("|---|---|");
        foreach (var (g, n) in gruende.OrderByDescending(x => x.Value)) sb.AppendLine($"| {g} | {n:0.0} |");
        sb.AppendLine();
        sb.AppendLine("## Startmotel ohne Ausbau (Ziel Z2: −20 bis −50 € am Tag)").AppendLine();
        sb.AppendLine("| Fall | Bilanz je Tag Woche 1 (Mittel 6 Startzahlen) |").AppendLine("|---|---|");
        foreach (var (name, vorher) in new (string, Action<Spielwelt>)[]
                 {
                     ("nichts tun", _ => { }),
                     ("Haltestelle + Reparatur", x => { x.Aussenanlagen.HaltestelleBauen(out _); x.Instandhaltung.Reparieren(x.Raumplan.Raeume.Single(r => r.Kaputt), out _); }),
                 })
        {
            double summe = 0;
            foreach (int sz in Enumerable.Range(1, 6))
            {
                var w = SpielsimulationTests.Motel(sz);
                vorher(w);
                for (int t = 1; t <= 7; t++) { SpielsimulationTests.BisMitternacht(w); summe += w.Kasse.Summe(t, t, b => b.Gruppe != Buchungsgruppe.Finanzierung && b.Gruppe != Buchungsgruppe.Bau); }
            }
            sb.AppendLine($"| {name} | {summe / 42:+0;-0} € (ohne Baukosten) |");
        }
        sb.AppendLine();
        sb.AppendLine("## Posten über das ganze Jahr (Mittel der 6 Startzahlen)").AppendLine();
        sb.AppendLine("| Posten | € im Jahr | € je Tag |").AppendLine("|---|---|---|");
        foreach (var (k, v) in posten.OrderBy(p => p.Value))
            sb.AppendLine($"| {k} | {v:0} | {v / 28:0.0} |");
        File.WriteAllText(pfad, sb.ToString());
    }
}

/// <summary>Messwerte eines Spieltags (nur fuer die Messung).</summary>
public sealed record Messtag(int Tag, string Jahreszeit, double Konto, double Bilanz, int Zimmer, int Belegt, int Ankuenfte, IReadOnlyDictionary<string, int> Gruende, double Ruf)
{
    public int Weitergezogen => Gruende.Values.Sum();
}
