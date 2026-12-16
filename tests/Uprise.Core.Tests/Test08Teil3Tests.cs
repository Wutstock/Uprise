using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Normans dritter Test von Stufe 0.8 (16.12.2026 abends, T-179–T-185), Spielstand „zum wütenden Stock“ danach.</summary>
public class Test08Teil3Tests
{
    private static Spielwelt Stock()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Spielstaende", "stock_08b.json"));
        var w = SpielsimulationTests.Motel(3);
        Spielstand.Laden(w, json);
        w.Kasse.Buchen(Buchungsgruppe.Bau, "Test", 2000);
        return w;
    }

    private static Punkt P(double xM, double yM) => new((int)(xM * Punkt.ViertelJeMeter), (int)(yM * Punkt.ViertelJeMeter));

    [Fact]
    public void T180_Kabel_von_der_Installationswand_weg_in_den_Raum_gezogen_laeuft_bis_zur_Decke()
    {
        var w = Stock();
        // Klick auf die Installationswand (0,5 m) in 2 m Höhe, Maus 2 m weiter rechts in der oberen Raumhälfte.
        var weg = w.Leitungen.Weg("kupfer_duenn", P(0.5, 2), P(2.5, 2), out var grund);
        Assert.True(weg is not null, grund);
        Assert.Contains(weg!, l => l.IstSenkrecht && l.Start.X == P(0.5, 0).X);   // erst in der Installationswand hoch
        Assert.Contains(weg!, l => !l.IstSenkrecht && l.Start.Y == P(0, 3).Y);   // dann in der Decke nach rechts
    }

    [Fact]
    public void T182_Stuetze_darf_nicht_durch_eine_Decke_laufen()
    {
        var w = Stock();
        Assert.False(w.Bauwerk.Pruefe(BauteilArt.Stuetze, "holz", P(20, 0), P(20, 6)).Erlaubt);
        Assert.True(w.Bauwerk.Pruefe(BauteilArt.Stuetze, "holz", P(20, 0), P(20, 3)).Erlaubt);
    }

    [Fact]
    public void T183_Stuetze_unter_neuer_Decke_traegt_sofort()
    {
        var w = Stock();
        Assert.True(w.Bauwerk.Entfernen(37)); // Decke 23–27 m
        Assert.True(w.Bauwerk.Entfernen(35)); // Stütze 25 m
        var stuetze = w.Bauwerk.Hinzufuegen(BauteilArt.Stuetze, "holz", P(25, 0), P(25, 2.5), out var g1);
        Assert.True(stuetze is not null, g1);
        var decke = w.Bauwerk.Hinzufuegen(BauteilArt.Decke, "holz", P(23, 3), P(27, 3), out var g2);
        Assert.True(decke is not null, g2);
        Assert.Equal(P(25, 3), w.Bauwerk.Finde(stuetze!.Id)!.Ende);
        Assert.True(w.Bauwerk.Statik.Fuer(stuetze.Id)!.NormalkraftKN < -1); // trägt Last
    }

    [Fact]
    public void T185_Leitung_wird_Meter_fuer_Meter_fertig_und_danach_wieder_ein_Stueck()
    {
        var w = Stock();
        w.Baufirma.Sofort = false;
        while (w.Baufirma.Auftraege.Count > 0) w.Baufirma.Abbrechen(w.Baufirma.Auftraege[0].Id);
        // Strom von der fertigen Leitung bei 23 m drei Meter weiter nach rechts in der neuen Decke.
        var stuecke = w.Baufirma.LeitungsWeg("kupfer_duenn", P(26, 3), P(23, 3), out var grund);
        Assert.True(stuecke is not null, grund);
        Assert.Equal(3, stuecke!.Count);
        Assert.Equal(P(23, 3), stuecke[0].Start); // beginnt am Netz, obwohl von rechts gezogen
        var auftrag = w.Baufirma.Auftraege.Single();
        Assert.Equal(3, auftrag.Schritte.Count);
        w.Zeit.Voranschreiten(auftrag.Schritte[0].Stunden * 1.2);
        var strom = w.Leitungen.Alle.Where(l => l.Medium == Medium.Strom && l.Start.Y == P(0, 3).Y && l.Start.X >= P(23, 0).X && l.Ende.X <= P(26, 0).X).ToList();
        Assert.Single(strom, l => l.Fertig);
        Assert.Equal(2, strom.Count(l => !l.Fertig));
        w.Zeit.Voranschreiten(auftrag.Schritte.Sum(s => s.Stunden) * 2);
        Assert.Empty(w.Baufirma.Auftraege);
        Assert.Single(w.Leitungen.Alle, l => l.Medium == Medium.Strom && l.Start == P(23, 3) && l.Ende == P(26, 3) && l.Fertig);
    }

    [Fact]
    public void T176b_eingestuerzte_Decke_nimmt_nur_ihre_geplanten_Meterstuecke_mit()
    {
        var w = Stock();
        w.Baufirma.Sofort = false;
        while (w.Baufirma.Auftraege.Count > 0) w.Baufirma.Abbrechen(w.Baufirma.Auftraege[0].Id);
        var stuecke = w.Baufirma.LeitungsWeg("kupfer_duenn", P(1, 3), P(13, 3), out var grund);
        Assert.True(stuecke is not null, grund);
        int mitte = w.Bauwerk.Bauteile.First(b => b.Art == BauteilArt.Decke && b.Start == P(4, 3)).Id;
        Assert.True(w.Bauwerk.Entfernen(mitte)); // 4–7 m stürzt ein
        var geplant = w.Leitungen.Alle.Where(l => l.Medium == Medium.Strom && !l.Fertig).ToList();
        Assert.Equal(9, geplant.Count); // 12 Meter minus 3 im Loch
        Assert.DoesNotContain(geplant, l => l.Start.X >= P(4, 0).X && l.Ende.X <= P(7, 0).X);
        // Norman 16.12.2026: Einsturz = Fehlplanung, für die verlorenen Meter gibt es kein Geld zurück.
        var auftrag = w.Baufirma.Auftraege.Single();
        int vorher = w.Kasse.Buchungen.Count;
        w.Zeit.Voranschreiten(auftrag.Schritte.Sum(s => s.Stunden) + 1);
        Assert.Empty(w.Baufirma.Auftraege);
        Assert.DoesNotContain(w.Kasse.Buchungen.Skip(vorher), b => b.Text.StartsWith("Erstattung"));
    }

    [Fact]
    public void T179_Rohr_darf_eine_Decke_ueberholen_in_der_es_nicht_liegt()
    {
        var w = Stock();
        w.Baufirma.Sofort = false;
        int rohr = w.Baufirma.Auftraege.Single().Id; // Normans Rohr 1–17 m in der EG-Decke
        var decke = w.Baufirma.Teil(BauteilArt.Decke, "holz", P(17.25, 3), P(19, 3), out var g);
        Assert.True(decke is not null, g);
        int deckeAuftrag = w.Baufirma.Auftraege[^1].Id;
        Assert.True(w.Baufirma.Verschieben(deckeAuftrag, 0, out var grund), grund);
        Assert.True(w.Baufirma.Verschieben(rohr, 0, out grund), grund);
        // Ein Kabel, das in der geplanten Decke liegt, darf nicht vor sie.
        var kabel = w.Baufirma.LeitungsWeg("kupfer_duenn", P(17.25, 3), P(19, 3), out grund);
        Assert.True(kabel is not null, grund);
        int kabelAuftrag = w.Baufirma.Auftraege[^1].Id;
        Assert.False(w.Baufirma.Verschieben(kabelAuftrag, 0, out grund));
        Assert.Contains("braucht", grund);
    }
}
