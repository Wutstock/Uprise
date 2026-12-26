using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Stromnetz (Norman 26.12.2026, N-1 und N-2): Starkstrom, Hauptrohr, Aufwerten, Trafostation (Prüffälle 202–211).</summary>
public class StromnetzTests
{
    private static readonly Leitungsregeln Regeln = Leitungsregeln.Standard();
    private static readonly IReadOnlySet<int> Keine = new HashSet<int>();

    private static Leitung Kabel(int id, double vonM, double bisM, string material = "starkstrom", double yM = 3) =>
        Leitung.Gerade(id, Regeln[material].Medium, material, Punkt.AusMetern(vonM, yM), Punkt.AusMetern(bisM, yM), fertig: true);

    /// <summary>Hausanschluss bei 0 m; Räume mit ihrem Bedarf, Räume mit Leistung in <paramref name="erzeuger"/>.</summary>
    private static (Lastergebnis Ergebnis, double ErzeugerKw) Rechne(Leitung[] kabel, double hausKw, (Raum Raum, double Kw)[] raeume,
        Dictionary<int, double>? erzeuger = null, params int[] stationen)
    {
        var verbraucher = raeume.Select(r => new Verbraucher(r.Raum.Id, Anschlusspruefung.Anschlusspunkte(r.Raum, 3, kabel), r.Kw)).ToList();
        return new Stromnetz(Punkt.AusMetern(0, 3), kabel, Regeln.Kapazitaet, verbraucher).Rechne(hausKw, erzeuger ?? new(), stationen.ToHashSet(), Keine);
    }

    private static Raum Zimmer(int id, int vonM) => new(id, "zimmer_einfach", vonM, vonM + 4, 0);
    private static Raum Trafo(int id, int vonM) => new(id, "trafostation", vonM, vonM + 4, 0);

    private static Spielwelt Motel(params string[] erforscht)
    {
        var w = SpielsimulationTests.Motel(3);
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Test", 50000);
        w.Leitungen.Erforscht = erforscht.Contains;
        return w;
    }

    [Fact]
    public void Prueffall202_Forschungsweg_und_Werte_passen_zusammen()
    {
        var f = Uprise.Core.Wissen.Forschungsregeln.Standard();
        Assert.Contains("elektrik1", f.Finde("elektrik2")!.Voraussetzungen);
        Assert.Contains("elektrik2", f.Finde("elektrik3")!.Voraussetzungen);
        Assert.Equal("elektrik3", Raumkatalog.Standard()["trafostation"].Forschung);
        var v = Versorgungsregeln.Standard();
        // Anschluss und stärkstes Kabel (Rohr) derselben Forschung passen zusammen.
        Assert.Equal(("elektrik2", Regeln["starkstrom"].Kapazitaet), (Regeln["starkstrom"].Forschung, v.StufenStrom[^1].Kapazitaet));
        Assert.Equal(("sanitaer3", Regeln["hauptrohr"].Kapazitaet), (Regeln["hauptrohr"].Forschung, v.StufenWasser[^1].Kapazitaet));
        Assert.Equal("sanitaer3", v.StufenWasser[^1].Forschung);
        Assert.Equal(100, v.Einspeisung("trafostation", Medium.Strom));
        Assert.Equal(0, v.Einspeisung("trafostation", Medium.Wasser));
        Assert.Equal(0, v.Einspeisung("technikraum", Medium.Strom));
    }

