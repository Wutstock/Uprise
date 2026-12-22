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
    public void Prueffall110_Behalten_legt_ins_Inventar_Verkaufen_bucht_Geld()
    {
        var w = Motel();
        var f = new Fundbuero(Sicher("muenzen"), w.Raumplan, w.Bauwerk, w.Kasse);
        w.Raumplan.Einrichten("abstellraum", 22, 25, -1, out _);
        Assert.Equal(3, f.Offen.Count);
        double kasse = w.Kasse.Kontostand;
        Assert.True(f.Entscheiden(f.Offen[0].Nr, behalten: false, out _));
        Assert.Equal(kasse + 250, w.Kasse.Kontostand, 6);
        Assert.True(f.Entscheiden(f.Offen[0].Nr, behalten: true, out _));
        Assert.Single(f.Inventar);
        // Aus dem Inventar später verkaufen.
        Assert.True(f.Entscheiden(f.Offen[0].Nr, behalten: true, out _));
        Assert.True(f.Verkaufen(f.Inventar[1].Nr, out _));
        Assert.Equal(kasse + 500, w.Kasse.Kontostand, 6);
        Assert.Single(f.Inventar);
    }

    /// <summary>Norman 22.12.2026: Eine neue Vitrine ist leer. Der Spieler legt einen Fund aus dem Inventar in ihren Platz,
    /// erst dann wirkt er; herausnehmen legt ihn zurück. Prüffall 115.</summary>
    [Fact]
    public void Prueffall115_Vitrine_ist_leer_bis_der_Spieler_einen_Fund_hineinlegt()
    {
        var w = Motel();
        double ruf = w.Ruf;
        w.Funde.Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), new[] { new Fund(1, "muenzen", 23, -1), new Fund(2, "oel", 24, -1) }, 3);
        var vitrine = w.Raumplan.Einrichten("vitrine", 26, 27, 0, out _)!;
        Assert.Equal(new Fund?[] { null }, w.Funde.PlaetzeVon(vitrine));
        Assert.Equal(ruf, w.Ruf, 6);
        Assert.False(w.Funde.Einlegen(vitrine, 0, 2, out var grund)); // Öl nur verkaufen
        Assert.Contains("nicht ausstellen", grund);
        Assert.True(w.Funde.Einlegen(vitrine, 0, 1, out _));
        Assert.Equal(1, w.Funde.InVitrine(vitrine)!.Nr);
        Assert.Equal(ruf + 0.05, w.Ruf, 6);
        Assert.Single(w.Funde.Inventar); // nur noch das Öl
        w.Funde.Herausnehmen(vitrine, 0);
        Assert.Equal(2, w.Funde.Inventar.Count);
        Assert.Equal(ruf, w.Ruf, 6);
        // Abriss: der Fund liegt wieder im Inventar.
        w.Funde.Einlegen(vitrine, 0, 1, out _);
        w.Raumplan.Entfernen(vitrine.Id);
        Assert.Equal(2, w.Funde.Inventar.Count);
    }

    /// <summary>Norman R31 (22.12.2026): Ein Ausstellungsraum hat 4 Plätze; jeder Fund darin hebt den Ruf etwas mehr als eine
    /// Vitrine, seltene Stücke (Dinosaurierknochen) mehr. Prüffall 114.</summary>
    [Fact]
    public void Prueffall114_Ausstellungsraum_hat_vier_Plaetze_und_hebt_den_Ruf()
    {
        var w = Motel();
        var regeln = Fundregeln.Standard();
        var a = regeln.Ausstellung!;
        Assert.Equal(4, a.Plaetze);
        var funde = Enumerable.Range(1, 5).Select(i => new Fund(i, i == 5 ? "dinoknochen" : "muenzen", 20 + i, -1)).ToList();
        w.Funde.Setzen(Array.Empty<(int, int)>(), Array.Empty<Fund>(), funde, 6);
        var raum = w.Raumplan.Einrichten("ausstellungsraum", 22, 26, 0, out var grund);
        Assert.True(raum is not null, grund);
        Assert.Equal(4, w.Funde.PlaetzeVon(raum!).Count);
        for (int i = 0; i < 4; i++) Assert.True(w.Funde.Einlegen(raum!, i, i + 1, out _));
        Assert.Equal(4 * a.RufJeFund, w.Funde.RufZusatz, 6);
        Assert.True(a.RufJeFund > regeln.Vitrine.RufJeVitrine);
        // Dinosaurierknochen statt Münzen in Platz 0: zählt dreifach, die Münzen gehen zurück ins Inventar.
        Assert.True(w.Funde.Einlegen(raum!, 0, 5, out _));
        Assert.Equal((3 + 3) * a.RufJeFund, w.Funde.RufZusatz, 6);
        Assert.Single(w.Funde.Inventar);
    }

    /// <summary>Norman 22.12.2026: Blindgänger sperrt die Kellerbaustelle, bis der Räumdienst kommt; normal 300 € und 24 Std.,
    /// Express teurer und kürzer. Prüffall 116.</summary>
    [Fact]
    public void Prueffall116_Blindgaenger_sperrt_den_Keller_bis_zum_Raeumdienst()
    {
        var w = Motel();
        var bombe = new Fundart("blindgaenger", "Blindgänger", -300, false, 1.0, 0, new[] { "lehm" }, "", Blindgaenger: true, RuheStunden: 24);
        var regeln = Fundregeln.Standard();
        var f = new Fundbuero(new Fundregeln(new[] { bombe }, regeln.Vitrine, null, regeln.Markt), w.Raumplan, w.Bauwerk, w.Kasse);
        double kasse = w.Kasse.Kontostand;
        Assert.NotNull(w.Raumplan.Einrichten("abstellraum", 22, 24, -1, out _)); // 2 Meter, je ein Blindgänger
        Assert.Equal(2, f.Offen.Count);
        Assert.True(f.BaustelleRuht); // gesperrt, noch bevor entschieden ist
        Assert.Equal(new[] { Fundwahl.Raeumdienst, Fundwahl.Express }, f.Wahlen(f.Offen[0]));
        Assert.False(f.Entscheiden(f.Offen[0].Nr, Fundwahl.Haendler, out _)); // eine Bombe verkauft man nicht
        Assert.True(f.Entscheiden(f.Offen[0].Nr, Fundwahl.Raeumdienst, out _));
        Assert.True(f.Entscheiden(f.Offen[0].Nr, Fundwahl.Express, out _));
        Assert.Equal(kasse - 300 - regeln.Markt!.ExpressEuro, w.Kasse.Kontostand, 6);
        Assert.Equal(24, f.RuhtNochStunden, 6);
        f.Fortschreiten(24, new List<Uprise.Core.Versagen.Meldung>());
        Assert.False(f.BaustelleRuht);
    }

    [Fact]
    public void Blindgaenger_laesst_nur_die_Kelleraufträge_ruhen()
    {
        var w = Motel();
        w.Raumplan.Erforscht = _ => true;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 20000);
        w.Funde.Setzen(Array.Empty<(int, int)>(), new[] { new Fund(1, "blindgaenger", 5, -1) }, Array.Empty<Fund>(), 2);
        Assert.True(w.Funde.BaustelleRuht);
        var keller = w.Raumbau.Bauen(w.Raumbau.Anbieten("abstellraum", 18, 21, -1), out var g1);
        Assert.True(keller is not null, g1);
        var stuetze = w.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(26, 0), Punkt.AusMetern(26, 3), out var g2);
        Assert.True(stuetze is not null, g2);
        Assert.DoesNotContain(w.Baufirma.InArbeit, a => w.Baufirma.ImKeller(a));
        Assert.Contains(w.Baufirma.InArbeit, a => !w.Baufirma.ImKeller(a));
    }

    /// <summary>Norman 22.12.2026: Schwarzmarkt zahlt mehr, kann aber auffliegen (Strafe, Ruf weg auf Zeit). Prüffall 117.</summary>
    [Fact]
    public void Prueffall117_Schwarzmarkt_zahlt_mehr_und_kann_auffliegen()
    {
        var regeln = Fundregeln.Standard();
        var m = regeln.Markt!;
        int aufgeflogen = 0;
        for (int nr = 1; nr <= 40; nr++)
        {
            var w = Motel();
            double ruf = w.Ruf, kasse = w.Kasse.Kontostand;
            w.Funde.Setzen(Array.Empty<(int, int)>(), new[] { new Fund(nr, "muenzen", 5, -1) }, Array.Empty<Fund>(), nr + 1);
            var aus = w.Funde.Auswirkungen(w.Funde.Offen[0], Fundwahl.Schwarzmarkt);
            Assert.Contains(aus, a => a.Gut) ;
            Assert.Contains(aus, a => !a.Gut);
            Assert.True(w.Funde.Entscheiden(nr, Fundwahl.Schwarzmarkt, out _));
            if (w.Kasse.Kontostand < kasse + 250 * m.SchwarzmarktFaktor - 1)
            {
                aufgeflogen++;
                Assert.Equal(kasse + 250 * m.SchwarzmarktFaktor - 250 * m.StrafeFaktor, w.Kasse.Kontostand, 6);
                Assert.Equal(ruf - m.RufMalus, w.Ruf, 6);
            }
            else Assert.Equal(ruf, w.Ruf, 6);
        }
        Assert.InRange(aufgeflogen, 4, 22); // etwa 30 % von 40
    }

    [Fact]
    public void Ausgestellte_Funde_bleiben_nach_dem_Laden_an_ihrem_Platz()
    {
        var w = Motel();
        double ruf = w.Ruf;
        w.Funde.Setzen(new[] { (22, -1) }, new[] { new Fund(2, "oel", 22, -1) }, new[] { new Fund(1, "muenzen", 23, -1), new Fund(3, "fossil", 24, -1) }, 4);
        var v1 = w.Raumplan.Einrichten("vitrine", 26, 27, 0, out _)!;
        var v2 = w.Raumplan.Einrichten("vitrine", 27, 28, 0, out _)!;
        w.Funde.Einlegen(v1, 0, 1, out _);
        w.Funde.Einlegen(v2, 0, 3, out _);
        Assert.Equal(ruf + 0.10, w.Ruf, 6);

        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(2, neu.Funde.Sammlung.Count);
        Assert.Single(neu.Funde.Offen);
        Assert.Contains((22, -1), neu.Funde.Gegraben);
        Assert.Equal(4, neu.Funde.NaechsteNr);
        Assert.Equal(3, neu.Funde.InVitrine(neu.Raumplan.Raeume.Single(r => r.Id == v2.Id))!.Nr);
        Assert.Equal(ruf + 0.10, neu.Ruf, 6);
    }
}
