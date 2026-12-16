using Uprise.Core;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Normans zweiter Test von Stufe 0.8 (16.12.2026, T-174–T-178), mit seinem Spielstand „zum wütenden Stock“.</summary>
public class Test08Teil2Tests
{
    private static Spielwelt Stock()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_08.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        return w;
    }

    private static Punkt P(double xM, double yM) => new((int)(xM * Punkt.ViertelJeMeter), (int)(yM * Punkt.ViertelJeMeter));

    [Fact]
    public void T174_Hotelname_steht_schon_beim_Neubeginn_des_Ladens()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_08.json"));
        var w = SpielsimulationTests.Motel(3);
        string? beimNeubeginn = null;
        w.Neubeginn += () => beimNeubeginn = w.Hotelname;
        Spielstand.Laden(w, json);
        Assert.Equal("zum wütenden Stock", beimNeubeginn);
    }

    [Fact]
    public void T176_Leitung_bricht_nur_dort_wo_die_Decke_fehlt()
    {
        var w = Stock();
        // Rohr über drei Decken (1 m bis 13 m auf der EG-Decke), dann stürzt die mittlere Decke (4–7 m) ein.
        w.Leitungen.Einsetzen(Leitung.Gerade(99, Medium.Wasser, "verzinkt", P(1, 3), P(13, 3)));
        int mitte = w.Bauwerk.Bauteile.First(b => b.Art == BauteilArt.Decke && b.Start == P(4, 3)).Id;
        Assert.True(w.Bauwerk.Entfernen(mitte));
        var rohre = w.Leitungen.Alle.Where(l => l.Medium == Medium.Wasser && l.Start.Y == P(0, 3).Y && l.Ende.X <= P(13, 0).X)
            .OrderBy(l => l.Start.X).ToList();
        Assert.Equal(2, rohre.Count);
        Assert.Equal((P(1, 3), P(4, 3)), (rohre[0].Start, rohre[0].Ende));
        Assert.Equal((P(7, 3), P(13, 3)), (rohre[1].Start, rohre[1].Ende));
        Assert.All(rohre, r => Assert.True(r.Fertig));
    }

    [Fact]
    public void T177_Rohr_findet_den_Weg_aus_dem_Keller_ueber_die_Installationswand_in_die_Decke()
    {
        var w = Stock();
        // Normans Fall: vom Rohr im Technikraum (Kellerwand bei 1 m) hinauf in die EG-Decke bei 2 m.
        var weg = w.Leitungen.Weg("verzinkt", P(1, -1), P(2, 3), out var grund);
        Assert.Null(grund);
        Assert.NotNull(weg);
        Assert.True(weg!.Count > 1);
        // Die Stücke hängen zusammen: jedes beginnt, wo das vorige endet.
        for (int i = 1; i < weg.Count; i++)
            Assert.True(weg[i].Enthaelt(weg[i - 1].Start) || weg[i].Enthaelt(weg[i - 1].Ende));
        Assert.Contains(weg, l => l.IstSenkrecht && l.Start.X == P(0.5, 0).X); // läuft durch die Installationswand
        double geld = w.Kasse.Kontostand;
        var gebaut = w.Baufirma.LeitungsWeg("verzinkt", P(1, -1), P(2, 3), out _);
        Assert.NotNull(gebaut);
        Assert.Equal(geld - gebaut!.Sum(w.Leitungen.Preis), w.Kasse.Kontostand, 6);
        Assert.Single(w.Baufirma.Auftraege, a => a.Schritte.Count == gebaut.Count);
    }

    [Fact]
    public void T177_gerade_Leitung_bleibt_ein_Stueck()
    {
        var w = Stock();
        var weg = w.Leitungen.Weg("verzinkt", P(1, 3), P(10, 3), out _);
        Assert.NotNull(weg);
        Assert.Single(weg!);
    }
}

/// <summary>T-178: In der Bauliste darf eine Stütze vor die Decke, die auf ihr liegt – umgekehrt nicht.</summary>
public class Test08BaulisteTests
{
    [Fact]
    public void T178_Stuetze_vor_die_Decke_ziehen()
    {
        // Normans Bauliste im Spielstand: erst „Decke/Boden“ 13–19 m, dann „Stütze“ bei 17,25 m darunter.
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_08.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        Assert.Equal(new[] { "Decke/Boden", "Stütze" }, w.Baufirma.Auftraege.Select(a => a.Titel));
        int stuetze = w.Baufirma.Auftraege[1].Id;
        Assert.True(w.Baufirma.Verschieben(stuetze, 0, out var grund), grund);
        Assert.Equal(stuetze, w.Baufirma.Auftraege[0].Id);
        // Die Decke liegt auf der Stütze: jetzt darf sie nicht mehr vor sie.
        Assert.False(w.Baufirma.Verschieben(w.Baufirma.Auftraege[1].Id, 0, out _));
    }
}
