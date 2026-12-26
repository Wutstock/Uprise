using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Heizarten (Norman 26.12.2026, OF-023, R42): Prüffälle 166–173.</summary>
public class HeizartenTests
{
    private static readonly Heizregeln Regeln = Heizregeln.Standard();
    private readonly Xunit.Abstractions.ITestOutputHelper _aus;

    public HeizartenTests(Xunit.Abstractions.ITestOutputHelper aus) => _aus = aus;

    private static Bauwerk Bau() => new(Materialkatalog.Standard(), Regelwerk.Standard());

    /// <summary>Kesselraum bei 0–4 m, daneben Zimmer zu je 3 m; ein Heizungsrohr läuft unter allen durch.</summary>
    private static (Raumplan Plan, Dictionary<int, double> Anteil, Lastergebnis Netz) Reihe(int zimmer, double kesselKw, double rohrKw = 1000, int rohrBisM = 100)
    {
        var plan = new Raumplan(Bau(), Raumkatalog.Standard());
        var kessel = new Raum(1, "technikraum", 0, 4, 0);
        var raeume = Enumerable.Range(0, zimmer).Select(i => new Raum(2 + i, "zimmer_einfach", 4 + 3 * i, 7 + 3 * i, 0, Heizkoerper: Heizkoerper.Rohr)).ToList();
        int bis = Math.Min(rohrBisM, 4 + 3 * zimmer);
        var rohr = Leitung.Gerade(1, Medium.Waerme, "heizrohr_eisen", new Punkt(0, 0), new Punkt(bis * Punkt.ViertelJeMeter, 0), fertig: true);
        var (e, _) = Waermenetz.Rechne(new[] { (kessel, kesselKw) }, raeume.Select(r => (r, Regeln.Rohr.Kw)).ToList(), new[] { rohr }, _ => rohrKw, 3);
        return (plan, raeume.ToDictionary(r => r.Id, r => e.Anteil[r.Id]), e);
    }

    [Fact]
    public void Prueffall166_Forschungsweg_Holz_Oel_Gas_Strom()
    {
        var f = Uprise.Core.Wissen.Forschungsregeln.Standard();
        Assert.Contains("heizung_oel", f.Finde("heizung_gas")!.Voraussetzungen);
        Assert.Contains("heizung_gas", f.Finde("heizung_strom")!.Voraussetzungen);
        Assert.Equal("heizung_oel", Regeln.Rohr.Forschung);
        Assert.Equal("heizung_strom", Regeln.Strom.Forschung);
        var e = Einbauregeln.Standard();
        Assert.Equal("heizung_oel", e["oelkessel"].Forschung);
        Assert.Equal("heizung_gas", e["gaskessel"].Forschung);
        Assert.All(Regeln.Kessel, k => Assert.Equal(Medium.Waerme, e[k.Id].Medium));
    }

