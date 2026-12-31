using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Meilensteine mit Belohnung (Norman 25.12.2026, R41-1 „Mischung je Gruppe“): Prüffälle 155–160.</summary>
public class MeilensteinBelohnungTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    private static Meilenstein M(Spielwelt w, string id) => w.Meilensteine.Katalog.First(m => m.Id == id);

    [Fact]
    public void Prueffall155_Stufen_und_Belohnung_je_Gruppe_aus_der_Datei()
    {
        var k = Meilensteine.Standard();
        var gruppen = k.Where(m => m.Gruppe is not null).GroupBy(m => m.Gruppe!).ToList();
        Assert.Equal(9, gruppen.Count); // 9. Gruppe „hochhaus“ seit Paket Hochbau
        foreach (var g in gruppen)
        {
            Assert.Equal(new[] { "bronze", "silber", "gold" }, g.OrderBy(m => m.Schwelle).Select(m => m.Stufe));
            Assert.All(g, m => Assert.NotNull(m.Belohnung));
        }
        Assert.Equal(new[] { 150.0, 1000, 3000 }, k.Where(m => m.Gruppe == "gaeste").OrderBy(m => m.Schwelle).Select(m => m.Belohnung!.Geld));
        Assert.Equal(new[] { 5.0, 15, 30 }, k.Where(m => m.Gruppe == "forschung").OrderBy(m => m.Schwelle).Select(m => m.Belohnung!.Fp));
        Assert.All(k.Where(m => m.Gruppe is "sterne" or "sicher" or "besondere"), m => Assert.True(m.Belohnung!.Boost is "gaeste" or "forschung"));
        Assert.Null(k.First(m => m.Id == "erster_gast").Belohnung); // Einzelstücke: nur Abzeichen
        Assert.Equal(3, Meilensteine.AbholenNachTagen);
        Assert.Equal("150 €", k.First(m => m.Id == "gaeste_5").Belohnung!.Beschreiben());
    }

    [Fact]
    public void Prueffall156_Belohnung_wartet_einmal_und_Geld_kommt_beim_Abholen()
    {
        var w = Motel();
        double vorher = w.Kasse.Kontostand;
        w.Belohnungen.Bereitlegen(M(w, "zimmer_5"), 1);
        w.Belohnungen.Bereitlegen(M(w, "zimmer_5"), 1); // nicht doppelt
        w.Belohnungen.Bereitlegen(M(w, "erster_gast"), 1); // ohne Belohnung: nichts
        Assert.Single(w.Belohnungen.Wartend);
        Assert.Equal(vorher, w.Kasse.Kontostand, 2);
        Assert.Contains("150", w.Belohnungen.Abholen("zimmer_5", 1));
        Assert.Equal(vorher + 150, w.Kasse.Kontostand, 2);
        Assert.Null(w.Belohnungen.Abholen("zimmer_5", 1)); // nur einmal
        // Prämie zählt nicht als Tagesgewinn (Finanzierung).
        Assert.Contains(w.Kasse.Buchungen, b => b.Gruppe == Buchungsgruppe.Finanzierung && b.Text.Contains("Prämie"));
        // Erreichen über die Meilensteine legt bereit (nur im Motel).
        w.Bewertung.Setzen(3.0, 3.0, Array.Empty<Uprise.Core.Gaeste.Stimme>());
        var meldungen = new List<Meldung>();
        w.Meilensteine.Messen(meldungen);
        Assert.Contains(w.Belohnungen.Wartend, x => x.MeilensteinId == "sterne_3");
        Assert.Contains(meldungen, x => x.Text.Contains("Belohnung wartet"));
        w.BelohnungenAn = false; // Schalter (alte Jahrestests)
        w.Bewertung.Setzen(4.0, 4.0, Array.Empty<Uprise.Core.Gaeste.Stimme>());
        w.Meilensteine.Messen(meldungen);
        Assert.DoesNotContain(w.Belohnungen.Wartend, x => x.MeilensteinId == "sterne_4");
    }

    [Fact]
    public void Prueffall157_Nach_drei_Tagen_automatisch_abgeholt_und_FP_gehen_nicht_verloren()
    {
        var w = Motel();
        w.Belohnungen.Bereitlegen(M(w, "forschung_5"), 4);
        var m = new List<Meldung>();
        w.Belohnungen.NeuerTag(6, m);
        Assert.Single(w.Belohnungen.Wartend);
        w.Belohnungen.NeuerTag(7, m);
        Assert.Empty(w.Belohnungen.Wartend);
        Assert.Contains(m, x => x.Text.Contains("5 FP"));
        Assert.Equal(5, w.Forschung.Gutschrift, 6); // leere Schlange: die Punkte warten
        var projekt = w.Forschung.Regeln.Projekte.First(p => !w.Forschung.Erforscht(p.Id) && p.Fp > 5);
        Assert.True(w.Forschung.Einreihen(projekt.Id, out _));
        w.Forschung.Forschen(0, m);
        Assert.Equal(0, w.Forschung.Gutschrift, 6);
        Assert.True(w.Forschung.PunkteVon(projekt.Id) >= 5 - 1e-6);
    }

    [Fact]
    public void Prueffall158_Boost_wirkt_auf_Zeit_und_verlaengert_sich()
    {
        var w = Motel();
        w.WetterAn = false;
        w.Belohnungen.Bereitlegen(M(w, "sterne_3"), 1); // 3 Tage +10 % Gäste
        w.Belohnungen.Abholen("sterne_3", 2); // Gäste von Tag 2 sind schon geplant: zählt an Tag 3, 4 und 5
        Assert.Equal(1.10, w.Belohnungen.Faktor("gaeste", 3), 6);
        Assert.Equal(1.10, w.Belohnungen.Faktor("gaeste", 5), 6);
        Assert.Equal(1.0, w.Belohnungen.Faktor("gaeste", 6), 6);
        Assert.Equal(1.0, w.Belohnungen.Faktor("forschung", 2), 6);
        w.Belohnungen.Bereitlegen(M(w, "gast_geschaeft"), 3); // noch 3 Tage dazu
        w.Belohnungen.Abholen("gast_geschaeft", 3);
        Assert.Single(w.Belohnungen.Boosts);
        Assert.Equal(8, w.Belohnungen.Boosts[0].BisTag);
        Assert.Equal(1.10, w.Gaeste.Wetterfaktor(6), 6); // wirkt auf die Anreise
        w.Belohnungen.NeuerTag(9, new List<Meldung>());
        Assert.Empty(w.Belohnungen.Boosts);
        // Automatisch um Mitternacht abgeholt: Der neue Tag wird erst danach geplant und zählt mit (Tag 13, 14, 15).
        w.Belohnungen.Bereitlegen(M(w, "sterne_3"), 10);
        w.Belohnungen.NeuerTag(13, new List<Meldung>());
        Assert.Equal(15, w.Belohnungen.Boosts[0].BisTag);
        // Forschung wirkt sofort: der Abholtag zählt mit.
        var forschung = M(w, "sicher_14");
        w.Belohnungen.Bereitlegen(forschung, 13);
        w.Belohnungen.Abholen("sicher_14", 13);
        Assert.Equal(12 + forschung.Belohnung!.Tage, w.Belohnungen.Boosts.Single(b => b.Art == "forschung").BisTag);
    }

    [Fact]
    public void Prueffall159_Spielstand_und_alter_Stand_ohne_Nachzahlung()
    {
        var w = Motel();
        w.Belohnungen.Bereitlegen(M(w, "gaeste_5"), 2);
        w.Belohnungen.Bereitlegen(M(w, "sicher_14"), 2);
        w.Belohnungen.Abholen("sicher_14", 2);
        w.LetzterEinsturzTag = 5;
        w.Forschung.Gutschrift = 7;
        var json = Spielstand.Speichern(w);
        var w2 = Motel();
        Spielstand.Laden(w2, json);
        Assert.Equal("gaeste_5", Assert.Single(w2.Belohnungen.Wartend).MeilensteinId);
        Assert.Equal(1.25, w2.Belohnungen.Faktor("forschung", 3), 6);
        Assert.Equal(5, w2.LetzterEinsturzTag);
        Assert.Equal(7, w2.Forschung.Gutschrift, 6);
        // Alter Stand: Rekord 30 Gäste, aber „gaeste_25“ noch nicht erreicht → zählt als erreicht, ohne Belohnung.
        w.Meilensteine.Uebernehmen(new[] { KeyValuePair.Create(Meilensteine.Gaeste, new Rekord(30, 9)) }, new Dictionary<string, int>());
        Assert.True(w.Meilensteine.Erreicht.ContainsKey("gaeste_25"));
        int wartend = w.Belohnungen.Wartend.Count;
        w.Meilensteine.Messen(new List<Meldung>());
        Assert.DoesNotContain(w.Belohnungen.Wartend.Skip(wartend), x => x.MeilensteinId == "gaeste_25");
        // Neues Spiel: alles leer.
        w2.NeuesMotel(3);
        Assert.Empty(w2.Belohnungen.Wartend);
        Assert.Empty(w2.Belohnungen.Boosts);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Prueffall160_Jahr_mit_Praemien_hoechstens_ein_Zehntel_der_Einnahmen(int startzahl)
    {
        var j = Balance08Tests.SpielenMit(SpielsimulationTests.Motel(startzahl, belohnungen: true), mitImbiss: false);
        var k = j.W.Kasse;
        int bis = j.W.Kalender.Tag;
        double praemien = k.Summe(1, bis, b => b.Gruppe == Buchungsgruppe.Finanzierung && b.Text.StartsWith("Prämie"));
        double einnahmen = k.Summe(1, bis, b => b.Gruppe is Buchungsgruppe.Zimmer or Buchungsgruppe.Imbiss && b.Betrag > 0);
        Assert.False(j.W.Pleite.Pleite);
        Assert.True(praemien > 0, "keine Prämie im ganzen Jahr");
        Assert.True(praemien <= 0.1 * einnahmen + 1e-6, $"Prämien {praemien:0} € bei Einnahmen {einnahmen:0} €");
    }
}
