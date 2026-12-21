using System.Text.Json.Nodes;
using Uprise.Core.Boden;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teil B: verdeckter Boden (Prueffall 107).</summary>
public class BodenVerdecktTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void Prueffall107_Bohrung_deckt_die_Saeule_bis_zur_Bohrtiefe_auf()
    {
        var w = Motel();
        var boden = w.Bauwerk.Boden;
        Assert.False(boden.AllesAufgedeckt);
        Assert.False(boden.IstAufgedeckt(20, 0));
        Assert.True(w.Bohren(20, out _));
        Assert.True(boden.IstAufgedeckt(20, 0));
        Assert.True(boden.IstAufgedeckt(20, 9));
        Assert.False(boden.IstAufgedeckt(20, 10));
        Assert.False(boden.IstAufgedeckt(21, 0));
    }

    [Fact]
    public void Prueffall107_Graben_deckt_Grube_und_1_m_Rand_auf_auch_nach_dem_Bau()
    {
        var w = Motel();
        var boden = w.Bauwerk.Boden;
        int x = w.Bauwerk.Grundstueck.BreiteMeter - 6;
        var raum = w.Raumplan.Einrichten("abstellraum", x, x + 2, -1, out var grund, imBau: true)!;
        Assert.Null(grund);
        Assert.False(boden.IstAufgedeckt(x, 0)); // Baustelle: noch nicht ausgehoben
        w.Raumplan.Fertigstellen(raum.Id);
        Assert.True(boden.IstAufgedeckt(x - 1, 0));
        Assert.True(boden.IstAufgedeckt(x + 2, 3)); // 1 m Rand rechts und unten
        Assert.False(boden.IstAufgedeckt(x + 3, 0));
        Assert.False(boden.IstAufgedeckt(x, 4));
        Assert.False(boden.IstAufgedeckt(x - 2, 0));
    }

    [Fact]
    public void Prueffall107_Aufgedecktes_bleibt_nach_dem_Laden_alte_Staende_kennen_alles()
    {
        var w = Motel();
        w.Bohren(22, out _);
        string json = Spielstand.Speichern(w);
        var neu = Motel();
        Spielstand.Laden(neu, json);
        Assert.True(neu.Bauwerk.Boden.IstAufgedeckt(22, 5));
        Assert.False(neu.Bauwerk.Boden.IstAufgedeckt(23, 0));
        Assert.False(neu.Bauwerk.Boden.AllesAufgedeckt);

        var alt = JsonNode.Parse(json)!;
        FindeBoden(alt)!.AsObject().Remove("aufgedeckt");
        var geladen = Motel();
        Spielstand.Laden(geladen, alt.ToJsonString());
        Assert.True(geladen.Bauwerk.Boden.AllesAufgedeckt);
        Assert.True(geladen.Bauwerk.Boden.IstAufgedeckt(5, 7));
    }

    private static JsonNode? FindeBoden(JsonNode knoten)
    {
        if (knoten is JsonObject o)
            foreach (var (name, wert) in o)
            {
                if (name == "boden" && wert is JsonObject b && b.ContainsKey("abschnitte")) return b;
                if (wert is not null && FindeBoden(wert) is { } f) return f;
            }
        return null;
    }

    [Fact]
    public void Aufdecken_zaehlt_nur_neue_Felder_und_bleibt_im_Grundstueck()
    {
        var k = Bodenkarte.Einheitlich("lehm", 10);
        Assert.Equal(4, k.Aufdecken(-1, 2, 0, 2)); // Meter 0 und 1, je 2 Tiefen
        Assert.Equal(0, k.Aufdecken(0, 2, 0, 2));
        Assert.Equal(2, k.Aufdecken(9, 12, 0, 2));
    }
}
