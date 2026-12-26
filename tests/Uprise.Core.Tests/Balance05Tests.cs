using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Bauplan 0.5, Prueffall 60 (Teil F, Leyla): der „ordentliche Spieler“ aus 0.4 spielt das erste Jahr jetzt mit echter
/// Versorgung. Er legt Leitungen fuer neue Raeume, forscht Elektrik 1 und Sanitaer 1, baut danach dicke Leitungen und den
/// groesseren Hausanschluss, setzt vor dem Herbst Oefen ein und stellt einen zweiten Hausmeister ein, wenn Oefen kalt bleiben.
/// </summary>
public class Balance05Tests
{
    private readonly ITestOutputHelper _aus;

    public Balance05Tests(ITestOutputHelper aus) => _aus = aus;

    /// <summary>Spielweise des ordentlichen Spielers fuer Leitungen, Anschluss und Oefen (laeuft nach jedem Spieltag).</summary>
    internal sealed class Versorger
    {
        /// <summary>Wie viel nach einer Ausgabe mindestens in der Kasse bleiben soll (wie beim Bauen in 0.4).</summary>
        private const double Polster = 100;

        private readonly Spielwelt _w;
        private readonly HashSet<Medium> _umgebaut = new();

        public Versorger(Spielwelt w) => _w = w;

        public double LeitungsEuro { get; private set; }

        public List<string> Protokoll { get; } = new();

        /// <summary>Neuen Raum nur bauen, wenn der Hausanschluss Strom und Wasser dafuer noch hat (inklusive Baustellen).</summary>
        public bool BauenErlaubt(string art)
        {
            foreach (var m in new[] { Medium.Strom, Medium.Wasser })
            {
                double bedarf = _w.Raumplan.Raeume.Where(r => !r.Kaputt).Sum(r => _w.Versorgung.Regeln.Bedarf(r.ArtId, m))
                    + _w.Versorgung.Regeln.Bedarf(art, m);
                double grenze = m == Medium.Wasser ? 2 : 1; // Wasser darf troepfeln (ab 50 % gilt es als da)
                if (bedarf > _w.Versorgung.Haus.Kapazitaet(m) * grenze)
                {
                    if (Protokoll.Count < 3) Protokoll.Add($"Tag {_w.Kalender.Tag}: {art} gesperrt, {m} {bedarf:0.#} > {_w.Versorgung.Haus.Kapazitaet(m) * grenze}");
                    return false;
                }
            }
            return true;
        }

        private int DeckeY => Raster.StockwerkMeter * Punkt.ViertelJeMeter;

        private Punkt Haus => _w.Versorgung.Haus.Ort;

        private int MotelEnde => (_w.Start.MotelLinksM + _w.Start.MotelBreiteM) * Punkt.ViertelJeMeter;

        /// <summary>Rechte Kante der fertigen Raeume im Erdgeschoss (dort liegt die Decke, in der die Leitungen laufen).</summary>
        private int RechtsEnde => _w.Raumplan.Raeume.Where(r => r.Stockwerk == 0 && !r.ImBau).Select(r => r.BisM * Punkt.ViertelJeMeter)
            .DefaultIfEmpty(MotelEnde).Max();

        private bool Leisten(double euro) => _w.Kasse.Kontostand - euro >= Polster;

        public void Tag(int tag)
        {
            if (tag == 0)
            {
                Start();
                return;
            }
            Anschluss(Medium.Strom);
            Anschluss(Medium.Wasser);
            foreach (var (m, f) in new[] { (Medium.Strom, "elektrik1"), (Medium.Wasser, "sanitaer1") })
                if (!_umgebaut.Contains(m) && _w.Forschung.Erforscht(f) && _w.Versorgung.Ergebnis(m).Ueberlastet.Count > 0) Umbauen(m);
            Verlaengern();
            if (tag >= 10) Oefen();
            if (Heizung.Heizzeit(_w.Kalender.Jahreszeit) && _w.Heizung.Kalt.Count > 0 && _w.Personal.Anzahl("hausmeister") < 2
                && _w.Personal.Bewerber.FirstOrDefault(b => b.Rolle == "hausmeister") is { } h)
                _w.Personal.Einstellen(h.Id, out _);
        }

        /// <summary>Tag 1: Bleirohr gegen Eisenrohr tauschen (sonst troepfelt alles dahinter) und Elektrik 1 einreihen.</summary>
        private void Start()
        {
            foreach (var l in _w.Leitungen.Alle.Where(l => l.MaterialId == "blei").ToList()) _w.LeitungAbreissen(l.Id);
            Legen("verzinkt", Haus, Haus with { X = MotelEnde });
        }

        private void Anschluss(Medium m)
        {
            var e = _w.Versorgung.Ergebnis(m);
            bool eng = e.HausanschlussAuslastung > 0.7 || e.Ueberlastet.Count > 0;
            string id = m == Medium.Strom ? "elektrik1" : "sanitaer1";
            if (eng && !_w.Forschung.Erforscht(id) && !_w.Forschung.Schlange.Contains(id)
                && _w.Forschung.Regeln.Finde(id) is { } p && Leisten(p.Euro + 200))
                _w.Forschung.Einreihen(id, out string? _);
            var naechste = _w.Versorgung.Haus.NaechsteStufe(m);
            if (naechste is null || naechste.Forschung is { } f && !_w.Forschung.Erforscht(f)) return;
            bool knapp = e.HausanschlussAuslastung > 0.8 || _w.Versorgung.SicherungRaus.Contains(Lastergebnis.HausanschlussId);
            if (knapp && Leisten(naechste.Preis)) _w.Versorgung.Haus.Vergroessern(m, _w.Kasse, _w.Forschung.Erforscht, out _);
        }

