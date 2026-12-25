using Uprise.Core.Gaeste;
using Uprise.Core.Statik;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Fassade (Norman 25.12.2026, R38): Prüffälle 141–145 (Reklame- und Neonschilder).</summary>
public class ReklameTests
{
    private static Spielwelt Motel(bool allesFrei = false)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Forschung.AllesFrei = allesFrei;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 20000, null);
        return w;
    }

    private static Raum Links(Spielwelt w) => w.Raumplan.Raeume.Where(r => r.Stockwerk == 0).MinBy(r => r.VonM)!;
    private static Raum Rechts(Spielwelt w) => w.Raumplan.Raeume.Where(r => r.Stockwerk == 0).MaxBy(r => r.BisM)!;

    private static Raum Oben(Spielwelt w)
    {
        var unten = Rechts(w);
        var r = w.Raumplan.Einrichten("zimmer_einfach", unten.BisM - 4, unten.BisM, 1, out var grund, imBau: true);
        Assert.True(r is not null, grund);
        w.Raumplan.Fertigstellen(r!.Id);
        return w.Raumplan.Finde(r.Id)!;
    }

    [Fact]
    public void Prueffall141_Leuchtkasten_und_Neon_nur_mit_Forschung_Holzschild_von_Anfang_an()
    {
        var w = Motel();
        var r = Rechts(w);
        double vorher = w.Kasse.Kontostand;
        Assert.NotNull(w.Reklame.Bauen("holzschild", r.Id, Schildseite.Rechts, "rot", out var g1));
        Assert.Equal(vorher - 150, w.Kasse.Kontostand, 2);
        var oben = Oben(w);
        Assert.Null(w.Reklame.Bauen("leuchtkasten", oben.Id, Schildseite.Rechts, "rot", out var g2));
        Assert.Contains("Werbung 1", g2);
        Assert.Contains("Rand", w.Reklame.Grund("holzschild", Links(w), Schildseite.Links)); // Startmotel steht bei 1 m
        Assert.Contains("Werbung 2", w.Reklame.Grund("neon", oben, Schildseite.Dach));
        w.Forschung.AllesFrei = true;
        Assert.Null(w.Reklame.Grund("leuchtkasten", oben, Schildseite.Rechts));
        Assert.Null(w.Reklame.Grund("neon", oben, Schildseite.Dach));
        // Orte: Holzschild nur unten, Neon nur aufs Dach, nur an Außenwänden, nicht auf ein Dach mit Raum darüber
        Assert.NotNull(w.Reklame.Grund("holzschild", oben, Schildseite.Rechts));
        Assert.NotNull(w.Reklame.Grund("neon", Links(w), Schildseite.Links));
        Assert.NotNull(w.Reklame.Grund("neon", Rechts(w), Schildseite.Dach)); // darüber steht „oben“
        var mitte = w.Raumplan.Raeume.Where(x => x.Stockwerk == 0).OrderBy(x => x.VonM).Skip(1).First();
        Assert.Contains("Außenwand", w.Reklame.Grund("leuchtkasten", mitte, Schildseite.Links));
        Assert.Contains("schon", w.Reklame.Grund("leuchtkasten", r, Schildseite.Rechts));
    }

    [Fact]
    public void Prueffall142_Schilder_bringen_Gaeste_mit_Obergrenze_und_die_Dachschrift_Ruf()
    {
        var w = Motel(allesFrei: true);
        Assert.Equal(0, w.Reklame.Gaeste);
        w.Reklame.Bauen("holzschild", Rechts(w).Id, Schildseite.Rechts, "rot", out _);
        Assert.Equal(0.3, w.Reklame.Gaeste, 6);
        var oben = Oben(w);
        Assert.NotNull(w.Reklame.Bauen("leuchtkasten", oben.Id, Schildseite.Links, "rot", out var gl));
        Assert.Equal(0.9, w.Reklame.Gaeste, 6);
        Assert.NotNull(w.Reklame.Bauen("neon", oben.Id, Schildseite.Dach, "blau", out var g));
        Assert.Equal(w.Reklame.Regeln.HoechstensGaeste, w.Reklame.Gaeste, 6); // 1,9 gedeckelt auf 1,5
        Assert.Equal(0.1, w.Reklame.Ruf, 6);
        Assert.True(w.Bewertung.RufWirksam >= w.Bewertung.Ruf + 0.1 - 1e-9 || w.Bewertung.RufWirksam == 5);
        Assert.Null(w.Reklame.Bauen("neon", oben.Id, Schildseite.Dach, "blau", out _)); // nur eine Dachschrift

        // mehr Zufallsgäste in der Anreise
        var anreise = new Anreise(Gaesteregeln.Standard());
        int Zufall(double reklame) => Enumerable.Range(1, 300).Sum(t => anreise.Plan(7, t, Jahreszeit.Sommer, 3, 0, 0, reklame: reklame).Count(a => a.Art == Anreiseart.Zufall));
        Assert.True(Zufall(1.5) > Zufall(0) * 1.6);
    }

    [Fact]
    public void Prueffall143_Leuchtschild_ohne_Strom_wirkt_halb_und_braucht_Strom()
    {
        var w = Motel(allesFrei: true);
        var r = Rechts(w);
        double bedarfVorher = w.Versorgung.Bedarf(r, Uprise.Core.Versorgung.Medium.Strom);
        var s = w.Reklame.Bauen("leuchtkasten", r.Id, Schildseite.Rechts, "rot", out var g)!;
        Assert.Equal(bedarfVorher + 0.3, w.Versorgung.Bedarf(r, Uprise.Core.Versorgung.Medium.Strom), 6);
        w.Reklame.HatStrom = _ => false;
        Assert.False(w.Reklame.Leuchtet(s));
        Assert.Equal(0.3, w.Reklame.Gaeste, 6);
        w.Reklame.HatStrom = _ => true;
        Assert.True(w.Reklame.Leuchtet(s));
        Assert.Equal(0.6, w.Reklame.Gaeste, 6);
    }

    [Fact]
    public void Prueffall144_Schilder_altern_flackern_und_werden_ausgebessert()
    {
        var w = Motel(allesFrei: true);
        var s = w.Reklame.Bauen("leuchtkasten", Rechts(w).Id, Schildseite.Rechts, "rot", out _)!;
        w.Reklame.HatStrom = _ => true;
        Assert.False(w.Reklame.Flackert(s));
        w.Reklame.Altern(Instandhaltung.TageJeJahr); // ein Jahr ohne Pflege
        s = w.Reklame.Schilder[0];
        Assert.True(s.Zustand < w.Reklame.Regeln.FlackernUnter);
        Assert.True(w.Reklame.Flackert(s));
        double z = s.Zustand;
        w.Reklame.Hausmeistern(1);
        Assert.Equal(z + w.Reklame.Regeln.HausmeisterJeTag, w.Reklame.Schilder[0].Zustand, 6);
        double preis = w.Reklame.ReparaturEuro(w.Reklame.Schilder[0]);
        Assert.True(preis > 0);
        Assert.True(w.Reklame.Reparieren(s.Id, out _));
        Assert.Equal(1, w.Reklame.Schilder[0].Zustand, 6);
        double konto = w.Kasse.Kontostand;
        Assert.True(w.Reklame.Abreissen(s.Id));
        Assert.Equal(konto + 600 * w.Reklame.Regeln.AbrissErstattung, w.Kasse.Kontostand, 2);
        Assert.Empty(w.Reklame.Schilder);
    }

    [Fact]
    public void Prueffall145_Spielstand_speichert_Schilder()
    {
        var w = Motel(allesFrei: true);
        w.Reklame.Bauen("holzschild", Rechts(w).Id, Schildseite.Rechts, "rot", out _);
        var oben = Oben(w);
        w.Reklame.Bauen("neon", oben.Id, Schildseite.Dach, "pink", out _);
        w.Reklame.Altern(10);
        string json = Spielstand.Speichern(w);
        var w2 = Motel(allesFrei: true);
        Spielstand.Laden(w2, json);
        Assert.Equal(2, w2.Reklame.Schilder.Count);
        Assert.Equal(w.Reklame.Schilder.Select(s => (s.ArtId, s.RaumId, s.Seite, s.Farbe)), w2.Reklame.Schilder.Select(s => (s.ArtId, s.RaumId, s.Seite, s.Farbe)));
        Assert.Equal(w.Reklame.Schilder[1].Zustand, w2.Reklame.Schilder[1].Zustand, 3);
        // alter Stand ohne Schilder: leer
        var w3 = Motel();
        Spielstand.Laden(w3, Spielstand.Speichern(Motel()));
        Assert.Empty(w3.Reklame.Schilder);
        w2.Forschung.AllesFrei = true; // Laden setzt den Forschungsstand zurück
        var neu = w2.Reklame.Bauen("leuchtkasten", w2.Reklame.Schilder[1].RaumId, Schildseite.Links, "rot", out var gn); Assert.True(neu is not null, gn); // Ids laufen weiter
        Assert.Equal(3, w2.Reklame.Schilder.Select(s => s.Id).Distinct().Count());
    }
}
