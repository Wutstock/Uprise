using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>
/// Balance im Hochhaus (Paket Hochbau, R45-1): fertige Stahltürme mit 5, 10, 16 und 26 Stockwerken, zwei Spieljahre mit Wetter und Wind.
/// Vereinfachung: Alles ist erforscht, Strom und Wasser reichen und kosten die Pauschale; gemessen werden Gäste, Personal und Gewinn.
/// </summary>
public class Balance12Tests
{
    private const int Von = 15, Breite = 15, Feld = 3, Jahr = 28;
    private readonly ITestOutputHelper _aus;

    public Balance12Tests(ITestOutputHelper aus) => _aus = aus;

    private sealed record Lauf(int Stock, int Zimmer, double Belegt, double Ueberschuss, double Baupreis, int Rezeption, int Hausmeister, int Einstuerze);

    private static double Bauen(Spielwelt w, int stockwerke)
    {
        double preis = 0;
        void Teil(BauteilArt art, string material, double x1, double y1, double x2, double y2, int tiefe = 0)
        {
            var b = w.Bauwerk.Hinzufuegen(art, material, Punkt.AusMetern(x1, y1), Punkt.AusMetern(x2, y2), out string? grund, tiefe);
            Assert.True(b is not null, grund);
            preis += w.Bauwerk.Katalog.Berechne(b!).PreisEuro;
        }
        void Stuetze(int x, int k, string material)
        {
            // Die rechte Außenstütze des Startmotels steht schon; der Spieler wertet sie auf.
            if (w.Bauwerk.Bauteile.FirstOrDefault(b => b.Art == BauteilArt.Stuetze && b.Start == Punkt.AusMetern(x, 3 * k)) is { } alt) w.Bauwerk.Entfernen(alt.Id);
            Teil(BauteilArt.Stuetze, material, x, 3 * k, x, 3 * k + 3);
        }
        void Raum(string art, int von, int bis, int k)
        {
            var r = w.Raumplan.Einrichten(art, von, bis, k, out string? grund, imBau: true);
            Assert.True(r is not null, $"{art} S{k}: {grund}");
            w.Raumplan.Fertigstellen(r!.Id);
            preis += w.Raumplan.Katalog[art].AusbauEuro;
        }
        Teil(BauteilArt.Fundament, "stahlbeton", Von, 0, Von + Breite, 0, 3);
        for (int k = 0; k < stockwerke; k++)
        {
            for (int x = Von; x <= Von + Breite; x += Feld) Stuetze(x, k, stockwerke - k > 8 ? "stahl_stark" : "stahl");
            Teil(BauteilArt.Decke, "stahl", Von, 3 * k + 3, Von + Breite, 3 * k + 3);
            if (stockwerke > 8) Teil(BauteilArt.Windverband, "stahl", Von + 2 * Feld, 3 * k, Von + 3 * Feld, 3 * k + 3);
            Raum("treppe", 27, 29, k);
            Raum("aufzug", 29, 30, k);
            for (int x = Von; x < 27; x += Feld) Raum(x == 21 && k % 2 == 0 ? "gemeinschaftsbad" : "zimmer_einfach", x, x + Feld, k);
        }
        return preis;
    }

