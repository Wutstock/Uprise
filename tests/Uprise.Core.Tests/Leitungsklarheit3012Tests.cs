using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Normans Rückmeldung vom 30.12.2026 abends: Leitungen verständlich machen (T-219–T-221, Prüffälle 226–231).</summary>
public class Leitungsklarheit3012Tests
{
    private static Spielwelt Stock()
    {
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_09.json")));
        return w;
    }

    private static void Tauschen(Spielwelt w, Medium m, string material)
    {
        foreach (var l in w.Leitungen.Fertige(m).ToList()) w.Leitungen.MaterialTauschen(l.Id, material);
    }

    [Fact]
    public void Prueffall226_Zu_duennes_Kabel_steht_als_Grund_am_dunklen_Raum()
    {
        var w = Stock(); // dünnes Kabel, 114 %
        var gruende = w.Raumplan.Raeume.Where(r => r.Benutzbar).Select(r => w.Versorgung.FehltWeil(r, Medium.Strom)).OfType<string>().ToList();
        Assert.Contains(gruende, g => g.StartsWith("Kabel zu dünn: 1"));
        Assert.DoesNotContain("zu wenig", gruende);
        Tauschen(w, Medium.Strom, "starkstrom");
        Assert.Null(Engpass.ImNetz(w.Versorgung.Ergebnis(Medium.Strom)));
        Assert.DoesNotContain(w.Raumplan.Raeume.Where(r => r.Benutzbar), r => w.Versorgung.FehltWeil(r, Medium.Strom) is not null);
    }

    [Fact]
    public void Prueffall227_Bleirohr_zu_duenn_erklaert_auch_der_Technikraum()
    {
        var w = Stock();
        Tauschen(w, Medium.Wasser, "blei");
        var e = w.Versorgung.Ergebnis(Medium.Wasser);
        var eng = Engpass.ImNetz(e);
        Assert.NotNull(eng);
        var trocken = w.Raumplan.Raeume.First(r => r.Benutzbar && w.Versorgung.FehltWeil(r, Medium.Wasser) is not null);
        Assert.StartsWith("Rohr zu dünn: ", w.Versorgung.FehltWeil(trocken, Medium.Wasser));
        Assert.Contains("Rohr zu dünn", w.Auskunft.Raum(trocken, w.Kalender.Jahreszeit));
        var quelle = w.Raumplan.Raeume.First(r => w.Versorgung.Erzeugt(r, Medium.Wasser));
        Assert.Contains("Bleirohr unterwegs ist zu dünn", w.Auskunft.Raum(quelle, w.Kalender.Jahreszeit));
        Tauschen(w, Medium.Wasser, "hauptrohr");
        Assert.DoesNotContain("Hauptrohr unterwegs", w.Auskunft.Raum(quelle, w.Kalender.Jahreszeit));
    }

    [Fact]
    public void Prueffall228_Reicht_die_Leitung_liegt_es_am_Hausanschluss()
    {
        var w = Stock();
        Tauschen(w, Medium.Strom, "starkstrom");
        w.Versorgung.Zusatzstrom = r => r.ArtId == "rezeption" ? 20 : 0; // mehr als der Anschluss, weniger als das Kabel
        w.Versorgung.Auffrischen();
        Assert.Contains(w.Raumplan.Raeume.Where(r => r.Benutzbar), r => w.Versorgung.FehltWeil(r, Medium.Strom) == "Hausanschluss zu klein");
    }

    [Fact]
    public void Prueffall229_Ringe_zaehlen_die_schwaecheren_Sorten()
    {
        var r = Stock().Leitungen.Regeln;
        Assert.Equal(new[] { 0, 1, 2, 3 }, new[] { "blei", "verzinkt", "verzinkt_dick", "hauptrohr" }.Select(id => r.Stufe(r[id])));
        Assert.Equal(new[] { 0, 1, 2 }, new[] { "kupfer_duenn", "kupfer_dick", "starkstrom" }.Select(id => r.Stufe(r[id])));
    }

    [Theory]
    [InlineData(1.003, 101)]
    [InlineData(1.14, 114)]
    [InlineData(2.2, 220)]
    public void Prueffall230_Knapp_ueberlastet_heisst_nie_100_Prozent(double auslastung, int prozent) =>
        Assert.Equal(prozent, new Engpass(1, auslastung).Prozent);
}
