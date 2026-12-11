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
        Assert.Contains(w.Kasse.Buchungen, b => b.Text == "Reinigungsfirma" && b.Betrag == -3);
        w.Sauberkeit.FirmaGebucht = false;
        int vorher = w.Kasse.Buchungen.Count(b => b.Text == "Reinigungsfirma");
        w.Zeit.Voranschreiten(24.01);
        Assert.Equal(vorher, w.Kasse.Buchungen.Count(b => b.Text == "Reinigungsfirma"));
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
}
