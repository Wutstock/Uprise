using Uprise.Core;
using Uprise.Core.Statik;
using Xunit.Abstractions;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Prueffaelle aus Designreferenz 14 und Bauplan 0.2, Abschnitt 6, gegen Handrechnung.</summary>
public class StatikTests
{
    private const double G = Statikrechnung.Erdbeschleunigung;
    private static readonly Materialkatalog Katalog = Materialkatalog.Standard();
    private readonly ITestOutputHelper _ausgabe;

    public StatikTests(ITestOutputHelper ausgabe) => _ausgabe = ausgabe;

    /// <summary>Baut eine Liste von Teilen ohne Baugelaende-Grenzen (fuer hohe Tuerme).</summary>
    private sealed class Bau
    {
        public readonly List<Bauteil> Teile = new();
        public readonly List<Testlast> Lasten = new();

        public Bauteil Teil(BauteilArt art, string mat, double x1, double y1, double x2, double y2)
        {
            var (s, e) = Bauwerk.Ordnen(M(x1, y1), M(x2, y2));
            var t = new Bauteil(Teile.Count + 1, art, mat, s, e);
            Teile.Add(t);
            return t;
        }

        public Bauteil Stuetze(string mat, double x, double y1, double y2) => Teil(BauteilArt.Stuetze, mat, x, y1, x, y2);
        public Bauteil Wand(string mat, double x, double y1, double y2) => Teil(BauteilArt.Wand, mat, x, y1, x, y2);
        public Bauteil Traeger(string mat, double x1, double x2, double y) => Teil(BauteilArt.Traeger, mat, x1, y, x2, y);
        public Bauteil Decke(string mat, double x1, double x2, double y) => Teil(BauteilArt.Decke, mat, x1, y, x2, y);
        public void Last(double x, double y, double tonnen) => Lasten.Add(new Testlast(Lasten.Count + 1, M(x, y), tonnen));

        /// <summary>Einsinken je Fusspunkt (X in Viertelmetern, Meter nach unten); null = nichts eingesunken.</summary>
        public Func<int, double>? Setzung { get; set; }

        public Statikergebnis Rechne()
        {
            var e = Statikrechnung.Berechne(Teile, Lasten, Katalog, Setzung);
            Assert.True(e.Berechnet, e.Fehler);
            return e;
        }

        public double GesamtlastKN() =>
            Teile.Where(t => t.IstSenkrecht || t.Start.Y > 0).Sum(t => Statikrechnung.LastJeMeterKN(t, Katalog) * t.LaengeMeter)
            + Lasten.Where(l => l.Ort.Y > 0).Sum(l => l.Tonnen * G);
    }

    private static double Gewicht(BauteilArt art, string mat) => Katalog.Berechne(art, mat, 1).GewichtKg * G / 1000;

    private static void Nah(double erwartet, double ist, double relativ = 0.01, double absolut = 1e-6) =>
        Assert.True(Math.Abs(erwartet - ist) <= Math.Max(absolut, relativ * Math.Abs(erwartet)),
            $"erwartet {erwartet:0.####}, ist {ist:0.####}");

    [Fact]
    public void Fall01_EineStuetzeMitLast_AllesKommtImBodenAn()
    {
        var bau = new Bau();
        var s = bau.Stuetze("stahlbeton", 0, 0, 3);
        bau.Last(0, 3, 5);
        var e = bau.Rechne();

        double erwartet = 5 * G + 3 * Gewicht(BauteilArt.Stuetze, "stahlbeton");
        Nah(erwartet, e.Bodenkraefte.Sum(b => b.KN));
        Nah(-erwartet, e.Fuer(s.Id)!.NormalkraftKN); // Druck am Fuss
        Assert.Single(e.Bodenkraefte);
    }

