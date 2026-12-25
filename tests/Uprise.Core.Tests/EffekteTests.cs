using Uprise.Core.Effekte;
using Uprise.Core.Statik;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): Prüffälle 136–139 (Bauarbeiter, Rauch, Funken, Staub).</summary>
public class EffekteTests
{
    private static readonly Effektregeln E = Effektregeln.Standard();

    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 20000, null);
        return w;
    }

    [Fact]
    public void Prueffall136_Bauarbeiter_stehen_an_der_Baustelle_und_das_Geruest_waechst()
    {
        var leben = new Baustellenleben(E.Baustelle);
        Assert.Equal(E.Baustelle.GeruestStart, leben.Geruestanteil(0), 6);
        Assert.Equal(1, leben.Geruestanteil(1), 6);
        Assert.True(leben.Geruestanteil(0.5) > leben.Geruestanteil(0.2));

        var w = Motel();
        Assert.Empty(leben.Plaetze(w.Baufirma.InArbeit, w.Raumplan.Finde, w.Raumplan.Katalog.RaumhoeheM));
        var angebot = w.Raumbau.Anbieten("zimmer_einfach", 26, 30, 0);
        Assert.NotNull(w.Raumbau.Bauen(angebot, out var nein));
        for (int i = 0; i < 40 && w.Baufirma.InArbeit.Count == 0; i++) w.Baufirma.Fortschreiten(0.25, new List<Uprise.Core.Versagen.Meldung>());
        var plaetze = leben.Plaetze(w.Baufirma.InArbeit, w.Raumplan.Finde, w.Raumplan.Katalog.RaumhoeheM);
        Assert.Equal(E.Baustelle.ArbeiterJeTrupp * w.Baufirma.InArbeit.Count, plaetze.Count);
        Assert.Contains(plaetze, p => p.Haemmert);
        Assert.All(plaetze, p => Assert.InRange(p.XM, 20, 31)); // an der Baustelle, nicht irgendwo
        Assert.All(plaetze, p => Assert.Equal(0, p.BodenM, 6));  // Erdgeschoss: auf dem Boden
    }

    [Fact]
    public void Prueffall137_Rauch_steigt_aus_dem_Dach_ueber_dem_Ofenraum()
    {
        var ofen = new Raum(1, "zimmer_einfach", 4, 8, 0, Ofen: true);
        var drueber = new Raum(2, "zimmer_einfach", 4, 12, 1);
        var (x, y) = Rauchfahne.Schornstein(ofen, new[] { ofen, drueber }, 3);
        Assert.Equal(7.4, x, 6);
        Assert.Equal(6, y, 6); // Dach des 1. Stocks, nicht im Zimmer darüber
        var (_, y0) = Rauchfahne.Schornstein(ofen, new[] { ofen }, 3);
        Assert.Equal(3, y0, 6);

        var rauch = new Rauchfahne(E.Rauch);
        var wolken = rauch.Wolken(x, y, 10.0).ToList();
        Assert.Equal(E.Rauch.Puffs, wolken.Count);
        Assert.All(wolken, t => Assert.True(t.YM >= y));                  // steigt nur nach oben
        Assert.All(wolken, t => Assert.InRange(t.Deckkraft, 0, E.Rauch.Deckkraft + 1e-9));
        var hoch = wolken.OrderBy(t => t.YM).ToList();
        Assert.True(hoch[^1].RadiusM > hoch[0].RadiusM);                   // oben breiter
        Assert.True(hoch[^1].Deckkraft < wolken.Max(t => t.Deckkraft));    // oben blasser (unten blendet der neue Puff erst ein)
    }

    [Fact]
    public void Prueffall138_Funken_spruehen_in_kurzen_Stoessen()
    {
        var f = new Funkenschlag(E.Funken);
        int mit = 0, schritte = 120;
        for (int i = 0; i < schritte; i++)
        {
            var funken = f.Funken(5, 3, i * E.Funken.AbstandSek / 10, 0).ToList();
            if (funken.Count == 0) continue;
            mit++;
            Assert.Equal(E.Funken.Anzahl, funken.Count);
            Assert.All(funken, t => Assert.InRange(t.Deckkraft, 0, 1));
        }
        double erwartet = E.Funken.DauerSek / E.Funken.AbstandSek;
        Assert.InRange(mit / (double)schritte, erwartet - 0.12, erwartet + 0.12); // nur ein Teil der Zeit, nicht dauernd
        Assert.Equal(f.Funken(5, 3, 0.1, 4).Select(t => t.XM), f.Funken(5, 3, 0.1, 4).Select(t => t.XM)); // ruhiges Bild
    }

    [Fact]
    public void Prueffall139_Staub_beim_Einsturz_waechst_mit_den_Truemmern_und_verfliegt()
    {
        var klein = new Staubwolken(E.Staub);
        var gross = new Staubwolken(E.Staub);
        klein.Ausloesen(10, 14, 0.2, 2);
        gross.Ausloesen(10, 14, 0.2, 10);
        Assert.True(gross.Anzahl > klein.Anzahl);
        var riesig = new Staubwolken(E.Staub);
        riesig.Ausloesen(10, 14, 0.2, 1000);
        Assert.Equal(E.Staub.Hoechstens, riesig.Anzahl);        // ein Einsturz: höchstens so viele Teilchen
        for (int i = 0; i < 5; i++) riesig.Ausloesen(10, 14, 0.2, 1000);
        Assert.True(riesig.Anzahl <= E.Staub.Hoechstens * 3);   // mehrere kurz nacheinander: gedeckelt
        Assert.All(klein.Alle, t => Assert.InRange(t.XM, 8, 16));
        klein.Fortschreiten(E.Staub.DauerSek / 2);
        Assert.True(klein.Anzahl > 0);
        klein.Fortschreiten(E.Staub.DauerSek);
        Assert.Equal(0, klein.Anzahl); // nach der Dauer ist alles verflogen
    }
}
