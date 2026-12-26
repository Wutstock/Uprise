using Uprise.Core.Geld;
using Uprise.Core.Umgebung;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Karte der Umgebung, Schritt 1 (Norman R43, 26.12.2026): Prüffälle 179–184.</summary>
public class UmgebungTests
{
    private static readonly Umgebungsregeln Regeln = Umgebungsregeln.Standard();

    private static Spielwelt Motel(int startzahl = 3)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(startzahl);
        w.Kasse.Buchen(Buchungsgruppe.Bau, "Probe", 20000, null);
        return w;
    }

    private static string Bild(Landschaft l) => string.Concat(Enumerable.Range(0, l.Felder).SelectMany(x =>
        Enumerable.Range(0, l.Felder).Select(y => l.Strasse(x, y) ? '#' : (char)('0' + (int)l.Gelaende(x, y)))));

    /// <summary>Ein Ziel im Nebel, das ein Ausflug erreicht: in der Richtung eines unbekannten Orts.</summary>
    private static (double X, double Y) Ziel(Erkundung e)
    {
        var o = e.Landschaft.Orte.Where(o => !e.IstEntdeckt(o)).MinBy(o => o.EntfernungKm)!;
        double kuerzen = Math.Min(1, (e.UmkreisKm + e.Ausflugsregeln.ReichweiteKm - 0.1) / o.EntfernungKm);
        return (o.XKm * kuerzen, o.YKm * kuerzen);
    }

    [Fact]
    public void Prueffall179_Gleiche_Startzahl_gleiche_Landschaft()
    {
        var a = Landschaftserzeuger.Erzeugen(Regeln, 7);
        var b = Landschaftserzeuger.Erzeugen(Regeln, 7);
        Assert.Equal(Bild(a), Bild(b));
        Assert.Equal(a.Orte, b.Orte);
        Assert.NotEqual(Bild(a), Bild(Landschaftserzeuger.Erzeugen(Regeln, 8)));
    }

    [Fact]
    public void Prueffall180_Jede_Karte_hat_alle_Orte_mit_Strasse_und_ein_nahes_Dorf()
    {
        foreach (int zahl in Enumerable.Range(1, 40))
        {
            var l = Landschaftserzeuger.Erzeugen(Regeln, zahl);
            Assert.Equal(Regeln.Orte.Count, l.Orte.Count);
            Assert.Equal(l.Orte.Count, l.Orte.Select(o => o.Name).Distinct().Count());
            Assert.Contains(l.Orte, o => o.Art == Ortsart.Dorf && o.EntfernungKm <= Regeln.Entdecken.StartKm);
            var erreichbar = AmHaus(l);
            foreach (var o in l.Orte)
            {
                Assert.True(l.Enthaelt(o.XKm, o.YKm), $"Startzahl {zahl}: {o.Name} liegt neben der Karte");
                Assert.Contains(((int)(o.XKm / l.FeldKm + l.Felder / 2.0), (int)(o.YKm / l.FeldKm + l.Felder / 2.0)), erreichbar);
            }
        }
    }

    /// <summary>Alle Straßenfelder, die über Straßen mit dem Haus verbunden sind.</summary>
    private static HashSet<(int, int)> AmHaus(Landschaft l)
    {
        var gesehen = new HashSet<(int, int)> { (l.Felder / 2, l.Felder / 2) };
        var offen = new Queue<(int X, int Y)>(gesehen);
        while (offen.TryDequeue(out var f))
            foreach (var n in new[] { (X: f.X + 1, f.Y), (X: f.X - 1, f.Y), (f.X, Y: f.Y + 1), (f.X, Y: f.Y - 1) })
                if (n.X >= 0 && n.Y >= 0 && n.X < l.Felder && n.Y < l.Felder && l.Strasse(n.X, n.Y) && gesehen.Add(n)) offen.Enqueue(n);
        return gesehen;
    }

    [Fact]
    public void Prueffall181_Nebel_weicht_mit_den_Gaestenaechten_und_meldet_Orte_einmal()
    {
        var e = Motel().Umgebung;
        Assert.Contains(e.Bekannte, o => o.Art == Ortsart.Dorf);
        Assert.False(e.Bekannt(e.UmkreisKm + 1, 0));
        double vorher = e.UmkreisKm;
        var meldungen = new List<Meldung>();
        e.NeuerTag(2, (int)Regeln.Entdecken.GaestenaechteJeKm * 20, meldungen);
        Assert.Equal(vorher + 20, e.UmkreisKm, 6);
        Assert.Equal(e.Landschaft.Orte.Count, e.Bekannte.Count());
        int neu = meldungen.Count;
        Assert.True(neu > 0);
        e.NeuerTag(3, 5, meldungen);
        Assert.Equal(neu, meldungen.Count);
    }

    [Fact]
    public void Prueffall182_Ausflug_kostet_dauert_und_deckt_auf()
    {
        var w = Motel();
        var e = w.Umgebung;
        var (x, y) = Ziel(e);
        double kasse = w.Kasse.Kontostand;
        Assert.True(e.Losschicken(x, y, 5, out var grund), grund);
        Assert.Equal(kasse - Regeln.Ausflug.Preis, w.Kasse.Kontostand, 6);
        Assert.NotNull(e.Grund(x, y)); // nur einer zugleich
        var meldungen = new List<Meldung>();
        e.NeuerTag(5 + Regeln.Ausflug.Tage - 1, 0, meldungen);
        Assert.False(e.Bekannt(x, y));
        e.NeuerTag(5 + Regeln.Ausflug.Tage, 0, meldungen);
        Assert.True(e.Bekannt(x, y));
        Assert.Null(e.Unterwegs);
        Assert.NotEmpty(meldungen);
    }

    [Fact]
    public void Prueffall183_Kein_Ausflug_ins_Bekannte_zu_weit_weg_oder_ohne_Geld()
    {
        var w = Motel();
        var e = w.Umgebung;
        Assert.NotNull(e.Grund(1, 1));
        Assert.NotNull(e.Grund(e.UmkreisKm + Regeln.Ausflug.ReichweiteKm + 1, 0));
        Assert.NotNull(e.Grund(500, 0));
        w.Kasse.Buchen(Buchungsgruppe.Bau, "Leer", -w.Kasse.Kontostand, null);
        var (x, y) = Ziel(e);
        Assert.False(e.Losschicken(x, y, 1, out var grund));
        Assert.NotNull(grund);
        Assert.Null(e.Unterwegs);
    }

    [Fact]
    public void Prueffall184_Spielstand_behaelt_Entdecktes_und_den_Ausflug()
    {
        var w = Motel(11);
        w.Umgebung.NeuerTag(2, 45, new List<Meldung>());
        var (x, y) = Ziel(w.Umgebung);
        Assert.True(w.Umgebung.Losschicken(x, y, 2, out _));
        string text = Spielstand.Speichern(w);
        var neu = Motel(3);
        Spielstand.Laden(neu, text);
        Assert.Equal(45, neu.Umgebung.Gaestenaechte);
        Assert.Equal(w.Umgebung.Unterwegs, neu.Umgebung.Unterwegs);
        Assert.Equal(w.Umgebung.Stand.Entdeckt, neu.Umgebung.Stand.Entdeckt);
        Assert.Equal(w.Umgebung.Landschaft.Orte, neu.Umgebung.Landschaft.Orte);
    }

    // ---------- Schritt 2: Orte anbinden (R43-2), Prüffälle 185–188 ----------

    private static Ort Finde(Spielwelt w, Ortsart art)
    {
        w.Umgebung.NeuerTag(2, 1000, new List<Meldung>()); // alles aufdecken
        return w.Umgebung.Landschaft.Orte.First(o => o.Art == art);
    }

    [Fact]
    public void Prueffall185_Anbinden_kostet_einmal_und_nur_entdeckte_Orte()
    {
        var w = Motel();
        var fern = w.Umgebung.Landschaft.Orte.First(o => !w.Umgebung.IstEntdeckt(o));
        Assert.False(w.Ortsanbindung.Anbinden(fern, out var grund));
        Assert.NotNull(grund);
        var dorf = w.Umgebung.Bekannte.First();
        double kasse = w.Kasse.Kontostand;
        Assert.Empty(w.Ortsanbindung.Gaeste(Jahreszeit.Fruehling));
        Assert.True(w.Ortsanbindung.Anbinden(dorf, out grund), grund);
        Assert.Equal(kasse - 300, w.Kasse.Kontostand, 6);
        Assert.False(w.Ortsanbindung.Anbinden(dorf, out _));
        Assert.Equal(0.3, w.Ortsanbindung.Gaeste(Jahreszeit.Fruehling).Sum(g => g.JeTag), 6);
    }

    [Fact]
    public void Prueffall186_Alle_Orte_zusammen_hoechstens_drei_Gaeste_Ausflugsziele_im_Sommer_mehr()
    {
        var w = Motel();
        var ziel = Finde(w, Ortsart.Ausflug);
        Assert.True(w.Ortsanbindung.Anbinden(ziel, out _));
        Assert.True(w.Ortsanbindung.Gaeste(Jahreszeit.Sommer).Sum(g => g.JeTag) > w.Ortsanbindung.Gaeste(Jahreszeit.Winter).Sum(g => g.JeTag));
        foreach (var o in w.Umgebung.Bekannte.ToList()) w.Ortsanbindung.Anbinden(o, out _);
        Assert.Equal(w.Umgebung.Landschaft.Orte.Count, w.Ortsanbindung.Nummern.Count);
        Assert.Equal(Regeln.Anbindung.HoechstensGaeste, w.Ortsanbindung.Gaeste(Jahreszeit.Sommer).Sum(g => g.JeTag), 6);
    }

    [Fact]
    public void Prueffall187_Anspruchsvolle_Gaeste_erst_mit_Ruf_und_Angebot_der_Rest_wirklich_mehr()
    {
        var w = Motel();
        Assert.True(w.Ortsanbindung.Anbinden(Finde(w, Ortsart.Stadt), out _));
        var aus = w.Gaeste.Ortsgaeste(Jahreszeit.Fruehling);
        Assert.Contains(aus, g => g.KlasseId == "standard");
        Assert.DoesNotContain(aus, g => g.KlasseId == "geschaeft"); // das kleine Motel erfüllt R39-1 noch nicht
        var anreise = new Uprise.Core.Gaeste.Anreise(w.Gaeste.Regeln);
        double Schnitt(IReadOnlyList<Uprise.Core.Gaeste.Ortsgaeste>? orte) => Enumerable.Range(1, 2000)
            .Average(t => (double)anreise.Plan(3, t, Jahreszeit.Fruehling, 3, 0, 0, orte: orte).Count);
        Assert.InRange(Schnitt(aus) - Schnitt(null), 0.42, 0.58);
    }

    [Fact]
    public void Prueffall188_Spielstand_behaelt_die_Anbindung()
    {
        var w = Motel(11);
        Assert.True(w.Ortsanbindung.Anbinden(Finde(w, Ortsart.Stadt), out _));
        var neu = Motel(3);
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(w.Ortsanbindung.Nummern, neu.Ortsanbindung.Nummern);
        neu.NeuesMotel(4);
        Assert.Empty(neu.Ortsanbindung.Nummern);
    }
}
