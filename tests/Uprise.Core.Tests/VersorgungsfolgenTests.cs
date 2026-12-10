using System.Text.Json.Nodes;
using Uprise.Core;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.5, Teil C: Hausanschluss, Verbrauch, Pflicht, Kosten, Startmotel (Prueffaelle 53, 54, 57, 58).</summary>
public class VersorgungsfolgenTests
{
    private static readonly Leitungsregeln Regeln = Leitungsregeln.Standard();

    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    private static Raum Art(Spielwelt w, string art, bool kaputt = false) => w.Raumplan.Raeume.First(r => r.ArtId == art && r.Kaputt == kaputt);

    [Fact]
    public void Daten_Verbrauch_und_Hausanschluss_aus_der_Datei()
    {
        var r = Versorgungsregeln.Standard();
        Assert.Equal(10, r.Bedarf("gemeinschaftsbad", Medium.Wasser));
        Assert.Equal(0, r.Bedarf("rezeption", Medium.Wasser));
        Assert.Equal(12, r.StufenStrom[0].Kapazitaet);
        Assert.Equal(150, r.StufenWasser[1].Kapazitaet);
    }

    [Fact]
    public void Zwei_Kabel_nebeneinander_sind_nicht_verbunden_Raum_nimmt_das_kuerzere()
    {
        Punkt P(double x, double y) => Punkt.AusMetern(x, y);
        var kurz = Leitung.Gerade(1, Medium.Strom, "kupfer_duenn", P(0, 3), P(6, 3));
        var lang = Leitung.Gerade(2, Medium.Strom, "kupfer_duenn", P(0, 3), P(12, 3));
        var vorn = new Raum(1, "zimmer_einfach", 0, 3, 0);
        var hinten = new Raum(2, "zimmer_einfach", 8, 11, 0);
        var liste = new[] { kurz, lang };
        var v = new[] { vorn, hinten }.Select(r => new Verbraucher(r.Id, Anschlusspruefung.Anschlusspunkte(r, 3, liste), 3)).ToList();
        var e = Lastrechnung.Rechne(Medium.Strom, liste, P(0, 3), 10, Regeln.Kapazitaet, v);
        Assert.Equal(3, e.Last[1], 6); // vorn haengt am kurzen Kabel
        Assert.Equal(3, e.Last[2], 6); // hinten am langen; das Ende des kurzen Kabels verbindet nicht
    }

    [Fact]
    public void Fall57_Startmotel_alle_Raeume_angeschlossen_ohne_Ueberlast_mit_Bleirohr()
    {
        var w = Motel();
        var v = w.Versorgung;
        Assert.Contains(w.Leitungen.Alle, l => l.MaterialId == "blei" && l.Zustand < 1);
        foreach (var r in w.Raumplan.Raeume.Where(r => r.Benutzbar))
        {
            Assert.True(v.HatStrom(r), r.ArtId);
            Assert.True(v.HatWasser(r), r.ArtId);
            Assert.True(v.Erfuellt(r));
        }
        Assert.Empty(v.Ergebnis(Medium.Strom).Ueberlastet);
        Assert.Empty(v.Ergebnis(Medium.Wasser).Ueberlastet);
        Assert.Empty(v.SicherungRaus);
        // Ein Kabel über alles (je Decke nur eins, T-97): Rezeption und Zimmer 1,5 kW + Bad und Abstellraum 1,7 kW.
        var last = v.Ergebnis(Medium.Strom).Last;
        Assert.Contains(last.Values, x => Math.Abs(x - 3.2) < 1e-6);

        // Nach der Reparatur des kaputten Zimmers: Strom reicht (3,7 von 12 kW).
        var kaputt = Art(w, "zimmer_einfach", kaputt: true);
        w.Raumplan.Aendern(kaputt with { Kaputt = false, Zustand = 1 });
        var heil = w.Raumplan.Finde(kaputt.Id)!;
        Assert.True(v.HatStrom(heil));
        Assert.Contains(v.Ergebnis(Medium.Strom).Last.Values, x => Math.Abs(x - 3.7) < 1e-6);
        Assert.False(v.WasserSchwach(heil)); // seit Wertesatz V5 (Bad 10 l/min) reicht das Bleirohr auch nach der Reparatur
        Assert.True(v.Erfuellt(heil));
    }

    [Fact]
    public void Fall53_Pflicht_ohne_Strom_und_Wasser()
    {
        var w = Motel();
        int vorher = w.Gaeste.CheckinsMoeglich;
        w.Leitungen.Leeren();
        var zimmer = Art(w, "zimmer_einfach");
        Assert.False(w.Versorgung.Erfuellt(zimmer));
        var klasse = Gaeste.Gaesteregeln.Standard().Klassen[0];
        var angebot = w.Gaeste.Markt.Angebote(klasse, new HashSet<int>(), 1).Single(a => a.Raum.Id == zimmer.Id);
        Assert.True(angebot.Mangelhaft);
        Assert.Equal(Gaeste.Gaesteregeln.Standard().ZimmerVon("zimmer_einfach")!.Grundpreis * 0.4, angebot.Preis, 2);
        Assert.Empty(w.Gaeste.Markt.MitBad()); // Bad ohne Wasser ist zu
        Assert.Equal(vorher / 2, w.Gaeste.CheckinsMoeglich); // Rezeption ohne Strom: halbe Check-ins
    }

