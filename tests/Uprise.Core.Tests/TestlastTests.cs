using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Testlasten im Bauwerk, Statik im Bauwerk und Spielstaende (Prueffall 15).</summary>
public class TestlastTests
{
    private static Bauwerk Rahmen()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(4, 0), M(4, 3));
        bw.Setze(BauteilArt.Decke, "holz", M(0, 3), M(4, 3));
        return bw;
    }

    [Fact]
    public void Testlast_nur_auf_Traeger_oder_Decke()
    {
        var bw = Rahmen();
        Assert.NotNull(bw.TestlastSetzen(M(2, 3), 1, out _));
        Assert.Null(bw.TestlastSetzen(M(2, 3), 1, out var doppelt));
        Assert.Contains("schon", doppelt);
        Assert.Null(bw.TestlastSetzen(M(2, 5), 1, out var luft));
        Assert.Contains("Träger", luft);
        Assert.Null(bw.TestlastSetzen(M(10, 0), 1, out _)); // Boden
    }

    [Fact]
    public void Statik_rechnet_nach_jeder_Aenderung_neu()
    {
        var bw = Rahmen();
        double vorher = bw.Statik.Fuer(3)!.Auslastung;
        var last = bw.TestlastSetzen(M(2, 3), 5, out _)!;
        double mitLast = bw.Statik.Fuer(3)!.Auslastung;
        Assert.True(mitLast > vorher);
        bw.TestlastEntfernen(last.Id);
        Assert.Equal(vorher, bw.Statik.Fuer(3)!.Auslastung, 6);
    }

    [Fact]
    public void Spielstand_mit_Testlast_kommt_genau_zurueck()
    {
        var bw = Rahmen();
        bw.TestlastSetzen(M(2, 3), 2.5, out _);
        string json = Spielstand.Speichern(bw);
        var neu = NeuesBauwerk();
        Spielstand.Laden(neu, json);
        var last = Assert.Single(neu.Testlasten);
        Assert.Equal(M(2, 3), last.Ort);
        Assert.Equal(2.5, last.Tonnen);
        Assert.Equal(bw.Statik.Fuer(3)!.Auslastung, neu.Statik.Fuer(3)!.Auslastung, 9);
    }

    [Fact]
    public void Fall15_Spielstand_aus_Stufe_01_laedt_und_wird_gerechnet()
    {
        const string alt = """
            {"format": 1, "stufe": "0.1", "naechsteId": 4, "bauteile": [
              {"id": 1, "art": "Stuetze", "material": "holz", "x1": 0, "y1": 0, "x2": 0, "y2": 12},
              {"id": 2, "art": "Stuetze", "material": "holz", "x1": 16, "y1": 0, "x2": 16, "y2": 12},
              {"id": 3, "art": "Decke", "material": "holz", "x1": 0, "y1": 12, "x2": 16, "y2": 12}]}
            """;
        var bw = NeuesBauwerk();
        Spielstand.Laden(bw, alt);
        Assert.Empty(bw.Testlasten);
        Assert.True(bw.Statik.Berechnet);
        Assert.InRange(bw.Statik.Fuer(3)!.Auslastung, 0.1, 1.0);
    }
}
