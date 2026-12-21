using Uprise.Core.Boden;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teil C: Keller bis −5 (Prueffaelle 108 und 109) und Bodengutachten.</summary>
public class KellerTiefTests
{
    private static Spielwelt Motel(Bodenkarte boden, params string[] erforscht)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Bauwerk.Grundstueck.BodenSetzen(boden);
        w.Forschung.Setzen(erforscht, Array.Empty<KeyValuePair<string, double>>(), Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        return w;
    }

    private static Raum? Keller(Spielwelt w, int x, int stockwerk, out string? grund) =>
        w.Raumplan.Einrichten("abstellraum", x, x + 2, stockwerk, out grund);

    [Fact]
    public void Prueffall108_Keller_minus_2_nur_mit_Bagger_und_unter_fertigem_Keller()
    {
        var ohne = Motel(Bodenkarte.Einheitlich("lehm", 30));
        int x = 22;
        Assert.Null(Keller(ohne, x, -2, out var grund));
        Assert.Contains("Bagger 1", grund);

        var w = Motel(Bodenkarte.Einheitlich("lehm", 30), "bagger1");
        Assert.Null(Keller(w, x, -2, out grund));
        Assert.Contains("fertigen Kellerraum", grund);
        Assert.NotNull(Keller(w, x, -1, out grund));
        Assert.NotNull(Keller(w, x, -2, out grund));
        Assert.Null(Keller(w, x, -3, out grund));
        Assert.Contains("Verbau", grund);
        Assert.Null(w.Raumplan.Einrichten("abstellraum", x, x + 2, -6, out grund));
    }

    [Fact]
    public void Prueffall108_bis_minus_5_mit_Verbau_und_Felsbohrer()
    {
        var w = Motel(Bodenkarte.Einheitlich("lehm", 30), "bagger1", "verbau", "felsbohrer");
        for (int s = -1; s >= -5; s--) Assert.NotNull(Keller(w, 22, s, out _));
        Assert.Equal("Keller −5", w.Raumplan.Raeume.Count(r => r.Stockwerk < 0) == 5 ? "Keller −5" : "");
    }

    [Fact]
    public void Prueffall108_Aushub_mit_Tiefenzuschlag_und_Felsbohrer()
    {
        var lehm = Motel(Bodenkarte.Einheitlich("lehm", 30), "bagger1");
        Assert.Equal(2 * 150 * 1.2, lehm.Raumbau.Aushub(22, 24, -1), 6);
        Assert.Equal(2 * 150 * 1.2 * 1.5, lehm.Raumbau.Aushub(22, 24, -2), 6);
        Assert.Equal(2 * 150 * 1.2 * 2.0, lehm.Raumbau.Aushub(22, 24, -3), 6);

        var fels = Motel(Bodenkarte.Einheitlich("fels", 30), "bagger1");
        Assert.Equal(2 * 150 * 2.0 * 1.5, fels.Raumbau.Aushub(22, 24, -2), 6);
        var bohrer = Motel(Bodenkarte.Einheitlich("fels", 30), "bagger1", "verbau", "felsbohrer");
        Assert.Equal(2 * 150 * 1.0 * 1.5, bohrer.Raumbau.Aushub(22, 24, -2), 6);
    }

    [Fact]
    public void Prueffall108_Sand_ab_minus_2_nur_mit_Verbau()
    {
        var w = Motel(Bodenkarte.Einheitlich("sand", 30), "bagger1");
        Assert.NotNull(Keller(w, 22, -1, out _));
        Assert.Null(Keller(w, 22, -2, out var grund));
        Assert.Contains("Sand", grund);
        var mit = Motel(Bodenkarte.Einheitlich("sand", 30), "bagger1", "verbau");
        Assert.NotNull(Keller(mit, 22, -1, out _));
        Assert.NotNull(Keller(mit, 22, -2, out _));
    }

    [Fact]
    public void Prueffall109_Fuss_ueber_Keller_minus_3_traegt_wie_die_Schicht_darunter()
    {
        // Moor bis 8 m, darunter Fels: Ein Keller −1 (Boden 3 m) steht noch im Moor, ein Keller −3 (Boden 9 m) auf Fels.
        var boden = new Bodenkarte(new[] { new Bodenabschnitt(0, 30, new[] { new Schicht("moor", 8), new Schicht("fels", Schicht.Endlos) }) }, 0);
        var w = Motel(boden, "bagger1", "verbau");
        int fuss = Punkt.AusMetern(1, 0).X;
        Assert.NotNull(w.Raumplan.Einrichten("abstellraum", 1, 4, -1, out var grund));
        Assert.Equal("moor", w.Bauwerk.Gruendungen().First(g => g.Enthaelt(fuss)).Boden.Id);
        Assert.NotNull(w.Raumplan.Einrichten("abstellraum", 1, 4, -2, out grund));
        Assert.NotNull(w.Raumplan.Einrichten("abstellraum", 1, 4, -3, out grund));
        Assert.Equal(9, w.Bauwerk.KellerTiefe(fuss));
        Assert.Equal("fels", w.Bauwerk.Gruendungen().First(g => g.Enthaelt(fuss)).Boden.Id);
    }

    [Fact]
    public void Bodengutachten_deckt_5_m_Streifen_bis_15_m_auf_und_kostet_150_Euro()
    {
        var ohne = Motel(Bodenkarte.Einheitlich("lehm", 30));
        Assert.False(ohne.Gutachten(12, out var grund));
        Assert.Contains("Bodengutachten", grund);

        var w = Motel(Bodenkarte.Einheitlich("lehm", 30), "bagger1", "bodengutachten");
        double vorher = w.Kasse.Kontostand;
        Assert.True(w.Gutachten(12, out grund));
        Assert.Null(grund);
        Assert.Equal(vorher - 150, w.Kasse.Kontostand, 6);
        Assert.True(w.Bauwerk.Boden.IstAufgedeckt(10, 14));
        Assert.True(w.Bauwerk.Boden.IstAufgedeckt(14, 0));
        Assert.False(w.Bauwerk.Boden.IstAufgedeckt(15, 0));
        Assert.False(w.Bauwerk.Boden.IstAufgedeckt(10, 15));
        Assert.False(w.Gutachten(13, out grund)); // schon bekannt: kostet nichts
        Assert.Null(grund);
        Assert.Equal(vorher - 150, w.Kasse.Kontostand, 6);
    }
}