    private Lauf Spielen(int stockwerke)
    {
        var w = SpielsimulationTests.Motel(3, wetter: true);
        w.Forschung.AllesFrei = true;
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Probe", 100_000);
        w.Aussenanlagen.HaltestelleBauen(out _);
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        double preis = Bauen(w, stockwerke);
        w.Gaeste.Versorgt = _ => true;
        Stammpersonal(w);
        w.Betriebskosten.Versorgung = null;
        int einstuerze = 0;
        w.Bauwerk.Eingestuerzt += () => einstuerze++;
        double belegt = 0;
        for (int tag = 1; tag <= 2 * Jahr; tag++)
        {
            Einstellen(w);
            w.Zeit.Voranschreiten(20);
            if (w.Schnee.HoeheCm >= 5) w.Schnee.Raeumen(w.Kasse, out _);
            foreach (var r in w.Raumplan.Raeume.Where(r => r.Zustand < 0.5).ToList()) w.Instandhaltung.Reparieren(r, out _);
            if (tag > Jahr) belegt += w.Gaeste.BelegteZimmer.Count / (double)Jahr;
            if (Environment.GetEnvironmentVariable("HOCHHAUS_TAGE") is not null && tag % 7 == 0)
                _aus.WriteLine($"{stockwerke} St. T{tag}: Gäste {w.Gaeste.Gaeste.Count}, Ankünfte {w.Gaeste.Ankuenfte.Count}, Rez {w.Personal.Anzahl("rezeption")}, weiter: {string.Join(", ", w.Gaeste.Weitergezogen.Select(g => $"{g.Key} {g.Value}"))}");
            SpielsimulationTests.BisMitternacht(w);
        }
        double gewinn = w.Kasse.Buchungen.Where(b => b.Tag > Jahr && b.Gruppe is not (Buchungsgruppe.Bau or Buchungsgruppe.Forschung or Buchungsgruppe.Finanzierung)).Sum(b => b.Betrag);
        return new Lauf(stockwerke, w.Gaeste.ZimmerAnzahl, belegt, gewinn, preis, w.Personal.Anzahl("rezeption"), w.Personal.Anzahl("hausmeister"), einstuerze);
    }

    /// <summary>Das Haus ist mit seinem Personal gewachsen: Zu Beginn sind genug Kräfte da, danach kommen nur die normalen Bewerber.</summary>
    internal static void Stammpersonal(Spielwelt w)
    {
        foreach (var (rolle, arbeit) in new[] { ("rezeption", 0.8 * w.Gaeste.ZimmerAnzahl), ("hausmeister", (double)w.Raumplan.Raeume.Count()) })
            while (w.Personal.Anzahl(rolle) * w.Personal.Regeln.StimmungArbeit[rolle] < arbeit)
            {
                w.Personal.BewerberDazu(rolle, w.Kalender);
                Assert.True(w.Personal.Einstellen(w.Personal.Bewerber.Last().Id, out string? grund, w.Kalender.Tag), grund);
            }
    }

    internal static void Einstellen(Spielwelt w)
    {
        var p = w.Personal;
        foreach (string rolle in new[] { "rezeption", "hausmeister" })
        {
            double arbeit = rolle == "hausmeister" ? w.Raumplan.Raeume.Count() : Math.Max(w.Gaeste.Gaeste.Count, w.Gaeste.Ankuenfte.Count);
            while (arbeit > 0.9 * p.Regeln.StimmungArbeit[rolle] * p.Anzahl(rolle) && p.Bewerber.FirstOrDefault(b => b.Rolle == rolle) is { } neu)
                if (!p.Einstellen(neu.Id, out _, w.Kalender.Tag)) break;
        }
    }

    [Fact]
    public void Prueffall248_Hoeher_bauen_lohnt_sich_und_haelt_dem_Wind_stand()
    {
        // HOCHHAUS_TAGE=1 misst alle vier Höhen mit Wochenprotokoll (rund 2 Minuten); im normalen Lauf reichen zwei.
        int[] hoehen = Environment.GetEnvironmentVariable("HOCHHAUS_TAGE") is null ? new[] { 10, 16 } : new[] { 5, 10, 16, 26 };
        var laeufe = hoehen.AsParallel().AsOrdered().Select(Spielen).ToList();
        foreach (var l in laeufe) _aus.WriteLine(l.ToString());
        Assert.All(laeufe, l => Assert.Equal(0, l.Einstuerze));
        // Gemessen 31.12.2026: 5/10/16/26 Stockwerke = 1.200/9.600/18.200/32.700 € im Jahr. Jeder höhere Turm verdient mehr und ist gut belegt.
        Assert.All(laeufe.Zip(laeufe.Skip(1)), p => Assert.True(p.Second.Ueberschuss > p.First.Ueberschuss + 3000, $"{p.First} und {p.Second}"));
        Assert.All(laeufe.Where(l => l.Stock >= 10), l => Assert.True(l.Belegt > 0.65 * l.Zimmer, l.ToString()));
    }
}
