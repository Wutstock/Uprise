using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Schwebende Anzeigen über Räumen (Norman 10.12.2026, Spieltest 0.5, T-74).</summary>
public class RaumanzeigenTests
{
    private static Spielwelt Welt(bool motel)
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        if (motel) welt.NeuesMotel(3); else welt.Sandkasten();
        welt.Raumanzeigen.Abholen();
        return welt;
    }

    [Fact]
    public void Geld_fuer_einen_Raum_steigt_ueber_ihm_auf()
    {
        var welt = Welt(motel: true);
        int raum = welt.Raumplan.Raeume.First().Id;
        welt.Kasse.Buchen(Buchungsgruppe.Zimmer, "Übernachtung", 85, raum);
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Strom", -12); // ohne Raum: keine Anzeige
        welt.Kasse.Buchen(Buchungsgruppe.Betrieb, "Strom-Anteil", -0.5, raum); // bis 50 Cent: keine „−0 €“-Anzeige
        var a = Assert.Single(welt.Raumanzeigen.Abholen());
        Assert.Equal(new Hilfe.Raumanzeige(raum, "+85 €", true), a);
        Assert.Empty(welt.Raumanzeigen.Abholen());
    }

    [Fact]
    public void Sinkt_die_Zufriedenheit_spuerbar_zeigt_ein_roter_Pfeil()
    {
        var welt = Welt(motel: true);
        welt.Aussenanlagen.HaltestelleBauen(out _);
        welt.Zeit.SetzeTempo(1);
        while (welt.Gaeste.Gaeste.Count == 0) welt.Zeit.Voranschreiten(1);
        welt.Zeit.Voranschreiten(1.01);
        welt.Raumanzeigen.Abholen();
        welt.Gaeste.Ansprueche = 3; // Gäste werden viel anspruchsvoller
        welt.Raumanzeigen.ZufriedenheitPruefen();
        var gast = welt.Gaeste.Gaeste[0];
        Assert.Contains(welt.Raumanzeigen.Abholen(), x => x.RaumId == gast.ZimmerId && !x.Gut && x.Text.Contains("▼"));
    }

    [Fact]
    public void Im_Sandkasten_schwebt_nichts()
    {
        var welt = Welt(motel: false);
        welt.Kasse.Buchen(Buchungsgruppe.Zimmer, "x", 85, 1);
        Assert.Empty(welt.Raumanzeigen.Abholen());
    }
}
