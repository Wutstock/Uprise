using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.9 Teil G, Prüffall 105 (Norman R25: Turm im 3. Spieljahr): ein ordentlicher Spieler über drei Spieljahre (84 Tage).
/// Im ersten Jahr wie 0.8 (Bauliste08 ohne Imbiss), danach geht er mit Fundamenten, Steigleitung und Aufzug in die Höhe: Schacht am rechten Hausende, oben je
/// Stockwerk Zimmer und ein Bad. Ergebnisse in docs/Leyla_Inhalt/Balance_Stufe_0_9.md.
/// </summary>
public class Balance09Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance09Tests(ITestOutputHelper aus) => _aus = aus;

    internal const int SchachtM = 29;
    private const int Tage = 84;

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
    internal sealed class Spieler09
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
            LeitungenOben();
            Fundamente();
            Aussenanlagen();
            foreach (var f in new[] { "elektrik1", "aufzug1" })
                if (_w.Forschung.Erforscht("mauerwerk") && !_w.Forschung.Erforscht(f) && !_w.Forschung.Schlange.Contains(f))
                    _w.Forschung.Einreihen(f, out _);
        }


        /// <summary>Stufe 0.9b (Leyla 19.12.): Ab dem 2. Jahr, wenn 1.000 € in der Kasse sind, baut der Spieler Parkplätze
        /// und die größere Haltestelle aus – wie es Erwins Tipp „mehrgaeste“ rät.</summary>
        private void Aussenanlagen()
        {
            var a = _w.Aussenanlagen;
            if (_w.Kalender.Tag < 28 || _w.Kasse.Kontostand < 1000) return;
            if (a.HaltestelleStufe == 1 && a.Stufe2Erlaubt) a.HaltestelleBauen(out _);
            else if (a.Stellplaetze < a.HoechstensStellplaetze) a.StellplaetzeBauen(out _);
        }

        /// <summary>Senkrechte Leitungen laufen nur in Installationswänden (Leyla 17.12.: das Haus der Bauliste hat keine
        /// anderen Wände). Der Spieler setzt je Stockwerk eine bei 15 m und legt von dort Strom und Wasser in jede Stockwerksdecke.</summary>
        internal const int SteigM = 15;

        /// <summary>Ab diesem Stockwerk versorgt ein eigener Strang den Strom (Langzeitspieler): die Steigleitung dorthin bleibt weg.</summary>
        public int? OhneSteigleitungStrom;

        public double LeitungsEuro;
        private int _iwVersuche;

        /// <summary>So viele Steigwände setzt der Spieler höchstens (mehr für den Turm mit Starkstrom).</summary>
        public int Steigwaende = 3;

        public void LeitungenOben()
        {
            int vier = Punkt.ViertelJeMeter, h = Raster.StockwerkMeter;
            for (int k = 1; k <= Math.Max(6, Steigwaende); k++)
            {
                var raeume = _w.Raumplan.Raeume.Where(r => r.Stockwerk == k && !r.ImBau && !r.Kaputt).ToList();
                if (raeume.Count == 0) continue;
                int y = (k + 1) * h * vier, unten = k * h * vier;
                // Installationswand vom Boden bis zur Decke dieses Stockwerks (gibt es sie schon oder ist sie bestellt?)
                bool iw = _w.Bauwerk.Bauteile.Concat(_w.Baufirma.GeplanteTeile).Any(b => b.Art == BauteilArt.Installationswand && b.Start.X == SteigM * vier && b.Start.Y == unten);
                if (!iw)
                {
                    if (_w.Kasse.Kontostand < 600 || _iwVersuche >= Steigwaende) return;
                    _iwVersuche++;
                    _w.Baufirma.Teil(BauteilArt.Installationswand, "holz", new Punkt(SteigM * vier, unten), new Punkt(SteigM * vier, y), out _);
                    return; // Leitungen am nächsten Tag, wenn die Wand steht
                }
                if (_w.Baufirma.GeplanteTeile.Any(b => b.Art == BauteilArt.Installationswand)) return;
                foreach (var m in new[] { Medium.Strom, Medium.Wasser })
                {
                    bool dick = _w.Forschung.Erforscht(m == Medium.Strom ? "elektrik1" : "sanitaer1");
                    string material = m == Medium.Strom ? (dick ? "kupfer_dick" : "kupfer_duenn") : dick ? "verzinkt_dick" : "verzinkt";
                    // Steigleitung in der Installationswand ein Stockwerk hoch, dann in der Decke nach rechts und links.
                    var fuss = new Punkt(SteigM * vier, unten);
                    var kopf = new Punkt(SteigM * vier, y);
                    var stuecke = new List<(Punkt A, Punkt B)>();
                    if (m != Medium.Strom || k != OhneSteigleitungStrom) stuecke.Add((fuss, kopf));
                    foreach (int ziel in new[] { raeume.Max(r => r.BisM), raeume.Min(r => r.VonM) })
                        if (ziel != SteigM) stuecke.Add((kopf, new Punkt(ziel * vier, y)));
                    foreach (var (pa, pb) in stuecke)
                    {
                        var (lo, hi) = (pa.X <= pb.X && pa.Y <= pb.Y) ? (pa, pb) : (pb, pa);
                        if (_w.Leitungen.Alle.Any(l => l.Medium == m && l.Start.X <= lo.X && l.Start.Y <= lo.Y && l.Ende.X >= hi.X && l.Ende.Y >= hi.Y)) continue;
                        var l = _w.Leitungen.Pruefen(material, pa, pb, out _);
                        if (l is null || _w.Kasse.Kontostand - _w.Leitungen.Preis(l) < 300) continue;
                        if (_w.Baufirma.Leitung(material, pa, pb, out _) is not null) LeitungsEuro += _w.Leitungen.Preis(l);
                    }
                }
            }
        }

        /// <summary>Ab dem 3. Stock sinkt ein Fuß ohne Fundament dreimal so schnell (R20-2). Bevor der Spieler in die Höhe
        /// baut, setzt er unter jeden Fuß ein Fundament (1 m breit, 1 m tief), so weit das Geld reicht.
        /// R28-1 (Leyla 21.12.): Seit die Kasse über den Tag bucht, hat der Spieler früher Geld und baut den 1. Stock schneller.
        /// Auf Karte 2 (Moor) sinken die Füße dann unter dem vollen 1. Stock, bis die Holzdecke bricht. Darum setzt er die
        /// Fundamente schon, sobald ein Raum im 1. Stock steht.</summary>
        private void Fundamente()
        {
            if (!_w.Forschung.Erforscht("aufzug1") && !_w.Raumplan.Raeume.Any(r => r.Stockwerk >= 1 && !r.ImBau)) return;
            foreach (int x in FehlendeFundamente())
            {
                if (_w.Kasse.Kontostand < 700) return;
                int halb = Punkt.ViertelJeMeter / 2;
                if (_w.Baufirma.Teil(BauteilArt.Fundament, "mauerwerk", new Punkt(x - halb, 0), new Punkt(x + halb, 0), out string? grund, 1) is null)
                    _ohneFundament.Add(x); // geht hier nicht (Platz belegt): nicht immer wieder versuchen
            }
        }

        private readonly HashSet<int> _ohneFundament = new();

        private IEnumerable<int> FehlendeFundamente()
        {
            var teile = _w.Bauwerk.Bauteile.Concat(_w.Baufirma.GeplanteTeile).ToList();
            var fundamente = teile.Where(b => b.Art == BauteilArt.Fundament).ToList();
            return teile.Where(b => b.IstSenkrecht && b.Start.Y == 0).Select(b => b.Start.X).Distinct()
                .Where(x => !_ohneFundament.Contains(x) && !fundamente.Any(f => f.Start.X <= x && x <= f.Ende.X)).ToList();
        }

        public bool BauenErlaubt(string art) =>
            (art != "aufzug" || _w.Forschung.Erforscht("aufzug1") && !FehlendeFundamente().Any() && !_w.Baufirma.GeplanteTeile.Any(b => b.Art == BauteilArt.Fundament))
            && _s.BauenErlaubt(art);
    }

    private static bool Erlaubt(Spielwelt w, string art) => new Spieler09(w).BauenErlaubt(art);

    internal sealed record Lauf(Spielwelt W, List<Messtag> Tage, int Einstuerze, double Tiefster, int AufzugTag, double OrtePreis = 0);

    private static readonly List<string> Bericht = new();

    private static Lauf Spielen(int startzahl, bool orte = false)
    {
        var w = SpielsimulationTests.Motel(startzahl, wetter: true);
        var s = new Spieler09(w);
        int einstuerze = 0, aufzugTag = 0;
        double tief = double.MaxValue, ortePreis = 0;
        w.Bauwerk.Eingestuerzt += () =>
        {
            einstuerze++;
            var st = w.Bauwerk.Statik;
            var teile = w.Bauwerk.Bauteile.ToDictionary(b => b.Id);
            Bericht.Add($"Einsturz Tag {w.Kalender.Tag} {w.Kalender.Stunde} Uhr, Schnee {w.Schnee.HoeheCm:0} cm, Wetter {w.WetterJetzt}, Teile {w.Bauwerk.Bauteile.Count()}: " + string.Join(", ", st.Teile.Where(t => t.Value.Auslastung > 0.9 && teile.ContainsKey(t.Key))
                .Select(t => $"{teile[t.Key].Art} {teile[t.Key].MaterialId} {teile[t.Key].Start}-{teile[t.Key].Ende} {t.Value.Auslastung * 100:0}%").Take(6)));
        };
        var tage = SpielsimulationTests.ErstesJahrSpielen(w, (tag, welt) =>
        {
            tief = Math.Min(tief, welt.Kasse.Kontostand);
            if (aufzugTag == 0 && welt.Raumplan.Wege.Aufzuege.Count > 0) aufzugTag = tag;
        }, dritteKraft: false, vorTag: (tag, _) =>
        {
            s.Tag(tag);
            if (orte) ortePreis += OrteAnbinden(w, tag);
        }, bauenErlaubt: s.BauenErlaubt, bauliste: Bauliste09(), tageAnzahl: Tage);
        return new Lauf(w, tage, einstuerze, tief, aufzugTag, ortePreis);
    }

    /// <summary>
    /// Reiner Ertrag der Orte: Am ersten Tag des 3. Jahres sind Dorf, Ausflugsziel und Stadt angebunden, ohne dass der Spieler dafür
    /// auf Bauten verzichtet (der Preis wird ihm erstattet). So misst der Vergleich nur die zusätzlichen Gäste.
    /// </summary>
    private static double OrteAnbinden(Spielwelt w, int tag)
    {
        double preis = 0;
        if (tag != 56) return preis;
        foreach (var o in w.Umgebung.Bekannte.Where(o => o.Art != Uprise.Core.Umgebung.Ortsart.Flughafen).DistinctBy(o => o.Art).ToList())
        {
            double p = w.Ortsanbindung.Angebot(o).Preis;
            w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Erstattung", p, null);
            if (w.Ortsanbindung.Anbinden(o, out _)) preis += p;
        }
        return preis;
    }

    /// <summary>Karte der Umgebung, Schritt 2 (Norman R43-2): Orte helfen spürbar, ersetzen aber den Ausbau nicht.</summary>
    [Fact]
    public void Prueffall189_Orte_anbinden_lohnt_sich_mit_Mass()
    {
        double ohneSumme = 0, mitSumme = 0, preis = 0, zimmergeld = 0, eingecheckt = 0;
        foreach (int sz in new[] { 1, 4 })
        {
            Lauf ohne = Spielen(sz), mit = Spielen(sz, orte: true);
            double Ankuenfte(Lauf l) => l.Tage.Skip(56).Sum(t => t.Ankuenfte);
            ohneSumme += Ankuenfte(ohne);
            mitSumme += Ankuenfte(mit);
            preis += mit.OrtePreis;
            foreach (var (name, l) in new[] { ("ohne", ohne), ("mit", mit) })
            {
                eingecheckt += Ankuenfte(l) - l.Tage.Skip(56).Sum(t => t.Weitergezogen);
                zimmergeld += l.W.Kasse.Buchungen.Where(x => x.Gruppe == Buchungsgruppe.Zimmer && x.Tag > 56).Sum(x => x.Betrag);
                _aus.WriteLine($"Start {sz} {name}: Ankünfte J3 {Ankuenfte(l)}, belegt {l.Tage.Skip(56).Average(t => (double)t.Belegt):0.0}, Kasse {l.W.Kasse.Kontostand:0} €, "
                    + $"Umkreis {l.W.Umgebung.UmkreisKm:0.0} km, entdeckt {l.W.Umgebung.Bekannte.Count()}, Orte für {l.OrtePreis:0} €, weitergezogen: "
                    + string.Join("; ", l.Tage.Skip(56).SelectMany(d => d.Gruende).GroupBy(g => g.Key).OrderByDescending(g => g.Sum(x => x.Value)).Take(4).Select(g => $"{g.Key} {g.Sum(x => x.Value)}")));
            }
            Assert.False(mit.W.Pleite.Pleite);
            Assert.Equal(0, mit.Einstuerze);
        }
        // Der Turm des Testspielers ist im 3. Jahr oft voll. Deshalb zählt, was die neuen Gäste bringen, wenn ein Zimmer frei ist.
        double jeGast = zimmergeld / eingecheckt, tage = preis / ((mitSumme - ohneSumme) / 28 * jeGast);
        _aus.WriteLine($"Start gesamt: Ankünfte × {mitSumme / ohneSumme:0.00}, {jeGast:0} € je Gast, mit freien Zimmern bezahlt nach {tage:0} Tagen");
        Assert.InRange(mitSumme / ohneSumme, 1.05, 1.35);
        Assert.InRange(tage, 14, 84); // mindestens zwei Wochen, höchstens drei Spieljahre
    }

    [Fact]
    public void Prueffall105_Drei_Spieljahre_Turm_im_dritten_Jahr() // mit Spezialisierung zugleich Prüffall 132
    {
        for (int sz = 1; sz <= 6; sz++)
        {
            var l = Spielen(sz);
            var w = l.W;
            var zimmer = w.Raumplan.Raeume.Where(r => r.ArtId.StartsWith("zimmer") && !r.ImBau).ToList();
            int hoechstes = w.Raumplan.Raeume.Where(r => !r.ImBau).Max(r => r.Stockwerk);
            var j1 = l.Tage[27];
            _aus.WriteLine($"Start {sz}: Jahr 1 Zimmer {j1.Zimmer}, Kasse {j1.Konto:0} € | nach 3 Jahren Zimmer {zimmer.Count}, höchstes Stockwerk {hoechstes}, " +
                $"Aufzug ab Tag {l.AufzugTag}, Kasse {w.Kasse.Kontostand:0} € (tiefster {l.Tiefster:0}), Ruf {l.Tage[^1].Ruf:0.0}, Einstürze {l.Einstuerze}, " +
                $"belegt Ø Jahr 3 {l.Tage.Skip(56).Average(t => (double)t.Belegt):0.0}, letzte 7 Tage {l.Tage.TakeLast(7).Average(t => (double)t.Belegt):0.0}, " +
                $"oben belegt {zimmer.Count(r => r.Stockwerk >= 2 && w.Gaeste.BelegteZimmer.Contains(r.Id))}/{zimmer.Count(r => r.Stockwerk >= 2)}, " +
                $"Forschung E1 {w.Forschung.Erforscht("elektrik1")} A1 {w.Forschung.Erforscht("aufzug1")}");
            var fehlt = Bauliste09().FirstOrDefault(b => !w.Raumplan.Raeume.Any(r => r.ArtId == b.Art && r.VonM == b.Von && r.Stockwerk == b.Stock));
            _aus.WriteLine($"   nächstes: {fehlt}, Angebot {w.Raumbau.Anbieten(fehlt.Art, fehlt.Von, fehlt.Bis, fehlt.Stock).GesamtEuro:0} €, erlaubt {Erlaubt(w, fehlt.Art)}, Strom {w.Versorgung.Gesamtleistung(Uprise.Core.Versorgung.Medium.Strom):0} kW, " +
                "Einstürze: " + string.Join(" ", w.Raumplan.Raeume.Where(r => r.Kaputt).Select(r => $"{r.ArtId}:{r.VonM}-{r.BisM}/S{r.Stockwerk}")) + $" Bilanz/Tag J1 {l.Tage.Take(28).Average(t => t.Bilanz):0} J2 {l.Tage.Skip(28).Take(28).Average(t => t.Bilanz):0} J3 {l.Tage.Skip(56).Average(t => t.Bilanz):0}, Zimmer S2 kostet {w.Raumbau.Anbieten("zimmer_einfach", 26, 29, 2).GesamtEuro:0} € (möglich {w.Raumbau.Anbieten("zimmer_einfach", 26, 29, 2).Moeglich}), Bad S2 {w.Raumbau.Anbieten("gemeinschaftsbad", 20, 23, 2).GesamtEuro:0} €" + $" Aufgerüstet-Ausgaben {-w.Kasse.Buchungen.Where(b => b.Text.Contains("ufrüst")).Sum(b => b.Betrag):0} €");
            _aus.WriteLine("   Weitergezogen: " + string.Join("; ", w.Gaeste.Weitergezogen.Select(e => $"{e.Key} {e.Value}")) + $" | Park {w.Aussenanlagen.Stellplaetze}, Halt {w.Aussenanlagen.HaltestelleStufe}");
            foreach (var b in Bericht) _aus.WriteLine("   " + b);
            _aus.WriteLine("   Aufzüge: " + string.Join(" ", w.Raumplan.Wege.Aufzuege.Select(a => $"{a.VonStockwerk}-{a.BisStockwerk}")));
            // Paket Spezialisierung (Prüffall 132): welches Profil hat der Testspieler am Ende?
            _aus.WriteLine($"   Profil: {w.Profil.Profil?.Name ?? "keins"} {w.Profil.StufenName}, Rucksack {w.Profil.Anteil("rucksack"):P0}, Ø Zimmer {w.Profil.ZimmerSchnitt:0.0}");
            Bericht.Clear();
            if (sz == 1)
                foreach (var g in w.Kasse.Buchungen.Where(b => b.Tag > 28).GroupBy(b => b.Gruppe))
                    _aus.WriteLine($"   J2 {g.Key}: {g.Sum(b => b.Betrag):0} €  [{string.Join("; ", g.GroupBy(b => System.Text.RegularExpressions.Regex.Replace(b.Text, @"\d+", "#")).Select(t => $"{t.Key} {t.Sum(b => b.Betrag):0}").Take(8))}]");
            // Norman R25 (17.12.2026): Der kleine Turm ist ein Ziel fürs 3. Spieljahr. Nach drei Jahren: nicht pleite, kein
            // Einsturz, ein fahrender Aufzug und Bauten bis mindestens zum 3. Stock (Bericht docs/Leyla_Inhalt/Balance_Stufe_0_9.md).
            Assert.False(w.Pleite.Pleite, $"Start {sz}: pleite");
            Assert.Equal(0, l.Einstuerze);
            Assert.NotEmpty(w.Raumplan.Wege.Aufzuege);
            Assert.True(hoechstes >= 3, $"Start {sz}: nur bis Stockwerk {hoechstes}");
            // Stufe 0.9b (R27, Norman 19.12.2026): Mit Turm-Gästen und Parkplatz sind im 3. Jahr mehr als die alten ≈ 7 Zimmer belegt.
            double belegt = l.Tage.Skip(56).Average(t => (double)t.Belegt);
            // Paket Wetter (Bauplan Prüffall 127): Wetter darf die Belegung um höchstens 5 % senken (8,5 → 8,0).
            Assert.True(belegt >= 8.0, $"Start {sz}: nur {belegt:0.0} Zimmer belegt");
        }
    }
}