        /// <summary>Nach der Forschung: Leitungen des Mediums raus, ein dicker Strang bis ganz rechts (je Decke nur einer, T-97).</summary>
        private void Umbauen(Medium m)
        {
            int rechts = RechtsEnde;
            string dick = m == Medium.Strom ? "kupfer_dick" : "verzinkt_dick";
            double kosten = (rechts - Haus.X) / (double)Punkt.ViertelJeMeter * _w.Leitungen.Regeln[dick].PreisJeMeter;
            if (!Leisten(kosten)) return;
            foreach (var l in _w.Leitungen.Alle.Where(l => l.Medium == m && l.Start.Y == DeckeY && !l.IstSenkrecht).ToList()) _w.LeitungAbreissen(l.Id);
            Legen(dick, Haus, Haus with { X = rechts });
            _umgebaut.Add(m);
        }

        /// <summary>Den Strang bis an den letzten fertigen Raum verlaengern (je Decke nur einer je Art, T-97).</summary>
        private void Verlaengern()
        {
            int rechts = RechtsEnde;
            foreach (var m in new[] { Medium.Strom, Medium.Wasser })
            {
                var liste = _w.Leitungen.Alle.Where(l => l.Medium == m && l.Start.Y == DeckeY && !l.IstSenkrecht).ToList();
                int ende = liste.Select(l => l.Ende.X).DefaultIfEmpty(Haus.X).Max();
                if (ende >= rechts) continue;
                bool umgebaut = _umgebaut.Contains(m);
                string material = umgebaut ? (m == Medium.Strom ? "kupfer_dick" : "verzinkt_dick") : m == Medium.Strom ? "kupfer_duenn" : "verzinkt";
                Legen(material, Haus with { X = ende }, Haus with { X = rechts });
            }
        }

        private void Legen(string material, Punkt a, Punkt b)
        {
            var l = _w.Leitungen.Pruefen(material, a, b, out var grund);
            if (l is null) Protokoll.Add($"Tag {_w.Kalender.Tag}: {material} {a.XMeter}-{b.XMeter} geht nicht: {grund}");
            if (l is null || !Leisten(_w.Leitungen.Preis(l))) return;
            double preis = _w.Leitungen.Preis(l);
            if (_w.Baufirma.Leitung(material, a, b, out _) is not null) LeitungsEuro += preis;
        }

        private void Oefen()
        {
            foreach (var r in _w.Raumplan.Raeume.Where(r => !r.Ofen && r.Heizkoerper == Heizkoerper.Keiner && _w.Heizung.BrauchtWaerme(r.ArtId)).ToList())
                if (Leisten(_w.Heizung.Regeln.EinbauEuro)) _w.Baufirma.Ofen(r.Id, _w.Heizung.Regeln, out _);
        }
    }

    [Fact]
    public void Fall60_Ordentlicher_Spieler_mit_Leitungen_und_Oefen_ueber_ein_Jahr()
    {
        var ergebnisse = new List<(Spielwelt W, double Leitungen, double Bau)>();
        for (int startzahl = 1; startzahl <= 6; startzahl++)
        {
            var w = SpielsimulationTests.Motel(startzahl);
            var v = new Versorger(w);
            var tage = SpielsimulationTests.ErstesJahrSpielen(w, (_, _) => { }, dritteKraft: false, vorTag: (tag, _) => v.Tag(tag), bauenErlaubt: v.BauenErlaubt);
            double bau = -w.Kasse.Buchungen.Where(b => b.Gruppe == Geld.Buchungsgruppe.Bau && b.Betrag < 0).Sum(b => b.Betrag);
            ergebnisse.Add((w, v.LeitungsEuro, bau));
            var winter = tage.Where(t => t.Jahreszeit == nameof(Jahreszeit.Winter)).ToList();
            _aus.WriteLine($"Start {startzahl}: Zimmer {tage[^1].Zimmer}, Kasse {w.Kasse.Kontostand:0} €, Leitungen {v.LeitungsEuro:0} € von Bau {bau:0} €, " +
                $"Mauerwerk {w.Forschung.Erforscht("mauerwerk")}, E1 {w.Forschung.Erforscht("elektrik1")}, S1 {w.Forschung.Erforscht("sanitaer1")}, " +
                $"Hausmeister {w.Personal.Anzahl("hausmeister")}, Winter-Belegung {winter.Average(t => t.Belegt):0.0}, " +
                $"unversorgt {w.Raumplan.Raeume.Count(r => r.Benutzbar && !w.Gaeste.Versorgt(r))}");
        }
        foreach (var (w, leitungen, bau) in ergebnisse)
        {
            Assert.InRange(w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau), 7, 12); // Z4 aus 0.4; R17-1 (Norman 12.12.2026): schnellere Forschung → Mauerwerk früher, Räume teurer; Startzahl 1 kommt auf 7 Zimmer.
            Assert.True(w.Forschung.Erforscht("mauerwerk"));
            Assert.False(w.Pleite.Pleite); // Winter ohne Pleite
            // Ziel 0.5: Leitungen höchstens 10 % vom Bau. Seit R17-1 kommt Elektrik 1 oft schon im ersten Jahr, dann baut der
            // Spieler auf dicke Kabel um (gewollte Investition): mit Umbau höchstens 15 %. Seit 0.9 (Teil G, Bauliste mit Treppe im
            // EG) ist der 1. Stock erreichbar und braucht eigene Leitungen: dann auch ohne Umbau bis 15 % (Kabelanteil R17).
            double grenze = 0.15;
            Assert.True(leitungen <= grenze * bau, $"Leitungen {leitungen:0} € > {grenze:P0} von {bau:0} €");
        }
    }
}
