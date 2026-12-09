using Uprise.Core.Hilfe;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Tipp-Kaertchen vom Hausmeister (UI-Konzept 12, Bauplan 0.4 Teil H).</summary>
public class TippTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    [Fact]
    public void Jeder_Tipp_hat_eine_Bedingung_und_Text()
    {
        var t = Tippgeber.Standard();
        Assert.True(t.Alle.Count >= 8);
        Assert.All(t.Alle, x => Assert.False(string.IsNullOrWhiteSpace(x.Text)));
        Assert.Throws<FormatException>(() => new Tippgeber("x", new[] { new Tipp("gibtsnicht", "?") }));
    }

    [Fact]
    public void Tipps_kommen_einmal_in_Reihenfolge_sobald_die_Lage_eintritt()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        Assert.Equal("start", t.Naechster(w)!.Id);
        t.Merken("start");
        Assert.NotEqual("haltestelle", t.Naechster(w)?.Id); // erst wenn das kaputte Zimmer repariert ist
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        Assert.Equal("haltestelle", t.Naechster(w)!.Id);
        t.Merken("haltestelle");
        w.Aussenanlagen.HaltestelleBauen(out _);
        Assert.Equal("raumbauen", t.Naechster(w)!.Id);
        t.Merken("raumbauen");
        Assert.NotEqual("raumbauen", t.Naechster(w)?.Id);
    }

    [Fact]
    public void Abgeschaltet_oder_im_Sandkasten_kommt_nichts()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        t.Aus = true;
        Assert.Null(t.Naechster(w));
        t.Aus = false;
        w.Sandkasten();
        Assert.Null(t.Naechster(w));
    }

    [Fact]
    public void Knappe_Kasse_und_Buchhaltung_bringen_ihre_Tipps()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        foreach (var x in t.Alle.Where(x => x.Id is not ("knapp" or "preise"))) t.Merken(x.Id);
        Assert.Null(t.Naechster(w));
        w.Kasse.Buchen(Geld.Buchungsgruppe.Betrieb, "Test", -2700);
        Assert.Equal("knapp", t.Naechster(w)!.Id);
        t.Merken("knapp");
        w.Forschung.Setzen(new[] { "buchhaltung1" }, Array.Empty<KeyValuePair<string, double>>(),
            Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        Assert.Equal("preise", t.Naechster(w)!.Id);
    }
}
