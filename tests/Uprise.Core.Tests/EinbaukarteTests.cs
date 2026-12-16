using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>T-166 (Normans Test 0.8): Gerätekarte mit Nutzen, Kosten und einer Zeile Ergebnis.</summary>
public class EinbaukarteTests
{
    private static readonly Einbauregeln Regeln = Einbauregeln.Standard();

    [Fact]
    public void Generator_zeigt_Leistung_Zimmerzahl_Kosten_und_ob_es_knapp_ist()
    {
        var knapp = new Netzbilanz(Bedarf: 16, Ankommt: 15, Leistung: 15, Hausanschluss: 15, OhneAnschluss: 0, ZuWenig: 2);
        var k = Einbaukarte.Fuer(Regeln["generator"], 1, knapp, 0.75);
        Assert.Contains("+10 kW Strom fürs Haus", k.Plus);
        Assert.Contains("reicht für etwa 13 Zimmer", k.Plus);
        Assert.Contains("400 € einmalig", k.Minus);
        Assert.Contains("3 € am Tag Betrieb", k.Minus);
        Assert.True(k.Lohnt);
        Assert.Contains("lohnt sich", k.Ergebnis);

        var genug = knapp with { Bedarf = 5, ZuWenig = 0 };
        var k2 = Einbaukarte.Fuer(Regeln["generator"], 1, genug, 0.75);
        Assert.False(k2.Lohnt);
        Assert.Contains("reicht noch", k2.Ergebnis);
    }

    [Fact]
    public void Pumpe_nennt_den_Wassertank_beim_Namen()
    {
        var k = Einbaukarte.Fuer(Regeln["pumpe"], 1, null, 5, id => Regeln[id].Name);
        Assert.Contains("braucht zuerst: Wassertank", k.Minus);
    }

    [Fact]
    public void Effizienz_Generator_rechnet_aus_wann_er_sich_bezahlt_macht()
    {
        var k = Einbaukarte.Fuer(Regeln["generator"], 2, null, 0.75);
        Assert.Equal("Effizienz-Generator", k.Titel);
        Assert.Contains("Betrieb 2 statt 3 € am Tag", k.Plus);
        Assert.Equal("Hat sich nach 300 Tagen bezahlt gemacht", k.Ergebnis);
        Assert.False(k.Lohnt);
    }

    [Fact]
    public void Zimmerteil_zeigt_Komfort_Preis_und_Naechte_bis_bezahlt()
    {
        var k = Einbaukarte.Fuer(Regeln["bett"], 2, null, 0);
        Assert.Equal("Gutes Bett", k.Titel);
        Assert.Contains("Zimmerpreis +3 € je Nacht", k.Plus);
        Assert.Equal("Hat sich nach 10 belegten Nächten bezahlt gemacht", k.Ergebnis);
    }
}