    [Fact]
    public void Fall02_ZweiStuetzen_JedeTraegtDieHaelfte()
    {
        var bau = new Bau();
        bau.Stuetze("stahl", 0, 0, 3);
        bau.Stuetze("stahl", 4, 0, 3);
        bau.Traeger("stahl", 0, 4, 3);
        bau.Last(2, 3, 5);
        var e = bau.Rechne();

        Assert.Equal(2, e.Bodenkraefte.Count);
        double gesamt = bau.GesamtlastKN();
        Nah(gesamt, e.Bodenkraefte.Sum(b => b.KN));
        Nah(gesamt / 2, e.Bodenkraefte[0].KN);
        Nah(gesamt / 2, e.Bodenkraefte[1].KN);
    }

    [Fact]
    public void Fall03_TraegerMitLastInDerMitte_WieImLehrbuch()
    {
        // Gleichgewicht, unabhaengig von der Steifigkeit der Stuetzen: M_Mitte + M_Rand = P·L/4 + w·L²/8.
        // Durchbiegung gegen die Sehne: P·L³/48EI + 5wL⁴/384EI − M_Rand·L²/8EI.
        var bau = new Bau();
        bau.Stuetze("stahl", 0, 0, 3);
        bau.Stuetze("stahl", 6, 0, 3);
        var t = bau.Traeger("stahl", 0, 6, 3);
        bau.Last(3, 3, 2);
        var e = bau.Rechne();

        double p = 2 * G, l = 6, w = Gewicht(BauteilArt.Traeger, "stahl");
        var q = Katalog["stahl"].QuerschnittFuer(BauteilArt.Traeger)!;
        double ei = Katalog["stahl"].EModulGPa * 1e6 * q.TraegheitM4;
        var rand = e.Schnitt(t.Id, 0)!.Value;
        var mitte = e.Schnitt(t.Id, 3)!.Value;
        var ende = e.Schnitt(t.Id, 6)!.Value;

        Nah(rand.M, ende.M); // symmetrisch
        Assert.True(rand.M < 0, "Am Rand haelt die Stuetze dagegen (negatives Moment).");
        Nah(p * l / 4 + w * l * l / 8, mitte.M - rand.M);
        double sehne = (rand.V + ende.V) / 2;
        double erwartet = p * l * l * l / (48 * ei) + 5 * w * Math.Pow(l, 4) / (384 * ei) + rand.M * l * l / (8 * ei);
        Nah(-erwartet, mitte.V - sehne);
        Nah(Math.Abs(mitte.V - sehne), e.Fuer(t.Id)!.DurchbiegungM, 0.02);
    }

    [Theory]
    [InlineData("holz")]
    [InlineData("stahl")]
    [InlineData("stahlbeton")]
    public void Fall04_Materialvergleich_RechnetFuerAlle(string mat)
    {
        var e = Rahmen(mat, 4).Rechne();
        Assert.All(e.Teile.Values, t => Assert.True(t.Auslastung > 0 && t.Auslastung < 1, $"Teil {t.Id}: {t.Auslastung:P0}"));
    }

    [Fact]
    public void Fall04_Materialvergleich_HolzAmStaerkstenStahlAmWenigsten()
    {
        double Decke(string mat) => Rahmen(mat, 4).Rechne().Fuer(3)!.Auslastung;
        double holz = Decke("holz"), stahl = Decke("stahl"), beton = Decke("stahlbeton");
        _ausgabe.WriteLine($"Decke 4 m: Holz {holz:P0}, Stahlbeton {beton:P0}, Stahl {stahl:P0}");
        Assert.True(holz > beton && beton > stahl);
    }