    [Fact]
    public void Fall54_Startmotel_kostet_hoechstens_1_Euro_mehr_als_die_alte_Pauschale()
    {
        var w = Motel();
        double neu = w.Betriebskosten.Tageskosten();
        w.Betriebskosten.Versorgung = null;
        double alt = w.Betriebskosten.Tageskosten();
        Assert.True(neu - alt <= 1.0, $"neu {neu:0.00} €, alt {alt:0.00} €");
        Assert.True(neu > alt - 1.0, $"neu {neu:0.00} €, alt {alt:0.00} €");
    }

    [Fact]
    public void T57_Bad_ohne_Versorgung_ist_geschlossen_Zimmer_nicht()
    {
        var w = Motel();
        var bad = Art(w, "gemeinschaftsbad");
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer") && r.Benutzbar);
        Assert.Null(w.Gaeste.GeschlossenWeil(bad));
        w.Gaeste.Versorgt = _ => false;
        Assert.NotNull(w.Gaeste.GeschlossenWeil(bad));
        Assert.Null(w.Gaeste.GeschlossenWeil(zimmer)); // Zimmer laeuft weiter, nur zum Tiefstpreis
    }

    [Fact]
    public void Sicherung_fliegt_bei_Ueberlast_und_laesst_sich_erst_bei_passender_Last_einschalten()
    {
        var w = Motel();
        var kaputt = Art(w, "zimmer_einfach", kaputt: true);
        w.Raumplan.Aendern(kaputt with { Kaputt = false, ArtId = "zimmer_komfort" });
        var rez = Art(w, "rezeption");
        // Mehr Last: Komfortzimmer und drei Imbisse statt Rezeption, Bad und Abstellraum → über 12 kW am Kabel.
        w.Raumplan.Aendern(rez with { ArtId = "imbiss" });
        var bad = Art(w, "gemeinschaftsbad");
        var lager = Art(w, "abstellraum");
        w.Raumplan.Aendern(bad with { ArtId = "imbiss" });
        w.Raumplan.Aendern(lager with { ArtId = "imbiss" });
        Assert.NotEmpty(w.Versorgung.Ergebnis(Medium.Strom).Ueberlastet);
        Assert.NotEmpty(w.Versorgung.SicherungRaus);
        Assert.False(w.Versorgung.HatStrom(w.Raumplan.Finde(kaputt.Id)!));
        Assert.NotEmpty(w.Versorgung.MeldungenAbholen());
        int id = w.Versorgung.SicherungRaus.First();
        Assert.False(w.Versorgung.SicherungEinschalten(id, out var grund));
        Assert.NotNull(grund);
        w.Raumplan.Aendern(w.Raumplan.Finde(rez.Id)! with { ArtId = "rezeption" });
        w.Raumplan.Aendern(w.Raumplan.Finde(bad.Id)! with { ArtId = "gemeinschaftsbad" });
        foreach (int raus in w.Versorgung.SicherungRaus.ToList()) // Kabel und Hausanschluss
            Assert.True(w.Versorgung.SicherungEinschalten(raus, out var g2), g2);
        Assert.True(w.Versorgung.HatStrom(w.Raumplan.Finde(kaputt.Id)!));
    }

    [Fact]
    public void Hausanschluss_vergroessern_braucht_Forschung_und_Geld()
    {
        var w = Motel();
        var haus = w.Versorgung.Haus;
        Assert.False(haus.Vergroessern(Medium.Strom, w.Kasse, w.Forschung.Erforscht, out var grund));
        Assert.Contains("Forschung", grund);
        double vorher = w.Kasse.Kontostand;
        Assert.True(haus.Vergroessern(Medium.Strom, w.Kasse, _ => true, out _));
        Assert.Equal(25, haus.Kapazitaet(Medium.Strom));
        Assert.Equal(vorher - 400, w.Kasse.Kontostand, 6);
    }

    [Fact]
    public void Fall58_Spielstand_mit_Leitungen_und_alter_Stand_mit_Uebergangsleitungen()
    {
        var w = Motel();
        w.Versorgung.Haus.Vergroessern(Medium.Wasser, w.Kasse, _ => true, out _);
        string json = Spielstand.Speichern(w);
        var neu = Motel();
        neu.Leitungen.Leeren();
        Spielstand.Laden(neu, json);
        Assert.Equal(w.Leitungen.Alle.Count, neu.Leitungen.Alle.Count);
        Assert.Equal(1, neu.Versorgung.Haus.StufeWasser);
        Assert.Equal(json, Spielstand.Speichern(neu));

        var alt = JsonNode.Parse(json)!.AsObject();
        alt.Remove("leitungen");
        var dritte = Motel();
        dritte.Leitungen.Leeren();
        Spielstand.Laden(dritte, alt.ToJsonString());
        Assert.Equal(2, dritte.Leitungen.Alle.Count); // Übergang: ein Kabel, ein Rohr (T-97)
        Assert.All(dritte.Raumplan.Raeume.Where(r => r.Benutzbar), r => Assert.True(dritte.Versorgung.Erfuellt(r)));
    }
}