    [Fact]
    public void Prueffall203_Anschluss_und_Leitung_erst_nach_der_Forschung()
    {
        var ohne = Motel("elektrik1");
        Assert.True(ohne.Versorgung.Haus.Vergroessern(Medium.Strom, ohne.Kasse, ohne.Leitungen.Erforscht, out _));
        Assert.False(ohne.Versorgung.Haus.Vergroessern(Medium.Strom, ohne.Kasse, ohne.Leitungen.Erforscht, out var grund));
        Assert.Contains("Elektrik 2", grund);
        var kabel = ohne.Leitungen.Fertige(Medium.Strom).First();
        Assert.Contains("erforscht", ohne.Baufirma.LeitungenAufwertung(new[] { kabel.Id }, "starkstrom").Grund);

        var mit = Motel("elektrik1", "elektrik2");
        Assert.True(mit.Versorgung.Haus.Vergroessern(Medium.Strom, mit.Kasse, mit.Leitungen.Erforscht, out _));
        Assert.True(mit.Versorgung.Haus.Vergroessern(Medium.Strom, mit.Kasse, mit.Leitungen.Erforscht, out grund), grund);
        Assert.Equal(60, mit.Versorgung.Haus.Kapazitaet(Medium.Strom), 6);
    }

    [Fact]
    public void Prueffall204_Aufwerten_behaelt_den_Weg_und_das_alte_Kabel_versorgt_bis_zuletzt()
    {
        var w = Motel("elektrik1", "elektrik2");
        var alt = w.Leitungen.Fertige(Medium.Strom).First(l => !l.IstSenkrecht);
        int versorgt = w.Raumplan.Raeume.Count(w.Versorgung.HatStrom);
        double vorher = w.Kasse.Kontostand;
        var angebot = w.Baufirma.LeitungenAufwertung(new[] { alt.Id }, "starkstrom");
        Assert.Equal(alt.LaengeMeter * (14 - 0.3 * Regeln[alt.MaterialId].PreisJeMeter), angebot.PreisEuro, 6);
        Assert.True(w.Baufirma.LeitungenAufwerten(angebot, out var grund), grund);
        Assert.Equal(vorher - angebot.PreisEuro, w.Kasse.Kontostand, 2);
        Assert.Contains("schon einen Auftrag", w.Baufirma.LeitungenAufwertung(new[] { alt.Id }, "starkstrom").Grund);
        Assert.Equal(alt.MaterialId, w.Leitungen.Finde(alt.Id)!.MaterialId);
        Assert.Equal(versorgt, w.Raumplan.Raeume.Count(w.Versorgung.HatStrom));

        // Auch über Speichern und Laden hinweg wird der Auftrag fertig.
        var geladen = SpielsimulationTests.Motel(3);
        Spielstand.Laden(geladen, Spielstand.Speichern(w));
        for (int i = 0; i < 96 && geladen.Leitungen.Finde(alt.Id)!.MaterialId != "starkstrom"; i++) geladen.Zeit.Voranschreiten(1);
        var neu = geladen.Leitungen.Finde(alt.Id)!;
        Assert.Equal("starkstrom", neu.MaterialId);
        Assert.Equal((alt.Start, alt.Ende), (neu.Start, neu.Ende));
    }

