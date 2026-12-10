using Uprise.Core.Belegschaft;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Personalakte (Norman 10.12.2026, Spieltest 0.5, T-77; R10-1: Eigenschaft mit Wirkung und Stimmung).</summary>
public class PersonalakteTests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    [Fact]
    public void Startteam_hat_Alter_Bild_und_ist_seit_Tag_1_da()
    {
        var doris = Motel().Personal.Team.Single(m => m.Rolle == "rezeption");
        Assert.Equal("Doris Klingel", doris.Name);
        Assert.Equal(54, doris.Alter);
        Assert.Equal(1, doris.SeitTag);
        Assert.NotEqual(0, doris.Aussehen);
        Assert.Equal(Aussehen.Aus(doris.Aussehen), Aussehen.Aus(doris.Aussehen)); // immer dasselbe Bild
    }

    [Fact]
    public void Eingestellt_ab_heute_und_alles_bleibt_im_Spielstand()
    {
        var welt = Motel();
        var b = welt.Personal.Bewerber[0];
        Assert.InRange(b.Alter, welt.Personal.Regeln.AlterVon, welt.Personal.Regeln.AlterBis);
        Assert.True(welt.Personal.Einstellen(b.Id, out _, heute: 5));
        var neu = welt.Personal.Team.Single(m => m.Id == b.Id);
        Assert.Equal(5, neu.SeitTag);
        var json = Spielstand.Speichern(welt);
        var geladen = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(geladen, json);
        Assert.Equal(neu, geladen.Personal.Team.Single(m => m.Id == b.Id));
    }

    [Fact]
    public void Freundliche_Rezeption_macht_Gaeste_5_Prozent_zufriedener()
    {
        var welt = Motel();
        welt.Aussenanlagen.HaltestelleBauen(out _);
        welt.Zeit.SetzeTempo(1);
        while (welt.Gaeste.Gaeste.Count == 0) welt.Zeit.Voranschreiten(1);
        var gast = welt.Gaeste.Gaeste[0];
        var raum = welt.Raumplan.Finde(gast.ZimmerId)!;
        double vorher = welt.Gaeste.Zufriedenheit(gast, raum);
        var doris = welt.Personal.Team.Single(m => m.Rolle == "rezeption");
        welt.Personal.Setzen(welt.Personal.Team.Select(m => m.Id == doris.Id ? m with { Eigenschaft = "freundlich" } : m),
            welt.Personal.Bewerber, welt.Personal.NaechsteId);
        Assert.Equal(Math.Min(100, vorher * 1.05), welt.Gaeste.Zufriedenheit(gast, raum), 6);
    }

    [Theory]
    [InlineData(5, 1, Stimmung.Entspannt)]   // 5 von 12 Gästen je Kraft
    [InlineData(12, 1, Stimmung.Ausgelastet)]
    [InlineData(20, 1, Stimmung.Ueberlastet)]
    [InlineData(20, 2, Stimmung.Ausgelastet)]
    public void Stimmung_folgt_der_Arbeit_je_Kraft(int gaeste, int kraefte, Stimmung erwartet) =>
        Assert.Equal(erwartet, Personalregeln.Standard().StimmungBei("rezeption", gaeste, kraefte));

    [Fact]
    public void Forschung_hat_keine_Stimmung() => Assert.Null(Personalregeln.Standard().StimmungBei("forscher", 3, 1));
}
