using Uprise.Core;
using Uprise.Core.Betrieb;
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
}
