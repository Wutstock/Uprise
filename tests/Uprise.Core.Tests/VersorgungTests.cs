using Uprise.Core;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.5, Teil A: Netz, Anschluss, Lastrechnung, Ueberlast (Prueffaelle 49–52, 59).</summary>
// Fall 59 misst Zeit: läuft allein, nicht neben anderen Testklassen (sonst zu langsam auf vollem Prüfrechner).
[Collection(Zeitmessung.Name)]
public class VersorgungTests
{
    private static readonly Leitungsregeln Regeln = Leitungsregeln.Standard();
    private static Punkt P(double x, double y) => Punkt.AusMetern(x, y);
    private static Leitung L(int id, string mat, (double, double) a, (double, double) b, bool fertig = true) =>
        Leitung.Gerade(id, Regeln[mat].Medium, mat, P(a.Item1, a.Item2), P(b.Item1, b.Item2), fertig: fertig);

    private static Lastergebnis Rechne(Medium m, IEnumerable<Leitung> leitungen, double haus, params Raum[] raeume) =>
        RechneMit(m, 1.5, leitungen, haus, raeume);

    private static Lastergebnis RechneMit(Medium m, double bedarf, IEnumerable<Leitung> leitungen, double haus, params Raum[] raeume)
    {
        var liste = leitungen.ToList();
        var verbraucher = raeume.Select(r => new Verbraucher(r.Id, Anschlusspruefung.Anschlusspunkte(r, 3, liste), bedarf)).ToList();
        return Lastrechnung.Rechne(m, liste, P(0, 3), haus, Regeln.Kapazitaet, verbraucher);
    }

    [Fact]
    public void Daten_Leitungen_aus_der_Datei()
    {
        Assert.Equal(12, Regeln["kupfer_duenn"].Kapazitaet); // = Hausanschluss, je Decke nur ein Kabel (T-97)
        Assert.Equal(Medium.Wasser, Regeln["blei"].Medium);
        Assert.False(Regeln["blei"].Kaufbar);
        Assert.Equal(4, Regeln.PlatzDecke);
    }

    [Fact]
    public void Fall49_Anschluss_ueber_unter_neben_und_nur_mit_Verbindung_zum_Hausanschluss()
    {
        var raum = new Raum(1, "zimmer_einfach", 4, 8, 0);
        var oben = L(1, "kupfer_duenn", (0, 3), (10, 3));
        Assert.Single(Anschlusspruefung.Anschlusspunkte(raum, 3, new[] { oben }));
        var seite = L(2, "kupfer_duenn", (8, 0), (8, 3));
        Assert.Single(Anschlusspruefung.Anschlusspunkte(raum, 3, new[] { seite }));
        var zuKurz = L(3, "kupfer_duenn", (7.5, 3), (12, 3)); // nur 0,5 m ueber dem Raum
        Assert.Empty(Anschlusspruefung.Anschlusspunkte(raum, 3, new[] { zuKurz }));
        Assert.Empty(Anschlusspruefung.Anschlusspunkte(raum, 3, new[] { L(4, "kupfer_duenn", (0, 3), (10, 3), fertig: false) }));

        Assert.True(Rechne(Medium.Strom, new[] { oben }, 10, raum).Angeschlossen(1));
        var getrennt = L(5, "kupfer_duenn", (3, 3), (10, 3)); // beruehrt den Hausanschluss bei 0 m nicht
        var e = Rechne(Medium.Strom, new[] { getrennt }, 10, raum);
        Assert.False(e.Angeschlossen(1));
        Assert.Equal(0, e.Anteil[1]);
    }