    [Fact]
    public void Fall05_Kragarm_MomentAmAuflagerWieImLehrbuch()
    {
        // Ueber der rechten Stuetze ist der Kragarm statisch bestimmt: M = P·a + w·a²/2.
        var bau = new Bau();
        bau.Stuetze("stahl", 0, 0, 3);
        bau.Stuetze("stahl", 4, 0, 3);
        var t = bau.Traeger("stahl", 0, 7, 3);
        bau.Last(7, 3, 1);
        var e = bau.Rechne();

        double a = 3, p = 1 * G, w = Gewicht(BauteilArt.Traeger, "stahl");
        var auflager = e.Schnitt(t.Id, 4.0001)!.Value; // Anfang des Kragarms, rechts der Stuetze
        Nah(-(p * a + w * a * a / 2), auflager.M);
        var spitze = e.Schnitt(t.Id, 7)!.Value;
        Nah(0, spitze.M, absolut: 1e-6);
        Assert.True(spitze.V < auflager.V, "Die Spitze haengt durch.");
        Nah(bau.GesamtlastKN(), e.Bodenkraefte.Sum(b => b.KN));
    }

    [Fact]
    public void Fall06_UeberlasteteStuetze_WirdUeber100Prozent_OhneAbsturz()
    {
        var bau = new Bau();
        var s = bau.Stuetze("holz", 0, 0, 3);
        bau.Last(0, 3, 40);
        var e = bau.Rechne();
        Assert.True(e.Fuer(s.Id)!.Auslastung > 1.0);
    }

    [Fact]
    public void Fall08_AsymmetrischerTurm_SchwereSeiteStaerkerAusgelastet()
    {
        var bau = new Bau();
        var links = bau.Stuetze("stahlbeton", 0, 0, 3);
        var rechts = bau.Stuetze("stahlbeton", 6, 0, 3);
        bau.Decke("stahlbeton", 0, 6, 3);
        bau.Stuetze("stahlbeton", 6, 3, 6);
        bau.Stuetze("stahlbeton", 3, 3, 6);
        bau.Decke("stahlbeton", 3, 6, 6);
        var e = bau.Rechne();
        Assert.True(-e.Fuer(rechts.Id)!.NormalkraftKN > -e.Fuer(links.Id)!.NormalkraftKN);
        Assert.True(e.Bodenkraefte[1].KN > e.Bodenkraefte[0].KN);
        Nah(bau.GesamtlastKN(), e.Bodenkraefte.Sum(b => b.KN));
    }

    [Fact]
    public void Fall13_MauerwerkUnterZug_ZeigtRiss()
    {
        // Langer Kragarm hebelt die linke Mauerwerksstuetze nach oben: Zug.
        var bau = new Bau();
        var mauer = bau.Stuetze("mauerwerk", 0, 0, 3);
        bau.Stuetze("stahl", 2, 0, 3);
        bau.Traeger("stahl", 0, 6, 3);
        bau.Last(6, 3, 5);
        var e = bau.Rechne();
        var m = e.Fuer(mauer.Id)!;
        Assert.True(m.NormalkraftKN > 0, "Mauerwerk wird gezogen.");
        Assert.True(m.Riss);
    }

    [Fact]
    public void Fall13_MauerwerkUnterDruck_OhneRiss()
    {
        var bau = new Bau();
        var mauer = bau.Wand("mauerwerk", 0, 0, 3);
        bau.Last(0, 3, 10);
        var e = bau.Rechne();
        Assert.False(e.Fuer(mauer.Id)!.Riss);
        Assert.True(e.Fuer(mauer.Id)!.Auslastung > 0);
    }