    [Fact]
    public void Prueffall205_Dickes_Kabel_passt_auch_beim_Aufwerten_nicht_in_eine_normale_Wand()
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        Assert.True(bw.Hinzufuegen(BauteilArt.Wand, "mauerwerk", Punkt.AusMetern(4, 0), Punkt.AusMetern(4, 3), out var g) is not null, g);
        var plan = new Leitungsplan(Regeln, new Leitungsplatz(bw, new Raumplan(bw, Raumkatalog.Standard()), Regeln));
        plan.Einsetzen(Leitung.Gerade(1, Medium.Strom, "kupfer_duenn", Punkt.AusMetern(4, 0), Punkt.AusMetern(4, 3), fertig: true));
        Assert.Contains("Installationswand", plan.AufwertenGrund(plan.Finde(1)!, "starkstrom"));
        Assert.Contains("nicht stärker", plan.AufwertenGrund(plan.Finde(1)!, "kupfer_duenn"));
        Assert.Contains("nicht stärker", plan.AufwertenGrund(plan.Finde(1)!, "hauptrohr"));
    }

    [Fact]
    public void Prueffall206_Trafostation_versorgt_den_Anbau_ohne_Kabel_zum_Haus()
    {
        var kabel = new[] { Kabel(1, 0, 10), Kabel(2, 20, 40) };
        var raeume = new[] { (Zimmer(1, 2), 5.0), (Zimmer(2, 30), 50.0), (Trafo(3, 20), 0.0) };
        var ohne = Rechne(kabel, 12, raeume);
        Assert.False(ohne.Ergebnis.Angeschlossen(2));
        var mit = Rechne(kabel, 12, raeume, new() { [3] = 100 }, 3);
        Assert.Equal(1, mit.Ergebnis.Anteil[1]);
        Assert.Equal(1, mit.Ergebnis.Anteil[2]);
        Assert.Equal(100, mit.ErzeugerKw);
        Assert.Equal(new[] { 2 }, mit.Ergebnis.Weg(2));
        Assert.Contains(2, mit.Ergebnis.AmNetz);
        Assert.Empty(mit.Ergebnis.Ueberlastet);
    }

    [Fact]
    public void Prueffall207_Verbundene_Startpunkte_liefern_gemeinsam_und_teilen_sich_die_Kabel()
    {
        // Je 40 kW links am Haus und rechts an der Station: ein Startpunkt allein würde das 60-kW-Kabel überlasten.
        var kabel = new[] { Kabel(1, 0, 40) };
        var raeume = new[] { (Zimmer(1, 2), 40.0), (Zimmer(2, 28), 40.0), (Trafo(3, 34), 0.0) };
        Assert.Contains(1, Rechne(kabel, 200, raeume).Ergebnis.Ueberlastet);
        var e = Rechne(kabel, 60, raeume, new() { [3] = 100 }, 3).Ergebnis;
        Assert.Empty(e.Ueberlastet);
        Assert.Equal(40, e.Last[1], 6);
        Assert.Equal(80.0 / 160, e.HausanschlussAuslastung, 6);
        Assert.All(e.Anteil.Values, a => Assert.Equal(1, a));
    }

    [Fact]
    public void Prueffall208_Generator_zaehlt_bei_dem_Netz_an_dem_er_haengt()
    {
        var kabel = new[] { Kabel(1, 0, 10), Kabel(2, 20, 40) };
        var generator = new Raum(4, "technikraum", 36, 39, 0);
        var raeume = new[] { (Zimmer(1, 2), 15.0), (Zimmer(2, 30), 25.0), (Trafo(3, 20), 0.0), (generator, 0.0) };
        var e = Rechne(kabel, 12, raeume, new() { [3] = 20, [4] = 10 }, 3).Ergebnis;
        Assert.Equal(1, e.Anteil[2]); // 20 + 10 kW im Anbau
        Assert.Equal(0, e.Anteil[1]); // im Haus hilft er nicht: 15 von 12 kW
    }

    [Fact]
    public void Prueffall209_Ohne_Station_rechnet_das_Netz_wie_vorher()
    {
        var kabel = new[] { Kabel(1, 0, 20, "kupfer_duenn") };
        var raeume = new[] { (Zimmer(1, 2), 5.0), (Zimmer(2, 8), 5.0), (Zimmer(3, 14), 5.0) };
        var neu = Rechne(kabel, 12, raeume).Ergebnis;
        var alt = Lastrechnung.Rechne(Medium.Strom, kabel, Punkt.AusMetern(0, 3), 12, Regeln.Kapazitaet,
            raeume.Select(r => new Verbraucher(r.Item1.Id, Anschlusspruefung.Anschlusspunkte(r.Item1, 3, kabel), r.Item2)).ToList());
        Assert.Equal(alt.Anteil, neu.Anteil);
        Assert.Equal(alt.Last, neu.Last);
        Assert.Equal(alt.Ueberlastet, neu.Ueberlastet);
        Assert.Equal(0, neu.Anteil[3]);
    }

    [Fact]
    public void Prueffall210_Trafostation_im_Spiel_speist_ein_kostet_und_brummt()
    {
        var w = Motel("elektrik1", "elektrik2", "elektrik3");
        double vorher = w.Versorgung.Gesamtleistung(Medium.Strom);
        // Sie ersetzt ein Zimmer im Erdgeschoss: gleicher Platz, das Kabel darüber liegt schon.
        var zimmer = w.Raumplan.Raeume.First(r => r.Stockwerk == 0 && r.ArtId.StartsWith("zimmer") && w.Versorgung.Angeschlossen(r, Medium.Strom));
        w.Raumplan.Entfernen(zimmer.Id);
        w.Raumplan.Einsetzen(zimmer with { ArtId = "trafostation", Ofen = false });
        var trafo = w.Raumplan.Finde(zimmer.Id)!;
        Assert.True(w.Versorgung.Angeschlossen(trafo, Medium.Strom));
        Assert.Equal(vorher + 100, w.Versorgung.Gesamtleistung(Medium.Strom), 6);
        Assert.Contains(w.Versorgung.Tagesposten(1), p => p.Text == "Trafostation" && p.Betrag == 10 && p.RaumId == trafo.Id);
        Assert.Contains("100", w.Auskunft.Raum(trafo, Jahreszeit.Winter));
        Assert.True(Komfort.Laermregeln.Standard().Quellen["trafostation"].Laut > Komfort.Laermregeln.Standard().Quellen["technikraum"].Laut);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Prueffall211_Trafostation_nur_im_Keller_oder_Erdgeschoss(int stockwerk, bool erlaubt)
    {
        var plan = new Raumplan(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Raumkatalog.Standard()) { Erforscht = _ => true };
        var p = plan.Pruefe("trafostation", 0, 4, stockwerk, deckePruefen: false);
        Assert.Equal(!erlaubt, p.Grund?.Contains("nur im Keller oder im Erdgeschoss") ?? false);
        Assert.False(plan.Pruefe("trafostation", 0, 3, stockwerk, deckePruefen: false).Erlaubt); // schmaler als 4 m
    }

    [Fact]
    public void Prueffall212_Der_Tipp_nennt_immer_den_naechsten_Schritt()
    {
        var erforscht = new HashSet<string>();
        var w = Motel();
        w.Leitungen.Erforscht = erforscht.Contains;
        var v = w.Versorgung;
        Assert.Contains("Elektrik 1", v.Abhilfe(Medium.Strom));
        erforscht.Add("elektrik1");
        Assert.Contains("400", v.Abhilfe(Medium.Strom));
        Assert.True(v.Haus.Vergroessern(Medium.Strom, w.Kasse, w.Leitungen.Erforscht, out _));
        Assert.Contains("Elektrik 2", v.Abhilfe(Medium.Strom));
        erforscht.Add("elektrik2");
        Assert.True(v.Haus.Vergroessern(Medium.Strom, w.Kasse, w.Leitungen.Erforscht, out _));
        Assert.Contains("Elektrik 3", v.Abhilfe(Medium.Strom));
        erforscht.Add("elektrik3");
        Assert.Contains("Trafostation bauen", v.Abhilfe(Medium.Strom));
        Assert.Contains("Sanitär 1", v.Abhilfe(Medium.Wasser));
    }

    [Fact]
    public void Prueffall213_Ganzer_Weg_zum_Anschluss_laesst_sich_zusammen_aufwerten()
    {
        var w = Motel("elektrik1", "elektrik2");
        var e = w.Versorgung.Ergebnis(Medium.Strom);
        var raum = w.Raumplan.Raeume.MaxBy(r => e.Weg(r.Id).Count)!;
        var weg = e.Weg(raum.Id);
        Assert.Equal(weg, w.Versorgung.WegZumAnschluss(w.Leitungen.Finde(weg[0])!));
        var angebot = w.Baufirma.LeitungenAufwertung(weg, "starkstrom");
        Assert.Equal(weg.Count, angebot.Leitungen.Count);
    }
}
