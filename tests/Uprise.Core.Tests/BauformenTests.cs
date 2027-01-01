using Uprise.Core.Gaeste;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using Xunit.Abstractions;

namespace Uprise.Core.Tests;

/// <summary>Paket Bauformen Schritt 1 (Norman R46, R47-1; Bauplan Bauformen, Prüffälle 251–257).</summary>
public class BauformenTests
{
    private readonly ITestOutputHelper _aus;

    public BauformenTests(ITestOutputHelper aus) => _aus = aus;

    /// <summary>Haus von 20 bis 32 m, Stützen alle 3 m, auf einem Fundament; links und rechts frei.</summary>
    private static Spielwelt Haus(string material, int stockwerke, bool fundament = true)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Raumplan.Leeren();
        foreach (var t in w.Bauwerk.Bauteile.ToList()) w.Bauwerk.Entfernen(t.Id);
        w.Forschung.AllesFrei = true;
        w.Baufirma.Sofort = true;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Finanzierung, "Probe", 1_000_000);
        w.Bauwerk.Grundstueck.Erweitern(new[] { w.Bauwerk.Boden.Abschnitte[^1] with { VonMeter = 30, BisMeter = 60 } });
        if (fundament) Teil(w, BauteilArt.Fundament, "stahlbeton", 20, 0, 32, 0, 3);
        string decke = w.Bauwerk.Katalog.DeckenmaterialZu(material);
        for (int k = 0; k < stockwerke; k++)
        {
            for (int x = 20; x <= 32; x += 3) Teil(w, BauteilArt.Stuetze, material, x, 3 * k, x, 3 * k + 3);
            Teil(w, BauteilArt.Decke, decke, 20, 3 * k + 3, 32, 3 * k + 3);
        }
        return w;
    }

    private static Bauteil Teil(Spielwelt w, BauteilArt art, string material, double x1, double y1, double x2, double y2, int tiefe = 0)
    {
        var b = w.Bauwerk.Hinzufuegen(art, material, Punkt.AusMetern(x1, y1), Punkt.AusMetern(x2, y2), out var grund, tiefe);
        Assert.True(b is not null, grund);
        return b!;
    }

    private static Raum Bauen(Spielwelt w, string art, int von, int bis, int stockwerk, string material = "stahl")
    {
        var angebot = w.Raumbau.Anbieten(art, von, bis, stockwerk, material);
        Assert.True(angebot.Moeglich, angebot.Grund);
        var raum = w.Raumbau.Bauen(angebot, out var grund);
        Assert.True(raum is not null, grund);
        return raum!;
    }

    private static double Hoechste(Spielwelt w) => w.Bauwerk.Statik.Teile.Values.Max(t => t.Auslastung);

    [Fact] // Prüffall 251
    public void Decke_auf_herausragendem_Traeger_ist_getragen_und_wird_gerechnet()
    {
        var w = Haus("stahl", 2);
        Assert.False(w.Bauwerk.Pruefe(BauteilArt.Decke, "stahl", Punkt.AusMetern(32, 3), Punkt.AusMetern(35, 3)).Erlaubt);
        var traeger = Teil(w, BauteilArt.Traeger, "stahl", 29, 2.5, 35, 2.5);
        double vorher = w.Bauwerk.Statik.Fuer(traeger.Id)!.Auslastung;
        var decke = Teil(w, BauteilArt.Decke, "stahl", 32, 3, 35, 3);
        Assert.Empty(Tragpruefung.HaengendeBauteile(w.Bauwerk.Bauteile));
        Assert.NotNull(w.Bauwerk.Statik.Fuer(decke.Id));
        Assert.True(w.Bauwerk.Statik.Fuer(traeger.Id)!.Auslastung > vorher * 1.2);
    }

    [Fact] // Prüffall 251: ein zu kurzer Träger trägt die Decke nicht, zwei aneinandergeschraubte schon
    public void Traeger_muss_die_ganze_Decke_tragen_und_laesst_sich_verlaengern()
    {
        var w = Haus("stahl", 2);
        Teil(w, BauteilArt.Traeger, "stahl", 29, 2.5, 34, 2.5);
        Assert.False(w.Bauwerk.Pruefe(BauteilArt.Decke, "stahl", Punkt.AusMetern(32, 3), Punkt.AusMetern(35, 3)).Erlaubt);
        Teil(w, BauteilArt.Traeger, "stahl", 34, 2.5, 35, 2.5);
        Teil(w, BauteilArt.Decke, "stahl", 32, 3, 35, 3);
        Assert.Empty(Tragpruefung.HaengendeBauteile(w.Bauwerk.Bauteile));
        // Ein Träger ganz ohne Anschluss hängt weiter in der Luft.
        Assert.False(w.Bauwerk.Pruefe(BauteilArt.Traeger, "stahl", Punkt.AusMetern(36, 2.5), Punkt.AusMetern(38, 2.5)).Erlaubt);
    }

    [Theory] // Prüffall 252
    [InlineData("holz", 3, 3, true)]
    [InlineData("holz", 3, 5, false)]
    [InlineData("stahlbeton", 6, 4, true)]
    [InlineData("stahlbeton", 6, 6, false)]
    [InlineData("stahl", 6, 6, true)]
    public void Zimmer_ragt_je_nach_Material_ueber_die_Kante(string material, int stockwerke, int meter, bool geht)
    {
        var w = Haus(material, stockwerke);
        foreach (bool links in new[] { false, true })
        {
            var a = links ? w.Raumbau.Anbieten("zimmer_einfach", 20 - meter, 20, 1, material) : w.Raumbau.Anbieten("zimmer_einfach", 32, 32 + meter, 1, material);
            _aus.WriteLine($"{material} {meter} m: {a.Grund ?? "geht"}, Träger {a.NeueTeile.Count(t => t.Art == BauteilArt.Traeger)}, {a.GesamtEuro:0} €");
            Assert.Equal(geht, a.Moeglich);
            Assert.Equal(meter, a.UeberstandM);
            Assert.Equal(1, a.NeueTeile.Count(t => t.Art == BauteilArt.Traeger && t.LaengeMeter == meter + 3 && t.Start.YMeter == 2.5));
            if (!geht) Assert.Contains("Tipp: kürzer bauen", a.Grund);
        }
        if (!geht) return;
        Bauen(w, "zimmer_einfach", 32, 32 + meter, 1, material);
        Assert.Empty(Tragpruefung.HaengendeBauteile(w.Bauwerk.Bauteile));
        Assert.InRange(Hoechste(w), 0.1, 1.0);
    }

    [Fact] // Prüffall 252: geht gerade noch, aber mit Warnung (Schnee und Alter kommen später dazu)
    public void Knapper_Ueberstand_warnt()
    {
        var w = Haus("holz", 3);
        var knapp = w.Raumbau.Anbieten("zimmer_einfach", 32, 36, 1);
        Assert.True(knapp.Moeglich, knapp.Grund);
        Assert.Contains("Knapp", knapp.Hinweis);
        Assert.Null(w.Raumbau.Anbieten("zimmer_einfach", 32, 35, 1).Hinweis);
    }

    [Fact] // Prüffall 252: übereinander, weiter hinaus und ohne Haus daneben
    public void Ueberstaende_lassen_sich_stapeln_und_verlaengern()
    {
        var w = Haus("stahl", 6);
        for (int k = 1; k <= 3; k++) Bauen(w, "zimmer_einfach", 32, 35, k);
        Bauen(w, "zimmer_einfach", 35, 38, 1); // der Träger wird angeschraubt
        Assert.Empty(Tragpruefung.HaengendeBauteile(w.Bauwerk.Bauteile));
        Assert.InRange(Hoechste(w), 0.1, 1.0);
        Assert.False(w.Raumbau.Anbieten("zimmer_einfach", 42, 45, 1, "stahl").Moeglich); // ohne Verbindung zum Haus
    }

    [Fact] // Prüffall 252: am Startmotel hält 3 m erst, wenn daneben schon ein Zimmer steht; der Tipp sagt es
    public void Am_Motel_hilft_ein_Zimmer_daneben()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Baufirma.Sofort = true;
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Finanzierung, "Probe", 10_000);
        Assert.Contains("daneben ein Zimmer", w.Raumbau.Anbieten("zimmer_einfach", 15, 18, 1).Grund);
        Bauen(w, "abstellraum", 13, 15, 1, "holz");
        Bauen(w, "zimmer_einfach", 15, 18, 1, "holz");
        Assert.InRange(Hoechste(w), 0.1, 1.0);
    }

    [Fact] // Normale Räume bekommen keine Kragträger (Preise bleiben wie in 0.10.0)
    public void Ohne_Ueberstand_kein_Traeger()
    {
        var w = Haus("holz", 2);
        foreach (var (von, bis, k) in new[] { (20, 23, 1), (21, 25, 1), (29, 32, 2), (24, 28, 2) })
            Assert.DoesNotContain(w.Raumbau.Anbieten("zimmer_einfach", von, bis, k).NeueTeile, t => t.Art == BauteilArt.Traeger);
    }

    [Fact] // Prüffall 253
    public void Ohne_Traeger_stuerzt_der_Ueberstand_mit_ein()
    {
        var w = Haus("stahl", 3);
        var raum = Bauen(w, "zimmer_einfach", 32, 35, 1);
        var traeger = w.Bauwerk.Bauteile.Single(t => t.Art == BauteilArt.Traeger && t.Start.YMeter == 2.5);
        var mit = Tragpruefung.GetragenVon(traeger.Id, w.Bauwerk.Bauteile.ToList());
        Assert.Contains(mit, t => t.Art == BauteilArt.Decke && t.Start.XMeter == 32 && t.Start.YMeter == 3);
        foreach (var t in mit.Append(traeger)) w.Bauwerk.Entfernen(t.Id);
        w.Raumplan.OhneDeckeEinstuerzen();
        Assert.True(w.Raumplan.Eingestuerzt(w.Raumplan.Finde(raum.Id)!));
    }

    [Fact] // Prüffall 255
    public void Eckzimmer_erst_ab_drei_Metern_auf_beiden_Seiten()
    {
        var w = Haus("stahl", 3);
        var zimmer = Bauen(w, "zimmer_einfach", 24, 27, 1);
        Assert.Equal(5, w.Bauformen.Euro(zimmer));
        Assert.Equal(5, w.Bauformen.Komfort(zimmer));
        double preis = w.Gaeste.Markt.Preis(zimmer, false), komfort = w.Gaeste.Komfortabzug(zimmer);
        var nah = Bauen(w, "abstellraum", 29, 31, 1);
        Assert.Equal(0, w.Bauformen.Euro(zimmer));
        Assert.Equal(preis - 5, w.Gaeste.Markt.Preis(zimmer, false), 6);
        Assert.Equal(komfort + 5, w.Gaeste.Komfortabzug(zimmer), 6);
        w.Raumplan.Abreissen(nah.Id);
        Bauen(w, "abstellraum", 30, 32, 1);
        Assert.Equal(5, w.Bauformen.Euro(zimmer));
        Assert.Equal(0, w.Bauformen.Euro(w.Raumplan.Raeume.Single(r => r.ArtId == "abstellraum" && r.VonM == 30)));
    }

    [Fact] // Prüffall 256
    public void Terrasse_wirkt_nur_fuers_Nachbarzimmer_und_laesst_das_Fenster()
    {
        var w = Haus("stahl", 2);
        Assert.Contains("neben ein Gästezimmer", w.Raumbau.Anbieten("terrasse", 30, 32, 2, "stahl").Grund);
        var fern = Bauen(w, "zimmer_einfach", 24, 27, 2);
        var zimmer = Bauen(w, "zimmer_komfort", 27, 32, 2);
        Assert.False(w.Raumbau.Anbieten("terrasse", 32, 37, 2, "stahl").Moeglich); // höchstens 4 m
        var angebot = w.Raumbau.Anbieten("terrasse", 32, 34, 2, "stahl");
        Assert.DoesNotContain(angebot.NeueTeile, t => t.IstSenkrecht || t.Start.YMeter > 6);
        double preis = w.Gaeste.Markt.Preis(zimmer, false);
        var terrasse = Bauen(w, "terrasse", 32, 34, 2);
        Assert.Equal(10, w.Bauformen.Euro(zimmer));
        Assert.Equal(10, w.Bauformen.Komfort(zimmer));
        Assert.Equal(0, w.Bauformen.Euro(fern));
        Assert.Equal(preis + 10, w.Gaeste.Markt.Preis(zimmer, false), 6);
        Assert.True(w.Raumplan.HatFenster(zimmer));
        Assert.Null(w.Raumplan.Wegproblem(terrasse));
        Assert.Contains("Terrasse", w.Raumbau.Anbieten("zimmer_einfach", 31, 34, 3, "stahl").Grund);
        // Zieht jemand von Hand eine Decke darüber, ist es keine Dachterrasse mehr.
        Teil(w, BauteilArt.Stuetze, "stahl", 34, 6, 34, 9);
        Teil(w, BauteilArt.Decke, "stahl", 32, 9, 34, 9);
        Assert.Equal(0, w.Bauformen.Euro(zimmer));
    }

    [Fact] // Teil E: was beim Ziehen angezeigt wird
    public void Vorschau_zeigt_Sonnen_Gewinn_und_zugebaute_Eckzimmer()
    {
        var w = Haus("stahl", 2);
        var b = w.Bauformen;
        Assert.Equal(new Bauformbonus.Vorschau(true, true, new(true, false, 5, 5), 0), b.Planen("zimmer_einfach", 24, 27, 2));
        Bauen(w, "zimmer_einfach", 24, 27, 2);
        Assert.Equal(new Bauformbonus.Vorschau(false, true, default, 1), b.Planen("zimmer_einfach", 28, 31, 2));
        Assert.Equal(1, b.Planen("abstellraum", 20, 22, 2).VerloreneEckzimmer);
        Assert.Equal(0, b.Planen("abstellraum", 30, 32, 2).VerloreneEckzimmer);
        Assert.Equal(new Bauformbonus.Gewinn(false, true, 10, 10), b.Planen("terrasse", 27, 29, 2).Gewinn);
        Bauen(w, "terrasse", 27, 29, 2);
        Assert.Equal(0, b.Planen("terrasse", 22, 24, 2).Gewinn.Euro); // eine je Zimmer reicht
    }

    [Fact] // Prüffall 256: Terrasse auf dem Dach darunter, ohne neues Tragwerk
    public void Terrasse_auf_einer_Stufe_kostet_nur_den_Ausbau()
    {
        var w = Haus("holz", 1);
        Bauen(w, "zimmer_einfach", 20, 23, 1, "holz");
        var a = w.Raumbau.Anbieten("terrasse", 23, 26, 1, "holz");
        Assert.True(a.Moeglich, a.Grund);
        Assert.Empty(a.NeueTeile);
        Assert.Equal(100, a.GesamtEuro);
    }

    [Fact] // Prüffall 257
    public void Einseitiges_Gewicht_warnt_vor_dem_Einsinken()
    {
        var ohne = Haus("stahl", 6, fundament: false).Raumbau.Anbieten("zimmer_einfach", 32, 38, 3, "stahl");
        var mit = Haus("stahl", 2).Raumbau.Anbieten("zimmer_einfach", 32, 35, 1, "stahl");
        _aus.WriteLine($"ohne Fundament: {ohne.Grund} {ohne.Hinweis}; mit: {mit.Grund} {mit.Hinweis}");
        Assert.Contains("einseitig", ohne.Hinweis);
        Assert.Null(mit.Hinweis);
    }

    [Fact] // Schild an der Hauswand: erst abnehmen
    public void Schild_an_der_Wand_blockiert_den_Ueberstand()
    {
        var w = Haus("stahl", 3);
        var zimmer = Bauen(w, "zimmer_einfach", 29, 32, 1);
        var art = w.Reklame.Regeln.Arten.First(a => !a.AufsDach && !a.NurErdgeschoss);
        var schild = w.Reklame.Bauen(art.Id, zimmer.Id, Schildseite.Rechts, "", out var grund);
        Assert.True(schild is not null, grund);
        Assert.Contains("Schild", w.Raumbau.Anbieten("zimmer_einfach", 32, 35, 1, "stahl").Grund);
        w.Reklame.Abreissen(schild!.Id);
        Bauen(w, "zimmer_einfach", 32, 35, 1);
    }

    [Fact] // mit Bauzeit: Die Baufirma baut den Überstand Stück für Stück
    public void Baufirma_baut_den_Ueberstand()
    {
        var w = Haus("stahl", 3);
        w.Baufirma.Sofort = false;
        var raum = Bauen(w, "zimmer_einfach", 32, 35, 1);
        Assert.True(raum.ImBau);
        var meldungen = new List<Meldung>();
        for (int i = 0; i < 400 && w.Baufirma.Auftraege.Count > 0; i++) w.Baufirma.Fortschreiten(1, meldungen);
        Assert.DoesNotContain(meldungen, m => m.Art == Meldungsart.Warnung);
        Assert.True(w.Raumplan.Finde(raum.Id)!.Benutzbar);
        Assert.Empty(Tragpruefung.HaengendeBauteile(w.Bauwerk.Bauteile));
    }

    [Fact] // gefunden in der Eingabeprobe: über dem Überstand steht schon ein Zimmer
    public void Zimmer_zwischen_zwei_Ueberstaenden()
    {
        var w = Haus("stahl", 4);
        Bauen(w, "zimmer_einfach", 32, 35, 1);
        Bauen(w, "zimmer_standard", 32, 36, 3);
        var angebot = w.Raumbau.Anbieten("zimmer_einfach", 32, 35, 2, "stahl");
        foreach (var t in angebot.NeueTeile) _aus.WriteLine($"{t}");
        Assert.True(angebot.Moeglich, angebot.Grund);
        w.Baufirma.Sofort = false;
        Assert.NotNull(w.Raumbau.Bauen(angebot, out _));
        var m = new List<Meldung>();
        for (int i = 0; i < 400 && w.Baufirma.Auftraege.Count > 0; i++) w.Baufirma.Fortschreiten(1, m);
        foreach (var x in m) _aus.WriteLine($"{x}");
        Assert.DoesNotContain(m, x => x.Art == Meldungsart.Warnung);
    }

    [Fact] // Risiko aus dem Bauplan: Leitungen sind im Überstand noch nie verlegt worden
    public void Kabel_und_Rohr_reichen_bis_in_den_Ueberstand()
    {
        var w = Haus("stahl", 3);
        Bauen(w, "zimmer_einfach", 32, 38, 1);
        foreach (string material in new[] { "kupfer_duenn", "verzinkt" })
            Assert.True(w.Baufirma.LeitungsWeg(material, Punkt.AusMetern(26, 3), Punkt.AusMetern(37, 3), out var grund) is { Count: > 0 }, grund);
    }
}
