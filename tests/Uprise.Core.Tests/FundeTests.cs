using Uprise.Core.Boden;
using Uprise.Core.Welt;
using Xunit;

namespace Uprise.Core.Tests;

/// <summary>Paket Welt und Untergrund, Teil D: Funde beim Graben (Prueffall 110, Norman R29-2).</summary>
public class FundeTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Bauwerk.Grundstueck.BodenSetzen(new Bodenkarte(new[] { new Bodenabschnitt(0, 30, new[] { new Schicht("lehm", Schicht.Endlos) }) }, 3));
        return w;
    }

    /// <summary>Jeder Meter ein Fund: zuerst Öl (nur im Lehm, damit es hier vorkommt), sonst Münzen.</summary>
    private static Fundregeln Sicher(string art) => new(new[]
    {
        new Fundart(art, art == "oel" ? "Ölader" : "Münzschatz", art == "oel" ? 1500 : 250, art != "oel", 1.0, 0, new[] { "lehm" }, ""),
    }, Fundregeln.Standard().Vitrine);

    [Fact]
    public void Prueffall110_Graben_findet_fest_aus_Startzahl_und_Stelle()
    {
        var a = Motel();
        var b = Motel();
        var fa = new Fundbuero(Sicher("muenzen"), a.Raumplan, a.Bauwerk, a.Kasse);
        var fb = new Fundbuero(Sicher("muenzen"), b.Raumplan, b.Bauwerk, b.Kasse);
        a.Raumplan.Einrichten("abstellraum", 22, 25, -1, out _);
        b.Raumplan.Einrichten("abstellraum", 22, 25, -1, out _);
        Assert.Equal(3, fa.Offen.Count);
        Assert.Equal(fa.Offen.Select(f => f.XM), fb.Offen.Select(f => f.XM));
        // Gleiche Stelle noch einmal ausheben: nichts Neues.
        var r = a.Raumplan.Raeume.Single(x => x.Stockwerk == -1 && x.VonM == 22);
        a.Raumplan.Entfernen(r.Id);
        a.Raumplan.Einrichten("abstellraum", 22, 25, -1, out _);
        Assert.Equal(3, fa.Offen.Count);

        // Standardregeln: die Chancen sind klein, aber dasselbe Spiel findet dasselbe.
        var standard = Enumerable.Range(1, 2).Select(_ => Motel()).ToList();
        foreach (var w in standard) w.Raumplan.Einrichten("abstellraum", 18, 28, -1, out _);
        Assert.Equal(standard[0].Funde.Offen.Select(f => f.ArtId + f.XM), standard[1].Funde.Offen.Select(f => f.ArtId + f.XM));
    }

    [Fact]
    public void Prueffall110_Ausstellen_hebt_den_Ruf_Verkaufen_bucht_Geld()
    {
        var w = Motel();
        var f = new Fundbuero(Sicher("muenzen"), w.Raumplan, w.Bauwerk, w.Kasse);
        w.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _);
        Assert.Equal(2, f.Offen.Count);
        double kasse = w.Kasse.Kontostand;
        Assert.True(f.Entscheiden(f.Offen[0].Nr, ausstellen: false, out _));
        Assert.Equal(kasse + 250, w.Kasse.Kontostand, 6);
        Assert.True(f.Entscheiden(f.Offen[0].Nr, ausstellen: true, out _));
        Assert.Single(f.Sammlung);
        Assert.Equal(0, f.RufZusatz); // noch keine Vitrine
        Assert.NotNull(w.Raumplan.Einrichten("vitrine", 26, 27, 0, out var grund));
        Assert.Equal(0.05, f.RufZusatz, 6);
    }

    /// <summary>Norman R31 (22.12.2026): Ein Ausstellungsraum hat 4 Plätze und wird vor den Vitrinen gefüllt; jeder Fund darin
    /// hebt den Ruf etwas mehr als eine Vitrine. Prüffall 114.</summary>
    [Fact]
    public void Prueffall114_Ausstellungsraum_hat_vier_Plaetze_und_hebt_den_Ruf()
    {
        var w = Motel();
        var a = Fundregeln.Standard().Ausstellung!;
        Assert.Equal(4, a.Plaetze);
        var funde = Enumerable.Range(1, 6).Select(i => new Fund(i, "muenzen", 20 + i, -1)).ToList();
        w.Funde.Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), funde, 7);
        Assert.NotNull(w.Raumplan.Einrichten("vitrine", 26, 27, 0, out _));
        Assert.Equal(0.05, w.Funde.RufZusatz, 6); // 6 Funde, nur eine Vitrine: ein Fund steht, die anderen warten
        var raum = w.Raumplan.Einrichten("ausstellungsraum", 22, 26, 0, out var grund);
        Assert.True(raum is not null, grund);
        Assert.Equal(4, w.Funde.FundeIn(raum!).Count);                 // die ersten vier Funde im Raum
        Assert.Equal(5, w.Funde.InVitrine(w.Raumplan.Raeume.Single(r => r.ArtId == "vitrine"))!.Nr); // der fünfte in der Vitrine
        Assert.Equal(4 * a.RufJeFund + 0.05, w.Funde.RufZusatz, 6);
        Assert.True(a.RufJeFund > Fundregeln.Standard().Vitrine.RufJeVitrine);
    }

    [Fact]
    public void Prueffall110_Oel_laesst_sich_nicht_ausstellen()
    {
        var w = Motel();
        var f = new Fundbuero(Sicher("oel"), w.Raumplan, w.Bauwerk, w.Kasse);
        w.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _);
        Assert.False(f.Entscheiden(f.Offen[0].Nr, ausstellen: true, out var grund));
        Assert.Contains("nicht ausstellen", grund);
        Assert.True(f.Entscheiden(f.Offen[0].Nr, ausstellen: false, out _));
    }

    [Fact]
    public void Vitrine_wirkt_auf_den_Ruf_der_Spielwelt_und_bleibt_nach_dem_Laden()
    {
        var w = Motel();
        double ruf = w.Ruf;
        w.Funde.Setzen(new[] { (22, -1) }, new[] { new Fund(2, "oel", 22, -1) }, new[] { new Fund(1, "muenzen", 23, -1), new Fund(3, "fossil", 24, -1) }, 4);
        w.Raumplan.Einrichten("vitrine", 26, 27, 0, out _);
        w.Raumplan.Einrichten("vitrine", 27, 28, 0, out _);
        Assert.Equal(ruf + 0.10, w.Ruf, 6);

        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(2, neu.Funde.Sammlung.Count);
        Assert.Single(neu.Funde.Offen);
        Assert.Contains((22, -1), neu.Funde.Gegraben);
        Assert.Equal(4, neu.Funde.NaechsteNr);
        Assert.Equal(ruf + 0.10, neu.Ruf, 6);
    }
}