    [Fact]
    public void Fall50_Last_ist_Summe_dahinter_kuerzester_Weg_Hausanschluss_zaehlt()
    {
        // Hauptleitung 0–20 m bei 3 m, zwei Raeume darunter; Abzweig senkrecht nach oben in den 1. Stock.
        var haupt = L(1, "kupfer_duenn", (0, 3), (20, 3));
        var hoch = L(2, "kupfer_duenn", (20, 3), (20, 9));
        var a = new Raum(1, "zimmer_einfach", 2, 6, 0);
        var b = new Raum(2, "zimmer_einfach", 12, 16, 0);
        var c = new Raum(3, "zimmer_einfach", 16, 20, 2); // rechte Wand bei 20 m im 2. Stock
        var e = Rechne(Medium.Strom, new[] { haupt, hoch }, 10, a, b, c);
        Assert.Equal(4.5, e.Last[1], 6);
        Assert.Equal(1.5, e.Last[2], 6);
        Assert.Equal(4.5, e.HausanschlussLast, 6);
        Assert.Equal(4.5 / Regeln["kupfer_duenn"].Kapazitaet, e.Auslastung[1], 6);
        Assert.DoesNotContain(1, e.Ueberlastet);
        var d = new Raum(4, "zimmer_einfach", 6, 10, 0); // vier Räume mit je 3,5 kW: 14 kW auf 12 kW
        Assert.Contains(1, RechneMit(Medium.Strom, 3.5, new[] { haupt, hoch }, 20, a, b, c, d).Ueberlastet);

        // Ring: zweiter Weg ist laenger und traegt nichts.
        var ringOben = L(3, "kupfer_duenn", (0, 3), (0, 9));
        var ringQuer = L(4, "kupfer_duenn", (0, 9), (20, 9));
        var r = Rechne(Medium.Strom, new[] { haupt, hoch, ringOben, ringQuer }, 10, c);
        Assert.Equal(1.5, r.Last[1], 6); // unten herum: 20 m + 4,5 m
        Assert.Equal(0, r.Last[4], 6); // oben herum waere 6 m + 20 m + 1,5 m

        Assert.Contains(Lastergebnis.HausanschlussId, Rechne(Medium.Strom, new[] { haupt, hoch }, 4, a, b, c).Ueberlastet);
    }

    [Fact]
    public void Fall51_Sicherung_raus_nimmt_den_Raeumen_dahinter_den_Strom()
    {
        var haupt = L(1, "kupfer_duenn", (0, 3), (8, 3));
        var weiter = L(2, "kupfer_duenn", (8, 3), (20, 3));
        var vorn = new Raum(1, "zimmer_einfach", 2, 6, 0);
        var hinten = new Raum(2, "zimmer_einfach", 12, 16, 0);
        var liste = new[] { haupt, weiter };
        var v = new[] { vorn, hinten }.Select(r => new Verbraucher(r.Id, Anschlusspruefung.Anschlusspunkte(r, 3, liste), 1.5)).ToList();
        var e = Lastrechnung.Rechne(Medium.Strom, liste, P(0, 3), 10, Regeln.Kapazitaet, v, new HashSet<int> { 2 });
        Assert.Equal(1, e.Anteil[1]);
        Assert.Equal(0, e.Anteil[2]);
        Assert.Empty(e.Ueberlastet); // Last passt: einschalten darf man
    }

    [Fact]
    public void Fall52_Wasser_troepfelt_bei_Ueberlast()
    {
        var rohr = L(1, "verzinkt", (0, 3), (20, 3)); // 60 l/min
        var raum = new Raum(1, "zimmer_einfach", 2, 6, 0);
        var liste = new[] { rohr };
        var v = new List<Verbraucher> { new(1, Anschlusspruefung.Anschlusspunkte(raum, 3, liste), 90) };
        var e = Lastrechnung.Rechne(Medium.Wasser, liste, P(0, 3), 150, Regeln.Kapazitaet, v);
        Assert.Equal(60.0 / 90, e.Anteil[1], 6); // 150 % Last → 67 %
        Assert.Contains(1, e.Ueberlastet);
    }

    [Fact]
    public void Fall59_Lastrechnung_mit_1000_Stuecken_schnell()
    {
        var leitungen = new List<Leitung>();
        var raeume = new List<Verbraucher>();
        int id = 1;
        for (int s = 0; s < 20; s++)
        {
            int y = (s + 1) * 3;
            leitungen.Add(L(id++, "kupfer_dick", (0, y - 3), (0, y)));
            for (int x = 0; x < 49; x++) leitungen.Add(L(id++, "kupfer_dick", (x, y), (x + 1, y)));
            for (int r = 0; r < 12; r++)
                raeume.Add(new Verbraucher(s * 100 + r, new[] { new Anschluss(P(r * 4 + 2, y), 0) }, 1));
        }
        Lastrechnung.Rechne(Medium.Strom, leitungen, P(0, 0), 1000, Regeln.Kapazitaet, raeume); // aufwaermen
        Lastergebnis e = null!;
        long besteMs = long.MaxValue;
        for (int lauf = 0; lauf < 5; lauf++) // bester von 5 Laeufen, damit ein voller Pruefrechner nicht stoert
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            e = Lastrechnung.Rechne(Medium.Strom, leitungen, P(0, 0), 1000, Regeln.Kapazitaet, raeume);
            besteMs = Math.Min(besteMs, uhr.ElapsedMilliseconds);
        }
        Assert.True(leitungen.Count >= 1000);
        Assert.Equal(240, e.AnzahlAngeschlossen);
        Assert.True(besteMs < 10, $"{besteMs} ms"); // Ziel 5 ms, doppelt Spielraum fuer volle Pruefrechner 
    }
}
