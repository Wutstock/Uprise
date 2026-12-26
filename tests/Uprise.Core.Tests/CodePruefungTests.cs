using Uprise.Core.Hilfe;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Fehler aus der Code-Durchsicht vom 26.12.2026: Jeder behobene Fehler hat hier seinen Prüffall.</summary>
public class CodePruefungTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    [Fact]
    public void Wetterlasten_melden_nur_echte_Aenderungen()
    {
        var w = Motel();
        w.Schnee.Setzen(30);
        int gemeldet = 0;
        w.Bauwerk.Geaendert += () => gemeldet++;
        for (int i = 0; i < 5; i++) w.Schnee.NachAenderung(new List<Meldung>());
        Assert.Equal(0, gemeldet); // sonst rechnet das Spiel bei Schnee jedes Bild die ganze Statik neu
        w.Bauwerk.WetterlastenSetzen(Array.Empty<Testlast>());
        Assert.Equal(1, gemeldet);
        w.Schnee.NachAenderung(new List<Meldung>());
        Assert.Equal(2, gemeldet);
    }

    [Fact]
    public void Abgerissener_Imbiss_gibt_kein_Geld_zurueck()
    {
        var w = Motel();
        w.Zeit.SetzeTempo(1);
        w.Zeit.Voranschreiten(26);
        int tag = w.Kalender.Tag;
        w.Gaeste.EssenGebucht = (tag, 5, 2); // mittags bezahlt; Imbiss und Restaurant stehen danach nicht mehr
        w.Gaeste.Zwischenabrechnung(tag, 24 * 60, 0);
        Assert.Equal(0, w.Kasse.Summe(tag, tag, b => b.Gruppe == Uprise.Core.Geld.Buchungsgruppe.Imbiss), 2);
        Assert.Equal((tag, 5, 2), w.Gaeste.EssenGebucht); // vorher: „Imbiss: -5 Gäste“ und Geld zurück
    }

    [Fact]
    public void Kurzinfo_rechnet_hoechstens_alle_halbe_Sekunde_neu()
    {
        var speicher = new Textspeicher();
        int gerechnet = 0;
        string Rechnen() => $"Text {++gerechnet}";
        for (int i = 0; i < 24; i++) Assert.Equal("Text 1", speicher.Holen("r1", 0.02, Rechnen)); // 0,48 s
        Assert.Equal("Text 2", speicher.Holen("r1", 0.05, Rechnen));  // Zeit um: aktuelle Werte
        Assert.Equal("Text 3", speicher.Holen("r2", 0.01, Rechnen));  // anderer Raum: sofort
        speicher.Vergessen();
        Assert.Equal("Text 4", speicher.Holen("r2", 0.01, Rechnen));
    }

    [Fact]
    public void Stockwerk_im_Bau_zaehlt_noch_nicht_fuer_den_Meilenstein()
    {
        var w = Motel();
        var unten = w.Raumplan.Raeume.Where(r => r.Stockwerk == 0).MaxBy(r => r.BisM)!;
        var oben = w.Raumplan.Einrichten("zimmer_einfach", unten.BisM - 4, unten.BisM, 1, out var grund, imBau: true);
        Assert.True(oben is not null, grund);
        w.Zeit.SetzeTempo(1);
        w.Zeit.Voranschreiten(2);
        Assert.Equal(1, w.Meilensteine.Rekorde[Meilensteine.Stockwerke].Hoechst);
        w.Raumplan.Fertigstellen(oben!.Id);
        w.Zeit.Voranschreiten(2);
        Assert.Equal(2, w.Meilensteine.Rekorde[Meilensteine.Stockwerke].Hoechst);
    }

    [Fact]
    public void Schild_am_abgerissenen_Raum_belegt_keinen_Platz()
    {
        var w = Motel();
        w.Forschung.AllesFrei = true;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 20000, null);
        var unten = w.Raumplan.Raeume.Where(r => r.Stockwerk == 0).MaxBy(r => r.BisM)!;
        Raum Oben()
        {
            var r = w.Raumplan.Einrichten("zimmer_einfach", unten.BisM - 4, unten.BisM, 1, out var g, imBau: true);
            Assert.True(r is not null, g);
            w.Raumplan.Fertigstellen(r!.Id);
            return w.Raumplan.Finde(r.Id)!;
        }
        var alt = Oben();
        Assert.NotNull(w.Reklame.Bauen("neon", alt.Id, Schildseite.Dach, "blau", out _));
        w.Raumplan.Entfernen(alt.Id);
        Assert.Null(w.Reklame.Grund("neon", Oben(), Schildseite.Dach)); // vorher: „Es gibt schon eine Dachschrift.“
        w.Reklame.Altern(10);
        double zustand = w.Reklame.Schilder[0].Zustand;
        w.Reklame.Hausmeistern(1);
        Assert.Equal(zustand, w.Reklame.Schilder[0].Zustand); // der Hausmeister pflegt nur, was hängt
    }

    [Fact]
    public void Kalte_Oefen_stehen_im_Spielstand_und_bleiben_nicht_aus_dem_vorigen_Spiel()
    {
        var w = Motel();
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer"));
        w.Heizung.KaltSetzen(new[] { zimmer.Id });
        string kalt = Spielstand.Speichern(w), warm = Spielstand.Speichern(Motel());
        var neu = Motel();
        Spielstand.Laden(neu, kalt);
        Assert.Equal(new[] { zimmer.Id }, neu.Heizung.Kalt);
        Assert.DoesNotContain("kalteOefen\": [", warm);
        Spielstand.Laden(neu, warm);
        Assert.Empty(neu.Heizung.Kalt);
    }
}