    [Theory]
    [InlineData(4, 0, false)] // Wand an Wand
    [InlineData(1, 1, false)] // direkt darüber
    [InlineData(5, 0, true)]  // 1 m Abstand
    [InlineData(4, 1, true)]  // nur über Eck
    public void Prueffall167_Oeltank_nicht_neben_ueber_oder_unter_Gaestezimmern(int vonM, int stockwerk, bool erlaubt)
    {
        var plan = new Raumplan(Bau(), Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "oeltank", 2, 4, 0));
        var p = plan.Pruefe("zimmer_einfach", vonM, vonM + 3, stockwerk, deckePruefen: false);
        Assert.Equal(erlaubt, p.Erlaubt);
        if (!erlaubt) Assert.Contains("Brandgefahr", p.Grund);
        // Umgekehrt gilt dasselbe: der Tank kommt nicht neben ein stehendes Zimmer.
        var um = new Raumplan(Bau(), Raumkatalog.Standard());
        um.Einsetzen(new Raum(1, "zimmer_einfach", vonM, vonM + 3, stockwerk));
        Assert.Equal(erlaubt, um.Pruefe("oeltank", 2, 4, 0, deckePruefen: false).Erlaubt);
    }

    [Fact]
    public void Prueffall168_Heizkoerper_warm_nur_mit_Rohr_und_Kessel()
    {
        Assert.All(Reihe(3, 24).Anteil.Values, a => Assert.Equal(1, a, 6));
        var kurz = Reihe(3, 24, rohrBisM: 7).Anteil; // Rohr endet nach dem ersten Zimmer
        Assert.Equal(new[] { 1.0, 0, 0 }, kurz.OrderBy(a => a.Key).Select(a => a.Value));
        var ohne = Waermenetz.Rechne(Array.Empty<(Raum, double)>(), new[] { (new Raum(2, "zimmer_einfach", 0, 3, 0), 2.0) }, Array.Empty<Leitung>(), _ => 1, 3);
        Assert.Equal(0, ohne.Ergebnis.Anteil[2]);
        Assert.Equal(0, ohne.LeistungKw);
    }

    [Fact]
    public void Prueffall169_Kessel_oder_Rohr_zu_klein_dann_bleiben_die_hintersten_Zimmer_kalt()
    {
        var kessel = Reihe(5, 6); // 6 kW reichen für 3 Zimmer
        Assert.Equal(new[] { 1.0, 1, 1, 0, 0 }, kessel.Anteil.OrderBy(a => a.Key).Select(a => a.Value));
        Assert.Contains(Lastergebnis.HausanschlussId, kessel.Netz.Ueberlastet);
        var rohr = Reihe(5, 100, rohrKw: 4);
        Assert.Equal(2, rohr.Anteil.Values.Count(a => a > 0));
        Assert.Contains(1, rohr.Netz.Ueberlastet);
        // Startwerte: der Ölkessel und das Eisenrohr reichen für 12 Zimmer.
        Assert.Equal(12, Einbauregeln.Standard()["oelkessel"].Leistung / Regeln.Rohr.Kw, 6);
        Assert.Equal(12, Leitungsregeln.Standard()["heizrohr_eisen"].Kapazitaet / Regeln.Rohr.Kw, 6);
    }

    [Fact]
    public void Prueffall169b_Getrennte_Netze_zaehlen_getrennt_verbundene_Kessel_zusammen()
    {
        Raum K(int id, int von) => new(id, "technikraum", von, von + 2, 0);
        Raum Z(int id, int von) => new(id, "zimmer_einfach", von, von + 3, 0, Heizkoerper: Heizkoerper.Rohr);
        Leitung R(int id, int von, int bis) => Leitung.Gerade(id, Medium.Waerme, "heizrohr_eisen", new Punkt(von * 4, 0), new Punkt(bis * 4, 0), fertig: true);
        var heiz = new[] { (Z(3, 2), 2.0), (Z(4, 12), 2.0) };
        var getrennt = Waermenetz.Rechne(new[] { (K(1, 0), 2.0), (K(2, 10), 1.0) }, heiz, new[] { R(1, 0, 5), R(2, 10, 15) }, _ => 100, 3);
        Assert.Equal(1, getrennt.Ergebnis.Anteil[3]);
        Assert.Equal(0, getrennt.Ergebnis.Anteil[4]); // der zweite Kessel ist zu klein, der erste hilft nicht
        Assert.Equal(new[] { 2 }, getrennt.Ergebnis.Weg(4));
        var zusammen = Waermenetz.Rechne(new[] { (K(1, 0), 3.0), (K(2, 10), 1.0) }, heiz, new[] { R(1, 0, 15) }, _ => 100, 3);
        Assert.Equal(4, zusammen.LeistungKw, 6);
        Assert.Equal(1, zusammen.Ergebnis.Anteil[3]);
        Assert.Equal(1, zusammen.Ergebnis.Anteil[4]);
    }

    /// <summary>Motel mit allem Erforschten und einem Elektroheizkörper-Auftrag für ein Zimmer.</summary>
    private static (Spielwelt Welt, int Zimmer) MotelMitGeld()
    {
        var w = SpielsimulationTests.Motel(3);
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Test", 20000);
        w.Raumplan.Erforscht = _ => true;
        return (w, w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer") && r.Benutzbar && r.Ofen).Id);
    }

    [Fact]
    public void Prueffall170_Der_Ofen_heizt_weiter_bis_der_Heizkoerper_fertig_ist()
    {
        var (w, id) = MotelMitGeld();
        double vorher = w.Kasse.Kontostand;
        Assert.True(w.Baufirma.HeizkoerperEinbauen(id, Heizkoerper.Rohr, Regeln, out var grund), grund);
        Assert.Equal(vorher - Regeln.Rohr.Euro, w.Kasse.Kontostand, 2);
        Assert.True(w.Raumplan.Finde(id)!.Ofen);
        Assert.False(w.Baufirma.HeizkoerperEinbauen(id, Heizkoerper.Strom, Regeln, out _)); // schon ein Auftrag
        for (int i = 0; i < 48 && w.Raumplan.Finde(id)!.Ofen; i++) w.Zeit.Voranschreiten(1);
        var r = w.Raumplan.Finde(id)!;
        Assert.False(r.Ofen);
        Assert.Equal(Heizkoerper.Rohr, r.Heizkoerper);
        Assert.False(w.Heizung.Warm(r, Jahreszeit.Winter)); // ohne Kessel kalt
        Assert.True(w.Baufirma.Ofen(id, Regeln, out grund), grund); // Rückweg zum Holzofen
    }

    [Fact]
    public void Prueffall170b_Ohne_Forschung_kein_Heizkoerper()
    {
        var (w, id) = MotelMitGeld();
        w.Raumplan.Erforscht = _ => false;
        Assert.False(w.Baufirma.HeizkoerperEinbauen(id, Heizkoerper.Strom, Regeln, out var grund));
        Assert.Contains("Forschung", grund);
    }

    [Fact]
    public void Prueffall171_Elektroheizkoerper_braucht_Strom_nur_in_der_Heizzeit()
    {
        var (w, id) = MotelMitGeld();
        var r = w.Raumplan.Finde(id)! with { Ofen = false, Heizkoerper = Heizkoerper.Strom };
        w.Raumplan.Aendern(r);
        Assert.Equal(0, w.Heizung.StrombedarfKw(r, Jahreszeit.Sommer));
        Assert.Equal(1, w.Heizung.StrombedarfKw(r, Jahreszeit.Winter), 6);
        Assert.Equal(0, w.Heizung.StrombedarfKw(r with { Heizkoerper = Heizkoerper.Rohr }, Jahreszeit.Winter));
        Assert.Equal(w.Versorgung.HatStrom(r), w.Heizung.Warm(r, Jahreszeit.Winter));
        // 2 € je belegtem Zimmer und Heiztag (mal Lagefaktor), der Hausmeister legt nichts nach.
        var posten = w.Heizung.Posten(Jahreszeit.Winter, new HashSet<int> { id }, 1).Where(p => p.RaumId == id).ToList();
        Assert.Equal(2.0 * w.Heizung.Holzfaktor(r), Assert.Single(posten).Betrag, 6);
        Assert.DoesNotContain(w.Heizung.Brennend(Jahreszeit.Winter, new HashSet<int> { id }), b => b.Id == id);
    }

    [Fact]
    public void Prueffall172_Gasexplosion_nur_bei_vernachlaessigtem_Kesselraum_und_ohne_Schaden_am_Tragwerk()
    {
        var bw = Bau();
        var plan = new Raumplan(bw, Raumkatalog.Standard());
        plan.Einsetzen(new Raum(1, "technikraum", 0, 4, 0, Zustand: 0.8));
        plan.Einsetzen(new Raum(2, "abstellraum", 4, 6, 0));
        plan.Einsetzen(new Raum(3, "abstellraum", 8, 10, 0)); // nicht daneben
        var gas = new Gasunfall(Regeln.Gas with { ChanceJeTag = 1 }, plan, r => r.Id == 1);
        var meldungen = new List<Meldung>();
        Assert.Empty(gas.NeuerTag(true, new Random(1), meldungen)); // gepflegt: nie
        plan.Aendern(plan.Finde(1)! with { Zustand = 0.3 });
        Assert.Empty(gas.NeuerTag(false, new Random(1), meldungen)); // Kessel aus: nie
        Assert.False(plan.Finde(1)!.Kaputt);
        int teile = bw.Bauteile.Count();
        Assert.Equal(2, Assert.Single(gas.NeuerTag(true, new Random(1), meldungen)).Id);
        Assert.True(plan.Finde(1)!.Kaputt);
        Assert.True(plan.Finde(2)!.Gesperrt);
        Assert.Equal(0.7, plan.Finde(2)!.Zustand, 6);
        Assert.Equal(1, plan.Finde(3)!.Zustand, 6);
        Assert.Equal(teile, bw.Bauteile.Count());
        Assert.Single(meldungen);
    }

    [Fact]
    public void Prueffall173_Speichern_und_Laden_alter_Stand_heizt_weiter_mit_Holz()
    {
        var (w, id) = MotelMitGeld();
        w.Raumplan.Aendern(w.Raumplan.Finde(id)! with { Ofen = false, Heizkoerper = Heizkoerper.Strom });
        string json = Spielstand.Speichern(w);
        var neu = SpielsimulationTests.Motel(3);
        Spielstand.Laden(neu, json);
        Assert.Equal(Heizkoerper.Strom, neu.Raumplan.Finde(id)!.Heizkoerper);
        Assert.False(neu.Raumplan.Finde(id)!.Ofen);
        // Ein anderes Zimmer ohne das neue Feld bleibt beim Ofen.
        Assert.Contains(neu.Raumplan.Raeume, r => r.Id != id && r.Ofen && r.Heizkoerper == Heizkoerper.Keiner);
    }

    [Fact]
    public void Prueffall173b_Oelkessel_laeuft_nur_mit_Tank_im_Haus()
    {
        var w = SpielsimulationTests.Motel(3);
        var r = new Raum(w.Raumplan.NaechsteId, "technikraum", 30, 34, 0);
        w.Raumplan.Einsetzen(r);
        w.Einbauten.Setzen(r.Id, new[] { new Einbau("oelkessel"), new Einbau("gaskessel") });
        Assert.Equal(40, w.Einbauten.Leistung(r, Medium.Waerme), 6); // nur Gas
        w.Raumplan.Einsetzen(new Raum(w.Raumplan.NaechsteId, "oeltank", 40, 42, 0));
        Assert.Equal(64, w.Einbauten.Leistung(r, Medium.Waerme), 6);
        // Brennstoff nach Leistung gemischt: (24·1,2 + 40·0,8) / 64
        Assert.Equal((24 * 0.9 + 40 * 0.6) / 64, w.Heizung.BrennstoffJeZimmer(), 6);
        Assert.Equal(3, w.Heizung.Posten(Jahreszeit.Sommer, new HashSet<int>(), 1).Sum(p => p.Betrag), 6); // feste Kosten auch im Sommer
    }

    [Fact]
    public void Prueffall201_Heizkoerper_bringt_Komfort_und_Preis_nur_wenn_er_laeuft()
    {
        var w = SpielsimulationTests.Motel(3);
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer"));
        Assert.Equal((0.0, 0.0), w.Heizung.Zimmerplus(zimmer)); // Holzofen
        double vorher = w.Gaeste.Markt.Aufpreis(zimmer);
        var strom = zimmer with { Ofen = false, Heizkoerper = Heizkoerper.Strom };
        w.Heizung.HeizkoerperWarm = _ => true;
        Assert.Equal((Regeln.Strom.Komfort, Regeln.Strom.Preis), w.Heizung.Zimmerplus(strom));
        Assert.Equal(vorher + Regeln.Strom.Preis, w.Gaeste.Markt.Aufpreis(strom), 6);
        w.Heizung.HeizkoerperWarm = _ => false;
        Assert.Equal((0.0, 0.0), w.Heizung.Zimmerplus(strom));
    }

    /// <summary>Balance OF-023: laufende Kosten je Spieljahr (28 Tage, davon 14 Heiztage) für n belegte Zimmer, Zusatz-Hausmeister eingerechnet.</summary>
    private static double Jahreskosten(string art, int zimmer)
    {
        const int heiztage = 14, jahr = 28;
        double lohn = Uprise.Core.Belegschaft.Personalregeln.Standard().Rolle("hausmeister")!.Grundlohn;
        if (art == "holz")
        {
            int jeKraft = (int)(Regeln.HausmeisterMinutenJeTag / Regeln.NachlegenMinuten);
            int zusaetzlich = Math.Max(0, (int)Math.Ceiling(zimmer / (double)jeKraft) - 1); // der erste ist ohnehin da
            return zimmer * Regeln.HolzJeBrenntag * heiztage + zusaetzlich * lohn * jahr;
        }
        if (art == "strom") return zimmer * Regeln.Strom.EuroJeHeiztag * heiztage;
        var kessel = Einbauregeln.Standard()[art];
        double anzahl = Math.Ceiling(zimmer * Regeln.Rohr.Kw / kessel.Leistung);
        return zimmer * Regeln.Kessel.First(k => k.Id == art).EuroJeHeiztag * heiztage + anzahl * kessel.KostenIn(1) * jahr;
    }

    [Fact]
    public void Prueffall175_Jede_Heizart_hat_ihren_Platz()
    {
        Assert.True(Jahreskosten("holz", 6) < Jahreskosten("oelkessel", 6), "Kleines Motel: Holz ist am günstigsten.");
        Assert.True(Jahreskosten("oelkessel", 13) < Jahreskosten("holz", 13), "Ab 13 Zimmern spart Öl den zweiten Hausmeister.");
        Assert.True(Jahreskosten("gaskessel", 13) < Jahreskosten("oelkessel", 13), "Gas ist im Betrieb günstiger als Öl.");
        Assert.True(Jahreskosten("strom", 13) > Jahreskosten("gaskessel", 13), "Strom: bequem, aber teuer.");
        foreach (var art in new[] { "holz", "oelkessel", "gaskessel", "strom" })
            _aus.WriteLine($"{art}: " + string.Join(" · ", new[] { 6, 12, 13, 20, 40 }.Select(n => $"{n} Zi {Jahreskosten(art, n):0} €")));
    }
}
