using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Jahres-Balance nach Stufe 0.8 (Norman 16.12.2026: „Geld, Statik und Versorgung fair zusammen“, mit Imbiss-Gewinn je Gast).
/// Der ordentliche Spieler aus Fall 60/85 spielt ein Jahr (28 Tage) und nutzt jetzt auch, was 0.7b/0.8 bringt: Er baut den
/// Imbiss selbst (ab 6 Zimmern, mit Kraft), einen Technikraum mit Generator im Keller, sobald der Strom nicht mehr reicht,
/// und rüstet freie Zimmer auf, wenn Geld übrig ist. Gemessen werden Geld, Statik, Versorgung und der Imbiss.
/// </summary>
public class Balance08Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance08Tests(ITestOutputHelper aus) => _aus = aus;

    internal sealed record Jahr(Spielwelt W, List<Messtag> Tage, double TiefsterStand, double HoechsteAuslastung, int Einstuerze,
        int RaumtageOhneVersorgung, int Raumtage, int ImbissGaeste, double ImbissUmsatz, double ImbissWare, double ImbissLohn,
        int ImbissTag, int TechnikTag, int Aufgeruestet, double ZimmerBeiImbiss);

    /// <summary>Was der Spieler 0.8 zusätzlich zum Versorger aus Fall 60 tut.</summary>
    internal sealed class Spieler08
    {
        private readonly Spielwelt _w;
        private readonly Balance05Tests.Versorger _v;
        public int ImbissTag, TechnikTag, Aufgeruestet;
        public int? TechnikId;

        public Spieler08(Spielwelt w)
        {
            _w = w;
            _v = new Balance05Tests.Versorger(w);
        }

        private int Zimmer => _w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau);

        public void Tag(int tag)
        {
            _v.Tag(tag);
            if (tag == 0) return;
            Imbiss(tag);
            Technik(tag);
            Aufruesten();
            if (_w.Forschung.Erforscht("mauerwerk") && !_w.Forschung.Erforscht("wohnkomfort1") && !_w.Forschung.Schlange.Contains("wohnkomfort1"))
                _w.Forschung.Einreihen("wohnkomfort1", out _);
        }

        /// <summary>Nur bauen, wenn Hausanschluss + Technikraum Strom und Wasser dafür haben.</summary>
        public bool BauenErlaubt(string art)
        {
            foreach (var m in new[] { Medium.Strom, Medium.Wasser })
            {
                double bedarf = _w.Raumplan.Raeume.Where(r => !r.Kaputt).Sum(r => _w.Versorgung.Regeln.Bedarf(r.ArtId, m)) + _w.Versorgung.Regeln.Bedarf(art, m);
                if (bedarf > _w.Versorgung.Gesamtleistung(m) * (m == Medium.Wasser ? 2 : 1)) return false;
            }
            return true;
        }

        /// <summary>Steht der Imbiss aus der Bauliste, stellt der Spieler eine Kraft ein.</summary>
        private void Imbiss(int tag)
        {
            if (_w.Raumplan.Raeume.FirstOrDefault(r => r.ArtId == "imbiss" && !r.ImBau) is not { } i || _w.Personal.Anzahl("imbiss") > 0) return;
            if (ImbissTag == 0) ImbissTag = tag;
            if (!_w.Personal.Bewerber.Any(b => b.Rolle == "imbiss")) _w.Personal.BewerberDazu("imbiss", _w.Kalender);
            if (_w.Personal.Bewerber.FirstOrDefault(b => b.Rolle == "imbiss") is { } k) _w.Personal.Einstellen(k.Id, out _);
        }

        /// <summary>Reicht der Strom nicht mehr für das nächste Zimmer: Technikraum mit Generator in den Keller unter die Rezeption.</summary>
        private void Technik(int tag)
        {
            if (TechnikId is not null || _v.BauenErlaubt("zimmer_einfach") || BauenErlaubt("zimmer_einfach") && _w.Versorgung.Zusatzleistung(Medium.Strom) > 0) return;
            int links = _w.Start.MotelLinksM;
            var a = _w.Raumbau.Angebote(new[] { _w.Raumplan.Katalog[Einbauplan.Technikraum] }, links, links + 3, Raumplan.KellerStockwerk)
                .FirstOrDefault(x => x.Einbauliste.SequenceEqual(new[] { "generator" }));
            if (a is null || !a.Moeglich || _w.Kasse.Kontostand - a.GesamtEuro < 300) return;
            if (_w.Raumbau.Bauen(a, out _) is not { } r) return;
            TechnikId = r.Id;
            TechnikTag = tag;
            // Kabel aus dem Keller hoch zum Hausanschluss (der Ring kommt mit dem Generator, T-190).
            var haus = _w.Versorgung.Haus.Ort;
            _w.Baufirma.LeitungsWeg("kupfer_duenn", new Punkt(links * Punkt.ViertelJeMeter, 0), haus, out _);
        }

        private void Aufruesten()
        {
            if (_w.Kasse.Kontostand < 1500) return;
            foreach (var r in _w.Raumplan.Raeume.Where(r => r.ArtId.StartsWith("zimmer") && !r.ImBau).ToList())
                foreach (var teil in new[] { "bett", "boden", "wand" })
                    if (_w.Kasse.Kontostand > 1200 && _w.AufruestenGrund(r.Id, teil) is null && _w.Aufruesten(r.Id, teil, out _)) Aufgeruestet++;
        }
    }

    /// <summary>
    /// Bauliste 0.8: wie Prüfung 46 im Erdgeschoss, aber mit einer Treppe im Erdgeschoss (27–29 m). Seit 0.7 führt eine Treppe
    /// von ihrem Stockwerk nach oben – die alte Liste setzte sie in den 1. Stock, dort war oben nichts erreichbar (Befund Leyla).
    /// Der 1. Stock wächst von der Treppe nach links, damit jeder Raum am Gang hängt. Mit Imbiss: oben zuerst der Imbiss (4 m).
    /// </summary>
    internal static (string Art, int Von, int Bis, int Stock)[] Bauliste08(bool mitImbiss)
    {
        var unten = new[]
        {
            ("zimmer_einfach", 15, 18, 0), ("zimmer_einfach", 18, 21, 0), ("gemeinschaftsbad", 21, 24, 0),
            ("zimmer_einfach", 24, 27, 0), ("treppe", 27, 29, 0),
        };
        var oben = mitImbiss
            ? new[] { ("imbiss", 25, 29, 1), ("zimmer_einfach", 22, 25, 1), ("gemeinschaftsbad", 19, 22, 1), ("zimmer_einfach", 16, 19, 1), ("zimmer_einfach", 13, 16, 1), ("zimmer_einfach", 10, 13, 1) }
            : new[] { ("zimmer_einfach", 26, 29, 1), ("zimmer_einfach", 23, 26, 1), ("gemeinschaftsbad", 20, 23, 1), ("zimmer_einfach", 17, 20, 1), ("zimmer_einfach", 14, 17, 1), ("zimmer_einfach", 11, 14, 1) };
        return unten.Concat(oben).ToArray();
    }

    internal static Jahr Spielen(int startzahl, bool mitImbiss = false) => SpielenMit(SpielsimulationTests.Motel(startzahl), mitImbiss);

    internal static Jahr SpielenMit(Spielwelt w, bool mitImbiss, Action<int, Spielwelt>? beobachten = null)
    {
        var s = new Spieler08(w);
        double tief = double.MaxValue, hoechste = 0;
        int einstuerze = 0, ohne = 0, raumtage = 0;
        w.Bauwerk.Eingestuerzt += () => einstuerze++;
        double zimmerBeiImbiss = 0;
        var tage = SpielsimulationTests.ErstesJahrSpielen(w, (tag, welt) =>
        {
            beobachten?.Invoke(tag, welt);
            tief = Math.Min(tief, welt.Kasse.Kontostand);
            var st = welt.Bauwerk.Statik;
            if (st.Berechnet && st.Teile.Count > 0) hoechste = Math.Max(hoechste, st.Teile.Values.Max(t => t.Auslastung));
            foreach (var r in welt.Raumplan.Raeume.Where(r => r.Benutzbar && r.ArtId.StartsWith("zimmer")))
            {
                raumtage++;
                if (!welt.Versorgung.Erfuellt(r)) ohne++;
            }
            if (s.ImbissTag == tag) zimmerBeiImbiss = welt.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau);
        }, dritteKraft: false, vorTag: (tag, _) => s.Tag(tag), bauenErlaubt: s.BauenErlaubt, bauliste: Bauliste08(mitImbiss));
        var b = w.Kasse.Buchungen;
        double umsatz = b.Where(x => x.Gruppe == Buchungsgruppe.Imbiss && x.Betrag > 0).Sum(x => x.Betrag);
        double ware = -b.Where(x => x.Gruppe == Buchungsgruppe.Imbiss && x.Betrag < 0).Sum(x => x.Betrag);
        int gaeste = b.Where(x => x.Gruppe == Buchungsgruppe.Imbiss && x.Betrag > 0)
            .Sum(x => int.TryParse(System.Text.RegularExpressions.Regex.Match(x.Text, @"\d+").Value, out int n) ? n : 0);
        var kraefte = w.Personal.Team.Where(k => k.Rolle == "imbiss").Select(k => "Lohn " + k.Name).ToHashSet();
        double lohn = -b.Where(x => kraefte.Contains(x.Text)).Sum(x => x.Betrag);
        return new Jahr(w, tage, tief, hoechste, einstuerze, ohne, raumtage, gaeste, umsatz, ware, lohn, s.ImbissTag, s.TechnikTag, s.Aufgeruestet, zimmerBeiImbiss);
    }

    [Fact]
    public void Jahr_08_Geld_Statik_Versorgung_und_Imbiss()
    {
        foreach (bool mitImbiss in new[] { false, true })
        for (int sz = 1; sz <= 6; sz++)
        {
            var j = Spielen(sz, mitImbiss);
            _aus.WriteLine((mitImbiss ? "Mit Imbiss:" : "Ohne Imbiss:") + " unerreichbar: " + string.Join(" ", j.W.Raumplan.Raeume.Where(r => !r.ImBau && !j.W.Raumplan.Erreichbar(r)).Select(r => $"{r.ArtId}:{r.VonM}-{r.BisM}/S{r.Stockwerk}")));
            int imbissTage = j.ImbissTag == 0 ? 0 : 28 - j.ImbissTag;
            _aus.WriteLine($"Start {sz}: Zimmer {j.Tage[^1].Zimmer}, Kasse {j.W.Kasse.Kontostand:0} € (tiefster {j.TiefsterStand:0}), Ruf {j.Tage[^1].Ruf:0.0}, " +
                $"Statik max {j.HoechsteAuslastung * 100:0} %, Einstürze {j.Einstuerze}, ohne Versorgung {j.RaumtageOhneVersorgung}/{j.Raumtage} Zimmertage, " +
                $"Technik Tag {j.TechnikTag} (+{j.W.Versorgung.Zusatzleistung(Medium.Strom):0} kW), aufgerüstet {j.Aufgeruestet}; " +
                $"Imbiss ab Tag {j.ImbissTag} bei {j.ZimmerBeiImbiss} Zimmern: {j.ImbissGaeste} Gäste, Umsatz {j.ImbissUmsatz:0}, Ware {j.ImbissWare:0}, Lohn {j.ImbissLohn:0}, " +
                $"Gewinn je Gast {(j.ImbissGaeste == 0 ? 0 : (j.ImbissUmsatz - j.ImbissWare) / j.ImbissGaeste):0.0} €, je Tag {(imbissTage == 0 ? 0 : (j.ImbissUmsatz - j.ImbissWare - j.ImbissLohn) / imbissTage):+0;-0} €, belegt Ø danach {(j.ImbissTag == 0 ? 0 : j.Tage.Where(t => t.Tag > j.ImbissTag).Average(t => (double)t.Belegt)):0.0}, Gäste/Imbisstag {(imbissTage == 0 ? 0 : (double)j.ImbissGaeste / imbissTage):0.0}");
            // Was jetzt schon gelten muss; die Befunde (Imbiss, Setzung) stehen in docs/Leyla_Inhalt/Balance_Stufe_0_8.md.
            Assert.False(j.W.Pleite.Pleite, $"Start {sz}: pleite");
            var weg = j.W.Raumplan.Raeume.Where(r => !r.ImBau && !r.Kaputt && !j.W.Raumplan.Erreichbar(r) && r.ArtId != "treppe").ToList();
            Assert.True(weg.Count == 0, $"Start {sz}: unerreichbar " + string.Join(", ", weg.Select(r => $"{r.ArtId} S{r.Stockwerk} {r.VonM}-{r.BisM}")));
            if (j.ImbissGaeste > 0) Assert.Equal(11, (j.ImbissUmsatz - j.ImbissWare) / j.ImbissGaeste, 3);
        }
    }
}
