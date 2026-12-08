using Uprise.Core;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

public class SpielstandTests
{
    private static Bauwerk Beispiel()
    {
        var bw = NeuesBauwerk();
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 6));
        bw.Setze(BauteilArt.Stuetze, "stahlbeton", M(6, 0), M(6, 6));
        bw.Setze(BauteilArt.Decke, "holz", M(0, 3), M(6, 3));
        bw.Setze(BauteilArt.Wand, "mauerwerk", M(3, 0), M(3, 3));
        bw.Setze(BauteilArt.Traeger, "stahl", M(0, 6), M(6, 6));
        bw.Entfernen(4);
        return bw;
    }

    [Fact]
    public void Speichern_dann_Laden_ergibt_denselben_Bau()
    {
        var bw = Beispiel();
        var json = Spielstand.Speichern(bw);
        var geladen = NeuesBauwerk();
        Spielstand.Laden(geladen, json);
        Assert.Equal(bw.Bauteile, geladen.Bauteile);
        Assert.Equal(bw.NaechsteId, geladen.NaechsteId);
        Assert.Equal(json, Spielstand.Speichern(geladen));
    }

    [Fact]
    public void Spielstand_hat_Formatnummer()
    {
        Assert.Contains("\"format\": 1", Spielstand.Speichern(Beispiel()));
    }

    [Theory]
    [InlineData("kein json")]
    [InlineData("{\"format\": 99, \"bauteile\": []}")]
    [InlineData("{\"format\": 0}")]
    [InlineData("{\"format\": 1, \"bauteile\": [{\"id\": 1, \"art\": \"Traeger\", \"material\": \"mauerwerk\", \"x1\": 0, \"y1\": 12, \"x2\": 12, \"y2\": 12}]}")]
    [InlineData("{\"format\": 1, \"bauteile\": [{\"id\": 1, \"art\": \"Stuetze\", \"material\": \"holz\", \"x1\": 0, \"y1\": 0, \"x2\": 0, \"y2\": 12}, {\"id\": 1, \"art\": \"Stuetze\", \"material\": \"holz\", \"x1\": 8, \"y1\": 0, \"x2\": 8, \"y2\": 12}]}")]
    public void Kaputter_Spielstand_gibt_Meldung_und_laesst_Bau_unveraendert(string json)
    {
        var bw = Beispiel();
        var vorher = Spielstand.Speichern(bw);
        Assert.Throws<SpielstandFehler>(() => Spielstand.Laden(bw, json));
        Assert.Equal(vorher, Spielstand.Speichern(bw));
    }
}