    [Fact]
    public void Fall14_Rechenfehler_GibtMeldungStattAbsturz()
    {
        string json = Materialkatalog.StandardJson()
            .Replace("\"eModulGPa\": 11", "\"eModulGPa\": 0");
        var kaputt = Materialkatalog.AusJson(json);
        var teile = new List<Bauteil> { new(1, BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3)) };
        var e = Statikrechnung.Berechne(teile, kaputt);
        Assert.False(e.Berechnet);
        Assert.Contains(1, e.FehlerTeile);
    }

    [Fact]
    public void Fall14_FehlendeWerte_GibtMeldungStattAbsturz()
    {
        var teile = new List<Bauteil> { new(1, BauteilArt.Stuetze, "gibtsnicht", M(0, 0), M(0, 3)) };
        var e = Statikrechnung.Berechne(teile, Katalog);
        Assert.False(e.Berechnet);
        Assert.NotNull(e.Fehler);
    }

    [Fact]
    public void AufMauerwerk_liegtDerTraegerGelenkig_WieImLehrbuch()
    {
        // Einfeldtraeger: am Auflager kein Moment, in der Mitte P·L/4 + w·L²/8, Durchbiegung P·L³/48EI + 5wL⁴/384EI.
        var bau = new Bau();
        bau.Stuetze("mauerwerk", 0, 0, 3);
        bau.Stuetze("mauerwerk", 6, 0, 3);
        var t = bau.Traeger("stahl", 0, 6, 3);
        bau.Last(3, 3, 2);
        var e = bau.Rechne();

        double p = 2 * G, l = 6, w = Gewicht(BauteilArt.Traeger, "stahl");
        double ei = Katalog["stahl"].EModulGPa * 1e6 * Katalog["stahl"].QuerschnittFuer(BauteilArt.Traeger)!.TraegheitM4;
        Nah(0, e.Schnitt(t.Id, 0)!.Value.M, absolut: 1e-6);
        Nah(0, e.Schnitt(t.Id, 6)!.Value.M, absolut: 1e-6);
        Nah(p * l / 4 + w * l * l / 8, e.Schnitt(t.Id, 3)!.Value.M);
        Nah(p * l * l * l / (48 * ei) + 5 * w * Math.Pow(l, 4) / (384 * ei), e.Fuer(t.Id)!.DurchbiegungM);
        Assert.All(e.Teile.Values, x => Assert.False(x.Riss));
    }

    [Fact]
    public void HaengendeTeileUndBodenTeile_WerdenNichtGerechnet()
    {
        var bau = new Bau();
        var boden = bau.Decke("stahlbeton", 0, 6, 0);
        var luft = bau.Traeger("holz", 10, 12, 5);
        bau.Stuetze("holz", 2, 0, 3);
        var e = bau.Rechne();
        Assert.True(e.Fuer(boden.Id)!.AufDemBoden);
        Assert.Null(e.Fuer(luft.Id));
    }

    [Fact]
    public void DurchlaufendeStuetze_TraegtDieDeckeMit()
    {
        var bau = new Bau();
        bau.Stuetze("stahl", 0, 0, 6);
        bau.Stuetze("stahl", 4, 0, 6);
        bau.Decke("stahl", 0, 4, 3); // haengt an den durchlaufenden Stuetzen
        var e = bau.Rechne();
        Nah(bau.GesamtlastKN(), e.Bodenkraefte.Sum(b => b.KN));
    }

    [Fact]
    public void Verformungslinie_FolgtDemBauteil()
    {
        var bau = new Bau();
        bau.Stuetze("holz", 0, 0, 3);
        bau.Stuetze("holz", 4, 0, 3);
        var d = bau.Decke("holz", 0, 4, 3);
        var e = bau.Rechne();
        var linie = e.VerformteLinie(d.Id, 0);
        Nah(0, linie[0].X);
        Nah(4, linie[^1].X);
        Assert.All(linie, p => Nah(3, p.Y));
        var gebogen = e.VerformteLinie(d.Id, 100);
        Assert.True(gebogen[gebogen.Count / 2].Y < 3);
    }

    // ---- Prueffaelle 11 und 12: Abgleich mit Zahlenpaket 3.1 ----

    /// <summary>Zwei Stuetzen (3 m) und eine Decke mit Nutzlast, alles aus einem Material.</summary>
    private static Bau Rahmen(string mat, double spannweite)
    {
        var bau = new Bau();
        bau.Stuetze(mat, 0, 0, 3);
        bau.Stuetze(mat, spannweite, 0, 3);
        bau.Decke(mat, 0, spannweite, 3);
        return bau;
    }

    [Theory]
    [InlineData("holz", 5)]
    [InlineData("stahlbeton", 10)]
    [InlineData("stahl", 12)]
    public void Fall11_Zielspannweite_DeckeKnappUnter100Prozent(string mat, double ziel)
    {
        double bei = Rahmen(mat, ziel).Rechne().Fuer(3)!.Auslastung;
        double weiter = Rahmen(mat, ziel + 1).Rechne().Fuer(3)!.Auslastung;
        _ausgabe.WriteLine($"{mat}: {ziel} m → {bei:P0}, {ziel + 1} m → {weiter:P0}");
        Assert.InRange(bei, 0.85, 1.0);
        Assert.True(weiter > 1.0);
    }

    /// <summary>Turm mit zwei Feldern zu 3 m (Stuetzen bei 0, 3, 6 m) und einer Decke je Stockwerk.</summary>
    private static int Stockwerke(string traegt, BauteilArt senkrecht, string decke)
    {
        for (int n = 1; n <= 40; n++)
        {
            var bau = new Bau();
            for (int s = 0; s < n; s++)
            {
                foreach (double x in new[] { 0.0, 3, 6 })
                    bau.Teil(senkrecht, traegt, x, 3 * s, x, 3 * s + 3);
                bau.Decke(decke, 0, 6, 3 * s + 3);
            }
            var e = bau.Rechne();
            if (e.Teile.Values.Any(t => t.Auslastung > 1.0)) return n - 1;
        }
        return 40;
    }

    [Theory]
    [InlineData("holz", BauteilArt.Stuetze, "holz", 3, 4)]
    [InlineData("mauerwerk", BauteilArt.Wand, "holz", 5, 6)]
    [InlineData("stahlbeton", BauteilArt.Stuetze, "stahlbeton", 15, 20)]
    [InlineData("stahl", BauteilArt.Stuetze, "stahl", 25, 40)]
    public void Fall12_Zielstockwerke(string traegt, BauteilArt art, string decke, int min, int max)
    {
        int n = Stockwerke(traegt, art, decke);
        _ausgabe.WriteLine($"{traegt}: {n} Stockwerke");
        Assert.InRange(n, min, max);
    }

    // ---- Prueffall 16: Leistung ----

    [Theory]
    [InlineData(25, "schmaler, sehr hoher Turm (ungünstig)", false)]
    [InlineData(250, "breiter Bau mit 20 Stockwerken", false)]
    [InlineData(25, "hoher Turm, schief eingesunken (Stufe 0.3)", true)]
    [InlineData(250, "breiter Bau, ungleich eingesunken (Stufe 0.3)", true)]
    public void Fall16_Leistung_10000Teile(int felder, string art, bool eingesunken)
    {
        // Raster aus Stuetzen alle 2 m und Decken je Stockwerk, bis rund 10.000 Teile.
        // Stufe 0.3: dieselben Bauten mit Einsinken (rechte Haelfte bis 20 cm tiefer), damit die Vorgaben mitgerechnet werden.
        var bau = new Bau();
        if (eingesunken) bau.Setzung = x => x > felder * 4 ? 0.2 * (x - felder * 4) / (felder * 4.0) : 0;
        int stockwerke = 0;
        while (bau.Teile.Count < 10_000)
        {
            double y = 3 * stockwerke;
            for (int i = 0; i <= felder; i++) bau.Stuetze("stahl", 2 * i, y, y + 3);
            for (int i = 0; i < felder; i++) bau.Decke("stahl", 2 * i, 2 * i + 2, y + 3);
            stockwerke++;
        }
        var zeiten = new List<double>();
        for (int i = 0; i < 6; i++) zeiten.Add(bau.Rechne().RechenzeitMs); // erste Runde waermt auf
        zeiten.RemoveAt(0);
        zeiten.Sort();
        var e = bau.Rechne();
        _ausgabe.WriteLine($"{art}: {bau.Teile.Count} Teile, {e.Knoten} Knoten, {stockwerke} Stockwerke: " +
            $"Median {zeiten[zeiten.Count / 2]:0.0} ms (schnellste {zeiten[0]:0.0} ms)");
        Assert.True(zeiten[0] < 2000, $"{zeiten[0]:0} ms");
    }
}
