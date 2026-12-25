using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket Neue Gästeklassen und Internet (Norman 25.12.2026, R39-1/R39-2): Prüffälle 146–151.</summary>
public class GaesteklassenTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Kasse.Buchen(Buchungsgruppe.Finanzierung, "Probe", 20000);
        return w;
    }

    /// <summary>Macht aus einem Zimmer des Startmotels die gewünschte Art (fertig, benutzbar).</summary>
    private static Raum Umbauen(Spielwelt w, string art, Func<Raum, bool>? wahl = null)
    {
        var r = w.Raumplan.Raeume.Where(x => w.Raumplan.Katalog[x.ArtId].IstZimmer).OrderBy(x => x.Kaputt).First(wahl ?? (_ => true));
        w.Raumplan.Aendern(r with { ArtId = art, Kaputt = false });
        return w.Raumplan.Finde(r.Id)!;
    }

    private static Raum Technikraum(Spielwelt w)
    {
        var r = w.Raumplan.Raeume.First(x => x.Kaputt);
        w.Raumplan.Aendern(r with { Kaputt = false, ArtId = Einbauplan.Technikraum, BisM = r.VonM + 3 });
        return w.Raumplan.Finde(r.Id)!;
    }

    private static Gaesteklasse K(Spielwelt w, string id) => w.Gaeste.Regeln.Klasse(id);

    [Fact]
    public void Prueffall146_Klassen_kommen_erst_mit_Ruf_und_passendem_Angebot()
    {
        var w = Motel();
        w.Bewertung.Setzen(2.0, 2.0, Array.Empty<Stimme>());
        Assert.Empty(w.Klassen.FreieKlassen(w.Bewertung.RufWirksam));
        Assert.Equal(new[] { "geschaeft", "premium", "vip" }, w.Klassen.Anspruchsvolle.Select(k => k.Id));
        Assert.False(K(w, "rucksack").Anspruchsvoll);
        // Ruf 3,0 reicht den Geschäftsreisenden noch nicht ohne Standard- oder Komfortzimmer.
        w.Bewertung.Setzen(3.0, 3.0, Array.Empty<Stimme>());
        Assert.True(w.Klassen.Bedingungen(K(w, "geschaeft"), 3.0)[0].Erfuellt);
        Assert.False(w.Klassen.Frei(K(w, "geschaeft"), 3.0));
        Umbauen(w, "zimmer_standard");
        Assert.True(w.Klassen.Frei(K(w, "geschaeft"), 3.0));
        Assert.False(w.Klassen.Frei(K(w, "geschaeft"), 2.94)); // auf eine Stelle gerundet: 2,9
        Assert.True(w.Klassen.Frei(K(w, "geschaeft"), 2.96));  // 3,0
        // Premium braucht Ruf 3,8, Komfortzimmer und Restaurant; VIP Komfort ab dem 4. Stock und eine Skylobby.
        Umbauen(w, "zimmer_komfort", r => r.ArtId != "zimmer_standard");
        Assert.False(w.Klassen.Frei(K(w, "premium"), 4.0));
        Assert.Contains(w.Klassen.Bedingungen(K(w, "premium"), 4.0), b => !b.Erfuellt && b.Text == "Restaurant");
        var vip = w.Klassen.Bedingungen(K(w, "vip"), 5.0);
        Assert.Contains(vip, b => !b.Erfuellt && b.Text.Contains("4. Stock"));
        Assert.Contains(vip, b => !b.Erfuellt && b.Text == "Skylobby");
        // Nur im Motel: im Sandkasten kommen keine neuen Klassen.
        Assert.Contains(w.Gaeste.FreieKlassen(), k => k.Id == "geschaeft");
    }

    [Fact]
    public void Prueffall147_Angebote_nur_passende_Zimmer_und_Grund_kein_passendes_Zimmer()
    {
        var w = Motel();
        var leer = new HashSet<int>();
        Assert.All(w.Gaeste.Markt.Angebote(K(w, "geschaeft"), leer, 1), a => Assert.True(K(w, "geschaeft").Nimmt(a.Raum.ArtId, 0)));
        Assert.Empty(w.Gaeste.Markt.Angebote(K(w, "premium"), leer, 1)); // Startmotel hat nur einfache Zimmer
        var komfort = Umbauen(w, "zimmer_komfort");
        Assert.Contains(w.Gaeste.Markt.Angebote(K(w, "premium"), leer, 1), a => a.Raum.Id == komfort.Id);
        Assert.Empty(w.Gaeste.Markt.Angebote(K(w, "vip"), leer, 1)); // Komfort, aber im Erdgeschoss
        Assert.True(K(w, "vip").Nimmt("zimmer_komfort", 4));
        Assert.False(K(w, "vip").Nimmt("zimmer_standard", 6));
        // Nächte und Geduld aus der Datei (Zahlenpaket 9.2/9.3).
        Assert.Equal((1, 2), (K(w, "geschaeft").NaechteMin, K(w, "geschaeft").NaechteMax));
        Assert.Equal((2, 5), (K(w, "premium").NaechteMin, K(w, "premium").NaechteMax));
        Assert.Equal((1, 3), (K(w, "vip").NaechteMin, K(w, "vip").NaechteMax));
    }

    [Fact]
    public void Prueffall148_Anreise_ohne_Klassen_unveraendert_mit_Klassen_im_Zeitfenster()
    {
        var regeln = Gaesteregeln.Standard();
        var anreise = new Anreise(regeln);
        var klassen = regeln.Klassen.Where(k => k.Anspruchsvoll).ToList();
        int neu = 0;
        for (int tag = 1; tag <= 40; tag++)
        {
            var alt = anreise.Plan(7, tag, Jahreszeit.Sommer, 3.5, 1, 2);
            Assert.Equal(alt, anreise.Plan(7, tag, Jahreszeit.Sommer, 3.5, 1, 2, anspruchsvolle: Array.Empty<Gaesteklasse>()));
            var mit = anreise.Plan(7, tag, Jahreszeit.Sommer, 3.5, 1, 2, anspruchsvolle: klassen);
            foreach (var a in mit.Where(a => klassen.Any(k => k.Id == a.KlasseId)))
            {
                var an = regeln.Klasse(a.KlasseId).Anreise!;
                Assert.InRange(a.Minute, an.VonStunde * 60, an.BisStunde * 60 - 1);
                neu++;
            }
            Assert.True(mit.Count >= alt.Count);
        }
        Assert.InRange(neu, 20, 120); // 1,5 je Tag erwartet, mal Bewertungsfaktor
    }

    [Fact]
    public void Prueffall149_VIP_bringt_Presse_gut_hebt_schlecht_senkt_den_Ruf()
    {
        var p = Gaesteregeln.Standard().Klasse("vip").Presse!;
        Assert.Equal(0.05, p.Wirkung(70), 6);
        Assert.Equal(0.05, p.Wirkung(65), 6);
        Assert.Equal(0, p.Wirkung(55), 6);
        Assert.Equal(-0.1, p.Wirkung(49), 6);
        Assert.Null(Gaesteregeln.Standard().Klasse("geschaeft").Presse);
        var b = new Bewertungssystem(Gaesteregeln.Standard());
        b.Setzen(4.0, 4.98, Array.Empty<Stimme>());
        b.RufAendern(0.05);
        Assert.Equal(5.0, b.Ruf, 6); // gedeckelt
        b.Setzen(4.0, 0.05, Array.Empty<Stimme>());
        b.RufAendern(-0.1);
        Assert.Equal(0.0, b.Ruf, 6);
    }

    [Fact]
    public void Prueffall150_Internet_erst_nach_Forschung_mit_Router_und_Strom()
    {
        var w = Motel();
        var zimmer = w.Raumplan.Raeume.First(r => !r.Kaputt && w.Raumplan.Katalog[r.ArtId].IstZimmer);
        Assert.Equal(0, w.Gaeste.Internet(zimmer));
        var t = Technikraum(w);
        Assert.False(w.Einbauen(t.Id, "router", out var grund));
        Assert.Contains("Internet 1", grund);
        w.Forschung.AllesFrei = true;
        double strom = w.Versorgung.Zusatzstrom(w.Raumplan.Finde(t.Id)!);
        Assert.True(w.Einbauen(t.Id, "router", out var g2), g2);
        Assert.Equal(strom + 0.2, w.Versorgung.Zusatzstrom(w.Raumplan.Finde(t.Id)!), 6);
        Assert.Equal(w.Versorgung.HatStrom(w.Raumplan.Finde(t.Id)!), w.InternetDa);
        Assert.Equal(w.InternetDa ? 100 : 0, w.Gaeste.Internet(zimmer));
        Assert.Equal(250, w.Einbauten.Regeln["router"].Euro);
        Assert.Contains("Internet", w.Einbauten.Regeln["router"].Bringt);
        // Im Sandkasten gibt es keinen Internet-Wert (wirkt nicht).
        var sand = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Assert.Null(sand.Gaeste.Internet(zimmer));
    }

    [Fact]
    public void Prueffall151_Freischaltung_einmal_gemeldet_und_im_Spielstand()
    {
        var w = Motel();
        Umbauen(w, "zimmer_standard");
        w.Bewertung.Setzen(3.2, 3.2, Array.Empty<Stimme>());
        var m = new List<Meldung>();
        w.KlassenMelden(m);
        Assert.Single(m);
        Assert.Contains("Geschäftsreisende", m[0].Text);
        w.KlassenMelden(m);
        Assert.Single(m); // kein zweites Mal
        var json = Spielstand.Speichern(w);
        var w2 = Motel();
        Spielstand.Laden(w2, json);
        Assert.Contains("geschaeft", w2.KlassenGemeldet);
        var m2 = new List<Meldung>();
        w2.KlassenMelden(m2);
        Assert.Empty(m2);
        w2.NeuesMotel(3);
        Assert.Empty(w2.KlassenGemeldet);
    }
}
