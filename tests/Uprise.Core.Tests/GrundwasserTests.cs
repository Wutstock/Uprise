using Uprise.Core.Boden;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teil G: Grundwasser je Karte (R30 Norman 21.12.2026).</summary>
public class GrundwasserTests
{
    private static Bodenkarte Lehm(double? grundwasser) =>
        new(new[] { new Bodenabschnitt(0, 30, new[] { new Schicht("lehm", Schicht.Endlos) }) }, 0, grundwasserTiefeM: grundwasser);

    private static Spielwelt Motel(Bodenkarte boden, params string[] erforscht)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Bauwerk.Grundstueck.BodenSetzen(boden);
        w.Forschung.Setzen(erforscht, Array.Empty<KeyValuePair<string, double>>(), Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        return w;
    }

    [Fact]
    public void Spiegel_liegt_je_Karte_anders_zwischen_minus_2_und_minus_5()
    {
        var start = Startwerte.Standard();
        var tiefen = Enumerable.Range(1, 100).Select(z => Startmotel.Grundstueck(start, z).GrundwasserTiefeM!.Value).ToList();
        Assert.All(tiefen, t => Assert.InRange(t, 3, 14));
        Assert.True(tiefen.Distinct().Count() >= 8, "je Karte verschieden");
        Assert.Equal(Startmotel.Grundstueck(start, 5).GrundwasserTiefeM, Startmotel.Grundstueck(start, 5).GrundwasserTiefeM);
    }

    [Fact]
    public void Keller_unter_dem_Spiegel_nur_mit_Wasserhaltung_und_mit_Pumpe()
    {
        var ohne = Motel(Lehm(4), "bagger1");
        Assert.NotNull(ohne.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _)); // Boden 3 m: trocken
        Assert.Null(ohne.Raumplan.Einrichten("abstellraum", 22, 24, -2, out var grund));
        Assert.Contains("Grundwasser", grund);

        var w = Motel(Lehm(4), "bagger1", "verbau", "wasserhaltung");
        var oben = w.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _)!;
        var unten = w.Raumplan.Einrichten("abstellraum", 22, 24, -2, out grund)!;
        Assert.Null(grund);
        Assert.False(w.Raumplan.ImGrundwasser(oben));
        Assert.True(w.Raumplan.ImGrundwasser(unten));
        Assert.Equal(0.2, w.Versorgung.Bedarf(oben, Medium.Strom), 6);
        Assert.Equal(1.2, w.Versorgung.Bedarf(unten, Medium.Strom), 6); // + Pumpe 1 kW
    }

    [Fact]
    public void Ohne_Pumpenstrom_laeuft_der_Keller_voll_und_wird_wieder_trocken()
    {
        var w = Motel(Lehm(4), "bagger1", "verbau", "wasserhaltung");
        w.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _);
        int id = w.Raumplan.Einrichten("abstellraum", 22, 24, -2, out _)!.Id;
        var system = new Grundwasser(w.Raumplan, w.Versorgung);
        var meldungen = new List<Meldung>();
        system.Pruefen(meldungen); // kein Kabel bis in den Keller: kein Strom
        var raum = w.Raumplan.Finde(id)!;
        Assert.True(raum.Ueberflutet);
        Assert.False(raum.Benutzbar);
        Assert.Contains(meldungen, m => m.Text.Contains("läuft voll"));

        string json = Spielstand.Speichern(w);
        var geladen = Motel(Lehm(null));
        Spielstand.Laden(geladen, json);
        Assert.True(geladen.Raumplan.Finde(id)!.Ueberflutet);
        Assert.Equal(4, geladen.Bauwerk.Boden.GrundwasserTiefeM);

        // Ohne Grundwasser (anderer Boden) ist der Raum wieder trocken.
        w.Bauwerk.Grundstueck.BodenSetzen(Lehm(null));
        meldungen.Clear();
        system.Pruefen(meldungen);
        Assert.False(w.Raumplan.Finde(id)!.Ueberflutet);
        Assert.Contains(meldungen, m => m.Text.Contains("trocken"));
    }
}
