using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teile E (Tiefgarage, Prueffall 111) und F (Facility, Prueffall 112).</summary>
public class TiefgarageTests
{
    private static Spielwelt Motel(params string[] erforscht)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Bauwerk.Grundstueck.BodenSetzen(new Bodenkarte(new[] { new Bodenabschnitt(0, 30, new[] { new Schicht("lehm", Schicht.Endlos) }) }, 3));
        w.Forschung.Setzen(erforscht, Array.Empty<KeyValuePair<string, double>>(), Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        return w;
    }

    [Fact]
    public void Prueffall111_Tiefgarage_nur_unten_ab_8_m_je_2_m_ein_Stellplatz()
    {
        var w = Motel();
        Assert.Contains("unter der Erde", w.Raumplan.Pruefe("tiefgarage", 18, 26, 0).Grund);
        Assert.Contains("8 m", w.Raumplan.Pruefe("tiefgarage", 18, 25, -1).Grund);
        int vorher = w.Gaeste.Stellplaetze;
        Assert.NotNull(w.Raumplan.Einrichten("tiefgarage", 18, 27, -1, out var grund));
        Assert.Null(grund);
        Assert.Equal(vorher + 4, w.Gaeste.Stellplaetze);
    }

    [Fact]
    public void Prueffall111_Tiefgarage_zaehlt_bei_der_Anbindung_mehr_als_der_Parkplatz()
    {
        var z = new Zufriedenheit(Gaesteregeln.Standard());
        var zimmer = new Raum(1, "zimmer_einfach", 0, 3, 0);
        double parkplatz = z.Erfuellung(zimmer, 0, 0, 0, 0, 4, false).Anbindung;
        double tiefgarage = z.Erfuellung(zimmer, 0, 0, 0, 0, 4, false, tiefgarage: true).Anbindung;
        Assert.Equal(20 + 15, parkplatz, 6);
        Assert.Equal(20 + 25, tiefgarage, 6);
    }

    [Fact]
    public void Prueffall111_Parkservice_hebt_den_Komfort()
    {
        var w = Motel("bagger1", "parkservice");
        var zimmer = w.Raumplan.Raeume.First(r => w.Raumplan.Katalog[r.ArtId].IstZimmer && !r.Kaputt);
        double ohne = w.Gaeste.Komfortabzug(zimmer);
        w.Raumplan.Einrichten("tiefgarage", 18, 26, -1, out _);
        Assert.False(w.Parkservice); // noch keine Kraft
        w.Personal.Setzen(w.Personal.Team.Append(new Mitarbeiter(99, "parkservice", "Paul Parker", 1, null, 18)), w.Personal.Bewerber, 100);
        Assert.True(w.Parkservice);
        Assert.Equal(ohne - 5, w.Gaeste.Komfortabzug(zimmer), 6);
    }

    [Fact]
    public void Prueffall112_Technikraum_unter_der_Erde_hat_2_Plaetze_je_Meter()
    {
        var w = Motel();
        var oben = w.Raumplan.Einrichten(Einbauplan.Technikraum, 18, 21, 0, out _)!;
        var unten = w.Raumplan.Einrichten(Einbauplan.Technikraum, 22, 25, -1, out _)!;
        Assert.Equal(3, w.Einbauten.Plaetze(oben));
        Assert.Equal(6, w.Einbauten.Plaetze(unten));
        Assert.Null(w.Einbauten.PasstIn(2, new[] { "generator", "wassertank" }, -1));
    }
}
