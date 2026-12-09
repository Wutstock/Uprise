using Uprise.Core.Hilfe;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Tipp-Kaertchen vom Hausmeister (UI-Konzept 12, Bauplan 0.4 Teil H).</summary>
public class TippTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    [Fact]
    public void Jeder_Tipp_hat_eine_Bedingung_und_Text()
    {
        var t = Tippgeber.Standard();
        Assert.True(t.Alle.Count >= 8);
        Assert.All(t.Alle, x => Assert.False(string.IsNullOrWhiteSpace(x.Text)));
        Assert.Throws<FormatException>(() => new Tippgeber("x", new[] { new Tipp("gibtsnicht", "?") }));
    }

    [Fact]
    public void Tipps_kommen_einmal_in_Reihenfolge_sobald_die_Lage_eintritt()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        Assert.Equal("start", t.Naechster(w)!.Id);
        t.Merken("start");
        Assert.NotEqual("haltestelle", t.Naechster(w)?.Id); // erst wenn das kaputte Zimmer repariert ist
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        Assert.Equal("haltestelle", t.Naechster(w)!.Id);
        t.Merken("haltestelle");
        w.Aussenanlagen.HaltestelleBauen(out _);
        Assert.Equal("raumbauen", t.Naechster(w)!.Id);
        t.Merken("raumbauen");
        Assert.NotEqual("raumbauen", t.Naechster(w)?.Id);
    }

    [Fact]
    public void Abgeschaltet_oder_im_Sandkasten_kommt_nichts()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        t.Aus = true;
        Assert.Null(t.Naechster(w));
        t.Aus = false;
        w.Sandkasten();
        Assert.Null(t.Naechster(w));
    }

    [Fact]
    public void Knappe_Kasse_und_Buchhaltung_bringen_ihre_Tipps()
    {
        var w = Motel();
        var t = Tippgeber.Standard();
        foreach (var x in t.Alle.Where(x => x.Id is not ("knapp" or "preise"))) t.Merken(x.Id);
        Assert.Null(t.Naechster(w));
        w.Kasse.Buchen(Geld.Buchungsgruppe.Betrieb, "Test", -2700);
        Assert.Equal("knapp", t.Naechster(w)!.Id);
        t.Merken("knapp");
        w.Forschung.Setzen(new[] { "buchhaltung1" }, Array.Empty<KeyValuePair<string, double>>(),
            Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        Assert.Equal("preise", t.Naechster(w)!.Id);
    }
}

/// <summary>„3 dringendste Probleme“ in der Uebersicht (Bauplan 0.4, Teil H).</summary>
public class ProblemlisteTests
{
    [Fact]
    public void Startmotel_kaputtes_Zimmer_steht_oben_mit_Ort()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        var p = Problemliste.Dringendste(w);
        Assert.InRange(p.Count, 1, 3);
        Assert.Contains("kaputt", p[0].Text);
        var kaputt = w.Raumplan.Raeume.Single(r => r.Kaputt);
        Assert.InRange(p[0].XMeter!.Value, kaputt.VonM, kaputt.BisM);
    }

    [Fact]
    public void Minus_kommt_vor_dem_kaputten_Zimmer_und_hoechstens_drei()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Kasse.Buchen(Geld.Buchungsgruppe.Betrieb, "Test", -3500);
        w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 15, 18, 1), out _); // oben ohne Treppe (im Sandkasten sofort, hier Baustelle)
        var p = Problemliste.Dringendste(w);
        Assert.Contains("Minus", p[0].Text);
        Assert.Null(p[0].XMeter);
        Assert.True(p.Count <= 3);
    }

    [Fact]
    public void Im_Sandkasten_nur_Einsturzgefahr()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.Sandkasten();
        Assert.Empty(Problemliste.Dringendste(w));
    }

    [Fact]
    public void Warnsymbol_blendet_ein_Problem_fuer_einen_Spieltag_aus()
    {
        // Norman 09.12.2026 (R6-2, T-45): Rechtsklick blendet einen Eintrag einen Spieltag lang aus.
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        var liste = new Warnliste();
        var alle = Problemliste.Alle(w).ToList();
        var kaputt = alle.Single(p => p.Schluessel.StartsWith("kaputt:"));
        liste.Ausblenden(kaputt, 600);
        Assert.DoesNotContain(liste.Aktuell(alle, 600 + 60), p => p.Schluessel == kaputt.Schluessel);
        Assert.Contains(liste.Aktuell(alle, 600 + Warnliste.AusblendenMinuten), p => p.Schluessel == kaputt.Schluessel);
        liste.Leeren();
        Assert.Equal(alle.Count, liste.Aktuell(alle, 601).Count);
    }

    [Fact]
    public void Rezeption_ohne_Personal_ist_ein_Problem()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        Assert.DoesNotContain(Problemliste.Alle(w), p => p.Schluessel == "rezeption");
        w.Personal.Startteam(Array.Empty<Startkraft>());
        Assert.Contains(Problemliste.Alle(w), p => p.Schluessel == "rezeption" && p.Text.Contains("Personal"));
    }
}

/// <summary>Name des Hauses (Norman 09.12.2026, R6-1, T-40).</summary>
public class HotelnameTests
{
    [Fact]
    public void Vorschlag_aus_der_Datei_und_Eingabe_aufgeraeumt()
    {
        var start = Startwerte.Standard();
        string v = Hotelname.Vorschlag(start, 7);
        Assert.Equal(v, Hotelname.Vorschlag(start, 7));
        Assert.Contains(start.HotelArten, a => v.StartsWith(a + " "));
        Assert.Equal("Pension Abendrot", Hotelname.Bereinigen("  Pension   Abendrot ", v));
        Assert.Equal(v, Hotelname.Bereinigen("   ", v));
        Assert.Equal(Hotelname.MaxZeichen, Hotelname.Bereinigen(new string('x', 50), v).Length);
    }

    [Fact]
    public void Name_kommt_mit_dem_Spielstand_zurueck()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3, name: "Gasthof Kranich");
        Assert.Equal("Gasthof Kranich", w.Hotelname);
        var json = Spielstand.Speichern(w);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal("Gasthof Kranich", neu.Hotelname);
    }
}

/// <summary>Klapp-Übersicht rechts (Norman 09.12.2026, R7-1, T-44).</summary>
public class LaufendesTests
{
    [Fact]
    public void Startmotel_zeigt_Team_und_leere_Bau_und_Forschung()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        Assert.Empty(Laufendes.Bau(w));
        Assert.Empty(Laufendes.Forschung(w));
        Assert.Equal(w.Personal.Team.Count, Laufendes.Personal(w).Count);
        Assert.Contains(Laufendes.Personal(w), z => z.Text.Contains("Rezeption"));
        Assert.NotNull(w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 1, 4, 1), out _));
        var bau = Laufendes.Bau(w);
        Assert.Single(bau);
        Assert.Contains("noch", bau[0].Text);
        Assert.InRange(bau[0].Anteil!.Value, 0, 1);
    }
}
