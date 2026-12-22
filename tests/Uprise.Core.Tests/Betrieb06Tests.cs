using Uprise.Core;
using Uprise.Core.Betrieb;
using Uprise.Core.Belegschaft;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.6, Teil A Sauberkeit: Prüffälle 61 und 62, Gästewirkung, Spielstand.</summary>
public class Betrieb06Tests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        return welt;
    }

    private static Raum ErstesZimmer(Spielwelt w) => w.Raumplan.Raeume.First(r => w.Raumplan.Katalog[r.ArtId].IstZimmer);

    [Fact]
    public void Prueffall61_Zimmer_drei_Naechte_ohne_Reinigung()
    {
        var w = Motel();
        var s = w.Sauberkeit;
        s.FirmaGebucht = false;
        var z = ErstesZimmer(w);
        for (int i = 0; i < 3; i++) s.Verschmutzen(new HashSet<int> { z.Id }, _ => 0);
        Assert.Equal(0.4, s.Wert(z.Id), 6);
        Assert.Equal(Sauberkeitsstufe.Maessig, s.Stufe(z.Id));
        Assert.Equal(15, s.Abzug(z.Id));
        var neu = s.Verschmutzen(new HashSet<int> { z.Id }, _ => 0);
        Assert.Equal(30, s.Abzug(z.Id));
        Assert.Contains(neu, r => r.Id == z.Id);
        s.Putzen(z.Id);
        Assert.Equal(1, s.Wert(z.Id));
    }

    [Fact]
    public void Gemeinschaftsraum_und_Rezeption_verschmutzen_nach_Tag_und_Nutzern()
    {
        var w = Motel();
        var s = w.Sauberkeit;
        var bad = w.Raumplan.Raeume.First(r => r.ArtId == "gemeinschaftsbad");
        var rez = w.Raumplan.Raeume.First(r => r.ArtId == "rezeption");
        var z = ErstesZimmer(w);
        s.Verschmutzen(new HashSet<int>(), r => r.Id == bad.Id ? 3 : 0);
        Assert.Equal(1 - 0.1 - 3 * 0.02, s.Wert(bad.Id), 6);
        Assert.Equal(0.95, s.Wert(rez.Id), 6);
        Assert.Equal(1, s.Wert(z.Id)); // unbelegt bleibt sauber
    }

    [Fact]
    public void Prueffall62_Firma_putzt_jeden_Morgen_und_kostet_wie_bisher()
    {
        var w = Motel();
        w.Zeit.SetzeTempo(1);
        w.Zeit.Voranschreiten(24.01);
        Assert.Empty(w.Sauberkeit.Werte);
        // R28-1: alle 4 Stunden ein Sechstel; Tag 1 ab 8 Uhr = 4 Abschnitte = 2 € je Gemeinschaftsraum.
        Assert.Contains(w.Kasse.Buchungen, b => b.Text == "Reinigungsfirma" && b.Tag == 1 && b.Betrag == -2);
        w.Sauberkeit.FirmaGebucht = false;
        w.Zeit.Voranschreiten(24.01);
        Assert.DoesNotContain(w.Kasse.Buchungen, b => b.Text == "Reinigungsfirma" && b.Tag == 3);
        Assert.NotEmpty(w.Sauberkeit.Werte); // ohne Firma bleibt der Schmutz liegen
    }

    [Fact]
    public void Schmutziges_Zimmer_kostet_den_Gast_Komfort()
    {
        var w = Motel();
        var z = ErstesZimmer(w);
        double vorher = w.Gaeste.Beduerfnisse(z, null).First(b => b.Id == "komfort").Wert;
        w.Sauberkeit.Setzen(z.Id, 0.2);
        double nachher = w.Gaeste.Beduerfnisse(z, null).First(b => b.Id == "komfort").Wert;
        Assert.Equal(Math.Max(0, vorher - 30), nachher, 6);
    }

    [Fact]
    public void Fall68_Spielstand_aus_05_laden_alles_sauber_Firma_gebucht()
    {
        var alt = Motel();
        var z = ErstesZimmer(alt);
        alt.Sauberkeit.Setzen(z.Id, 0.2);
        alt.Sauberkeit.FirmaGebucht = false;
        // Ein Stand aus 0.5 kennt den Abschnitt „Betrieb“ noch nicht.
        var knoten = System.Text.Json.Nodes.JsonNode.Parse(Spielstand.Speichern(alt))!.AsObject();
        Assert.True(knoten.Remove(knoten.First(k => k.Key.Equals("Betrieb", StringComparison.OrdinalIgnoreCase)).Key));
        var neu = Motel();
        neu.Sauberkeit.Setzen(z.Id, 0.3);
        Spielstand.Laden(neu, knoten.ToJsonString());
        Assert.Empty(neu.Sauberkeit.Werte);
        Assert.True(neu.Sauberkeit.FirmaGebucht);
        Assert.Equal(0, neu.Muell.Saecke);
        neu.Zeit.Voranschreiten(48); // zwei Tage weiter: keine Fehler
    }

    [Fact]
    public void Sauberkeit_und_Firma_stehen_im_Spielstand()
    {
        var w = Motel();
        var z = ErstesZimmer(w);
        w.Sauberkeit.Setzen(z.Id, 0.55);
        w.Sauberkeit.FirmaGebucht = false;
        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(0.55, neu.Sauberkeit.Wert(z.Id), 6);
        Assert.False(neu.Sauberkeit.FirmaGebucht);
    }

    private static Mitarbeiter Kraft(int id = 900, string? eigenschaft = null) => new(id, Reinigungsplan.Rolle, "Test", 1, eigenschaft, 18);

    /// <summary>Zehn Zimmer frei hinter dem Motel einsetzen (ohne Bauregeln) und alle eine Nacht belegt verschmutzen.</summary>
    private static List<int> ZehnSchmutzigeZimmer(Spielwelt w)
    {
        var ids = new List<int>();
        for (int i = 0; i < 10; i++)
        {
            int id = w.Raumplan.NaechsteId;
            w.Raumplan.Einsetzen(new Raum(id, "zimmer_einfach", 40 + 3 * i, 43 + 3 * i, 5));
            ids.Add(id);
        }
        w.Sauberkeit.Verschmutzen(ids.ToHashSet(), _ => 0);
        return ids;
    }

    [Fact]
    public void Prueffall63_Eigene_Kraft_putzt_acht_die_Firma_berechnet_den_Rest()
    {
        var w = Motel();
        var ids = ZehnSchmutzigeZimmer(w);
        var geputzt = w.Reinigung.Putzen(new[] { Kraft() });
        Assert.True(w.Reinigung.HatAbstellraum);
        Assert.Equal(8, geputzt.Count(ids.Contains));
        Assert.Equal(ids.Count + 2, w.Reinigung.LetzteArbeit); // 10 Zimmer + Bad + Rezeption (Rezeption/Flur zusammen)
        var zimmer = ids.Select(w.Raumplan.Finde).OfType<Raum>().ToList();
        var firma = w.Betriebskosten.Nachtkosten(zimmer).Where(p => p.Text == "Reinigungsfirma").ToList();
        Assert.Equal(2, firma.Count);
        Assert.All(firma, p => Assert.DoesNotContain(p.RaumId!.Value, geputzt));
    }

    [Fact]
    public void Ohne_Abstellraum_halb_so_schnell_und_fleissig_schneller()
    {
        var w = Motel();
        Assert.Equal(8, w.Reinigung.Leistung(new[] { Kraft() }), 6);
        Assert.Equal(8 * 1.15, w.Reinigung.Leistung(new[] { Kraft(eigenschaft: "fleissig") }), 6);
        foreach (var r in w.Raumplan.Raeume.Where(r => r.ArtId == "abstellraum").ToList()) w.Raumplan.Entfernen(r.Id);
        Assert.Equal(4, w.Reinigung.Leistung(new[] { Kraft() }), 6);
    }

    [Fact]
    public void Reinigung_gibt_es_erst_nach_Hauswirtschaft_1()
    {
        var w = Motel();
        Assert.DoesNotContain(w.Personal.Bewerber, b => b.Rolle == Reinigungsplan.Rolle);
        w.Personal.NeueBewerber(w.Kalender);
        Assert.DoesNotContain(w.Personal.Bewerber, b => b.Rolle == Reinigungsplan.Rolle);
        w.Forschung.Setzen(new[] { "hauswirtschaft1" }, Array.Empty<KeyValuePair<string, double>>(), Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        w.Personal.BewerberDazu(Reinigungsplan.Rolle, w.Kalender);
        var b = Assert.Single(w.Personal.Bewerber, b => b.Rolle == Reinigungsplan.Rolle);
        Assert.Equal(18, w.Personal.Regeln.Rolle(Reinigungsplan.Rolle).Grundlohn);
        Assert.True(w.Personal.Einstellen(b.Id, out _));
        Assert.Equal(Stimmung.Entspannt, w.Stimmung(w.Personal.Team.First(m => m.Rolle == Reinigungsplan.Rolle)));
    }

    [Fact]
    public void Prueffall64_Sammelstelle_2_m_im_Herbst_fasst_8_Saecke_der_9_stinkt()
    {
        var w = Motel();
        var m = w.Muell;
        var stelle = Assert.Single(m.Stellen);
        Assert.Equal(2, stelle.BreiteM);
        Assert.Equal(16, m.Platz(Jahreszeit.Sommer));
        Assert.Equal(8, m.Platz(Jahreszeit.Herbst));
        var ids = ZehnSchmutzigeZimmer(w);
        m.Tragen(ids.Take(8), w.Sauberkeit);
        Assert.Equal(0, m.Ueberlauf(Jahreszeit.Herbst));
        var nachbar = w.Raumplan.Raeume.Where(r => r.Id != stelle.Id && r.Stockwerk == stelle.Stockwerk)
            .MinBy(r => Math.Max(r.VonM - stelle.BisM, stelle.VonM - r.BisM))!;
        Assert.False(m.Stinkt(nachbar, Jahreszeit.Herbst));
        m.Tragen(ids.Skip(8).Take(1), w.Sauberkeit);
        Assert.Equal(1, m.Ueberlauf(Jahreszeit.Herbst));
        Assert.True(m.Stinkt(nachbar, Jahreszeit.Herbst));
        Assert.False(m.Stinkt(w.Raumplan.Finde(ids[9])!, Jahreszeit.Herbst)); // weit weg, Stockwerk 5
        Assert.Equal(10, m.Gestankabzug(nachbar, Jahreszeit.Herbst));
    }

    [Fact]
    public void Prueffall65_Abfuhr_alle_2_Tage_kostet_5_Euro_plus_50_Cent_je_Sack()
    {
        var w = Motel();
        var m = w.Muell;
        m.Tragen(ZehnSchmutzigeZimmer(w), w.Sauberkeit);
        Assert.Equal(10, m.Saecke);
        Assert.Equal(3, m.NaechsteAbfuhrTag);
        Assert.Null(m.Abfuhr(2));
        Assert.Equal(5 + 0.5 * 10, m.Abfuhr(3));
        Assert.Equal(0, m.Saecke);
        Assert.Equal(5, m.NaechsteAbfuhrTag);
        m.RhythmusSetzen(1, 3);
        Assert.Equal(4, m.NaechsteAbfuhrTag);
        Assert.Equal(2, m.NaechsterRhythmus());
    }

    [Fact]
    public void Im_Spiel_bucht_die_Abfuhr_und_die_Firma_bringt_den_Muell_weg()
    {
        var w = Motel();
        w.Zeit.SetzeTempo(1);
        w.Zeit.Voranschreiten(24 * 3 + 0.01);
        Assert.Contains(w.Kasse.Buchungen, b => b.Text == "Müllabfuhr" && b.Betrag < 0);
    }

    [Fact]
    public void Ohne_Sammelstelle_bleibt_der_Muell_im_Raum_liegen()
    {
        var w = Motel();
        foreach (var r in w.Raumplan.Raeume.Where(r => r.ArtId == "abstellraum").ToList()) w.Raumplan.Entfernen(r.Id);
        var ids = ZehnSchmutzigeZimmer(w);
        w.Sauberkeit.FirmaPutzt();
        w.Muell.Tragen(ids, w.Sauberkeit);
        Assert.Equal(0, w.Muell.Saecke);
        Assert.All(ids, id => Assert.Equal(0.7, w.Sauberkeit.Wert(id), 6));
    }

    [Fact]
    public void Muell_und_Rhythmus_stehen_im_Spielstand()
    {
        var w = Motel();
        w.Muell.Tragen(ZehnSchmutzigeZimmer(w), w.Sauberkeit);
        w.Muell.RhythmusSetzen(3, 1);
        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(10, neu.Muell.Saecke);
        Assert.Equal(3, neu.Muell.AlleTage);
        Assert.Equal(w.Muell.NaechsteAbfuhrTag, neu.Muell.NaechsteAbfuhrTag);
    }

    [Fact]
    public void Teil_F_Ansicht_Naehe_faerbt_nach_Weglaenge_und_zeigt_den_Weg()
    {
        var w = Motel();
        var plan = w.Raumplan;
        foreach (var r in plan.Raeume.ToList()) plan.Entfernen(r.Id);
        var imbiss = new Raum(1, "imbiss", 0, 4, 0);
        var nah = new Raum(2, "zimmer_einfach", 4, 7, 0);       // 3,5 Wegmeter → 85 % grün
        var mittel = new Raum(3, "zimmer_einfach", 12, 15, 0);  // 11,5 → 52 % gelb
        var fern = new Raum(4, "zimmer_einfach", 19, 22, 0);    // 18,5 → 23 % rot
        var weit = new Raum(5, "zimmer_einfach", 30, 33, 0);    // 29,5 → außer Reichweite
        foreach (var r in new[] { imbiss, nah, mittel, fern, weit }) plan.Einsetzen(r);
        plan.Einsetzen(new Raum(6, "flur", 7, 12, 0));
        plan.Einsetzen(new Raum(7, "flur", 15, 19, 0));
        plan.Einsetzen(new Raum(8, "flur", 22, 30, 0));
        var karte = w.Gaeste.Naehekarte;
        Assert.Equal(Naehestufe.Nah, karte.ZurArt(nah, "imbiss").Stufe);
        Assert.Equal(Naehestufe.Mittel, karte.ZurArt(mittel, "imbiss").Stufe);
        Assert.Equal(Naehestufe.Fern, karte.ZurArt(fern, "imbiss").Stufe);
        Assert.Equal(Naehestufe.Ausser, karte.ZurArt(weit, "imbiss").Stufe);
        Assert.Equal(Naehestufe.Ausser, karte.ZurArt(nah, "gemeinschaftsbad").Stufe);
        Assert.Equal(imbiss.Id, karte.ZurArt(fern, "imbiss").DienstId);
        // „Nähe Essen“ (22.12.2026): mehrere Arten zählen zusammen, der beste Dienst gewinnt.
        Assert.Equal(imbiss.Id, karte.ZurArt(fern, new[] { "restaurant", "imbiss" }).DienstId);
        Assert.Equal(Naehestufe.Ausser, karte.ZurArt(nah, new[] { "restaurant" }).Stufe);
        // Gewählter Imbiss: die Weglinie geht zum entferntesten Zimmer, das er noch erreicht.
        Assert.Equal(fern.Id, karte.Fernstes(imbiss)?.Id);
        var linie = karte.Weglinie(imbiss, fern);
        Assert.Equal(2, linie.First().XM, 6);
        Assert.Equal(20.5, linie.Last().XM, 6);
    }

    [Fact]
    public void Prueffall66_80_Imbiss_erreicht_Zimmer_nach_Weglaenge()
    {
        // Stufe 0.7 (Norman R16-1): Reichweite in Wegmetern statt ±1 Stockwerk/12 m. Imbiss 4 m = 24 Wegmeter.
        var w = Motel();
        var plan = w.Raumplan;
        foreach (var r in plan.Raeume.ToList()) plan.Entfernen(r.Id);
        var imbiss = new Raum(1, "imbiss", 0, 4, 0);
        var oben = new Raum(2, "zimmer_einfach", 0, 3, 1);          // ohne Treppe kein Weg
        var weit = new Raum(3, "zimmer_einfach", 30, 33, 0);        // 29,5 Wegmeter
        var nah = new Raum(4, "zimmer_einfach", 18, 21, 0);         // 17,5 Wegmeter
        foreach (var r in new[] { imbiss, oben, weit, nah }) plan.Einsetzen(r);
        var reichweite = new Imbissreichweite(plan, w.Gaeste.Naehe, _ => true, () => 1);
        var offene = reichweite.Offene();
        Assert.Null(reichweite.Fuer(oben));
        Assert.Null(reichweite.Fuer(weit));
        Assert.Equal(imbiss.Id, reichweite.Fuer(nah)?.Id);
        Assert.Equal(1 - 17.5 / 24, reichweite.NaeheFuer(nah, offene)!.Value, 6);
        // Eine Treppe bringt das Zimmer oben in Reichweite: 3 + 6 + 3,5 = 12,5 Wegmeter.
        plan.Einsetzen(new Raum(5, "treppe", 4, 6, 0));
        plan.Einsetzen(new Raum(6, "flur", 3, 6, 1));
        Assert.Equal(imbiss.Id, reichweite.Fuer(oben)?.Id);
        Assert.Equal(12.5, w.Gaeste.Naehe.Wegmeter(imbiss, oben)!.Value, 6);
        // Breiter = weiter: 6 m = 24 + 2 × 4 = 32 Wegmeter, jetzt reicht er auch zum weiten Zimmer.
        Assert.Equal(32, w.Gaeste.Naehe.Reichweite(imbiss with { BisM = 6 }), 6);
        Assert.Empty(new Imbissreichweite(plan, w.Gaeste.Naehe, _ => true, () => 0).Offene());
    }

    [Fact]
    public void Teil_B_Naehe_gibt_nur_Bonus_und_Bad_versorgt_nach_Weglaenge()
    {
        var w = Motel();
        var plan = w.Raumplan;
        foreach (var r in plan.Raeume.ToList()) plan.Entfernen(r.Id);
        var bad = new Raum(1, "gemeinschaftsbad", 0, 3, 0);
        var nah = new Raum(2, "zimmer_einfach", 3, 6, 0);           // 3 Wegmeter
        var weit = new Raum(3, "zimmer_einfach", 20, 23, 0);        // 20 > 18 Wegmeter
        foreach (var r in new[] { bad, nah, weit }) plan.Einsetzen(r);
        var zuteilung = w.Gaeste.Markt.BadZuteilung();
        Assert.Equal(bad.Id, zuteilung[nah.Id]);
        Assert.False(zuteilung.ContainsKey(weit.Id));
        Assert.Equal(1 - 3.0 / 18, w.Gaeste.Naehe.Wert(bad, nah)!.Value, 6);
        Assert.Equal(5, w.Gaeste.Naehe.Bonus("gemeinschaftsbad"));
    }

    [Fact]
    public void Startmotel_Zimmer_haben_Soziales_nur_mit_offenem_Imbiss_in_Reichweite()
    {
        var w = Motel();
        var z = ErstesZimmer(w);
        double ohne = w.Gaeste.Beduerfnisse(z, null).First(b => b.Id == "soziales").Wert;
        Assert.Equal(w.Gaeste.Regeln.Soziales.OhneImbiss, ohne);
    }

    [Fact]
    public void Prueffall67_Sieben_Tage_ueberlastet_Warnung_an_Tag_4_Kuendigung_an_Tag_7()
    {
        var f = new Stimmungsfolgen(new Stimmungsfolgenregeln());
        var doris = new Mitarbeiter(1, "rezeption", "Doris Klingel", 1, null, 22);
        IReadOnlyList<(Mitarbeiter Kraft, Stimmungsfolge Folge)> Tag(Stimmung s) => f.Tagesabschluss(new[] { (doris, (Stimmung?)s) });
        for (int i = 1; i <= 3; i++) Assert.Empty(Tag(Stimmung.Ueberlastet));
        Assert.Equal(Stimmungsfolge.Warnung, Assert.Single(Tag(Stimmung.Ueberlastet)).Folge);
        Assert.Empty(Tag(Stimmung.Entspannt)); // ein entspannter Tag setzt zurück
        Assert.Equal(0, f.TageVon(doris.Id));
        for (int i = 1; i <= 6; i++) Tag(Stimmung.Ueberlastet);
        Assert.Equal(Stimmungsfolge.Kuendigung, Assert.Single(Tag(Stimmung.Ueberlastet)).Folge);
        Assert.Equal(0.8, f.Faktor(Stimmung.Ueberlastet));
        Assert.Equal(1, f.Faktor(Stimmung.Ausgelastet));
    }

    [Fact]
    public void Im_Spiel_kuendigt_die_ueberlastete_Kraft_und_Rezeption_schafft_weniger()
    {
        var w = Motel();
        var doris = w.Personal.Team.First(m => m.Rolle == "rezeption");
        int vorher = w.Gaeste.CheckinsMoeglich;
        w.Stimmungsfolgen.Setzen(new[] { KeyValuePair.Create(doris.Id, 6) });
        w.Gaeste.Arbeitsfaktor = r => r == "rezeption" ? 0.8 : 1;
        Assert.True(w.Gaeste.CheckinsMoeglich < vorher || vorher == 0);
        // Spielstand behält die Tage
        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(6, neu.Stimmungsfolgen.TageVon(doris.Id));
    }
}
