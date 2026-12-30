using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Wissen;

namespace Uprise.Core.Tests;

/// <summary>Normans Rückmeldung vom 30.12.2026: nachträglicher Träger, zu kurze Stützen, Forschungspfad (Prüffälle 216–225).</summary>
public class Rueckmeldung3012Tests
{
    private static Punkt M(double x, double y) => Punkt.AusMetern(x, y);

    /// <summary>5 m weit gespannte Holzdecke auf zwei Stützen, Linie in 3 m Höhe.</summary>
    private static (Bauwerk Bw, int Decke) Zimmer()
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        bw.Setze(BauteilArt.Stuetze, "holz", M(0, 0), M(0, 3));
        bw.Setze(BauteilArt.Stuetze, "holz", M(5, 0), M(5, 3));
        return (bw, bw.Setze(BauteilArt.Decke, "holz", M(0, 3), M(5, 3)).Id);
    }

    private static double Last(Bauwerk bw, int id) => bw.Statik.Teile[id].Auslastung;

    [Fact]
    public void Prueffall216_Traeger_direkt_unter_der_Decke_entlastet_sie_ohne_weitere_Stuetze()
    {
        var (bw, decke) = Zimmer();
        double vorher = Last(bw, decke);
        var traeger = bw.Hinzufuegen(BauteilArt.Traeger, "holz", M(0, 2.5), M(5, 2.5), out var grund);
        Assert.True(traeger is not null, grund);
        Assert.True(bw.Statik.Teile[traeger!.Id].Auslastung > 0.05); // er trägt wirklich mit
        Assert.True(Last(bw, decke) < 0.85 * vorher, $"{vorher:P0} → {Last(bw, decke):P0}");
    }

    [Fact]
    public void Prueffall217_Traeger_mit_Abstand_zur_Decke_hilft_nicht()
    {
        var (bw, decke) = Zimmer();
        double vorher = Last(bw, decke);
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 1.5), M(5, 1.5));
        Assert.True(Last(bw, decke) > 0.85 * vorher);
    }

    [Fact]
    public void Prueffall218_Kurze_Stuetze_zwischen_Traeger_und_Decke_aendert_kaum_etwas()
    {
        var (bw, decke) = Zimmer();
        bw.Setze(BauteilArt.Traeger, "holz", M(0, 2.5), M(5, 2.5));
        double mitTraeger = Last(bw, decke);
        Assert.NotNull(bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(2.5, 2.5), M(2.5, 3), out var grund));
        Assert.Null(grund);
        Assert.InRange(Last(bw, decke), mitTraeger - 0.03, mitTraeger + 0.03);
    }

    [Theory] // Prüffall 219
    [InlineData(0.25, false)]
    [InlineData(0.75, false)]
    [InlineData(1, true)]
    public void Prueffall219_Stuetzen_unter_einem_Meter_gehen_nicht(double hoehe, bool geht)
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        var b = bw.Hinzufuegen(BauteilArt.Stuetze, "holz", M(2, 0), M(2, hoehe), out var grund);
        Assert.Equal(geht, b is not null);
        if (!geht) Assert.Contains("Zu kurz", grund);
    }

    private static Forschungsabteilung Forschung(double geld)
    {
        var kasse = new Kasse(() => 1) { Unbegrenzt = false };
        kasse.Buchen(Buchungsgruppe.Bau, "Start", geld);
        return new Forschungsabteilung(Forschungsregeln.Standard(), kasse);
    }

    [Fact]
    public void Prueffall220_Voraussetzungen_kommen_automatisch_in_richtiger_Reihenfolge_davor()
    {
        var kasse = new Kasse(() => 1) { Unbegrenzt = false };
        kasse.Buchen(Buchungsgruppe.Bau, "Start", 10000);
        var f = new Forschungsabteilung(Forschungsregeln.Standard(), kasse);
        Assert.True(f.EinreihenMitPfad("elektrik3", out var grund), grund);
        Assert.Equal(new[] { "elektrik1", "elektrik2", "elektrik3" }, f.Schlange);
        Assert.Equal(10000 - f.Schlange.Sum(id => f.Regeln.Finde(id)!.Euro), kasse.Kontostand, 2);
    }

    [Fact]
    public void Prueffall221_Schon_Eingereihtes_kommt_nicht_doppelt()
    {
        var f = Forschung(10000);
        Assert.True(f.Einreihen("elektrik1", out _));
        Assert.True(f.EinreihenMitPfad("elektrik3", out _));
        Assert.Equal(new[] { "elektrik1", "elektrik2", "elektrik3" }, f.Schlange);
    }

    [Fact]
    public void Prueffall222_Reicht_das_Geld_nicht_fuer_alle_wird_nichts_eingereiht()
    {
        var f = Forschung(1000); // Elektrik 1 allein wäre bezahlbar
        Assert.False(f.EinreihenMitPfad("elektrik3", out var grund));
        Assert.Contains("Zu wenig Geld", grund);
        Assert.Empty(f.Schlange);
    }

    [Fact]
    public void Prueffall223_Reichen_die_Plaetze_nicht_wird_nichts_eingereiht()
    {
        var f = Forschung(100000);
        Assert.True(f.EinreihenMitPfad("heizung_strom", out _)); // 5 Plätze
        while (f.Schlange.Count < f.Regeln.Warteschlange - 1)
            f.Einreihen(f.Regeln.Projekte.First(p => f.Grund(p.Id) is null).Id, out _);
        var vorher = f.Schlange.ToList();
        var ziel = f.Regeln.Projekte.First(p => f.FehlenderPfad(p.Id).Count == 2);
        Assert.False(f.EinreihenMitPfad(ziel.Id, out var grund));
        Assert.Contains("Zu wenig Platz", grund);
        Assert.Equal(vorher, f.Schlange);
        Assert.True(f.Einreihen(f.Regeln.Projekte.First(p => f.Grund(p.Id) is null).Id, out _));
        Assert.Contains("voll", f.Grund(f.Regeln.Projekte.First(p => !f.Schlange.Contains(p.Id)).Id));
    }

    [Fact]
    public void Prueffall224_Jeder_Pfad_passt_in_die_leere_Schlange_und_ist_richtig_sortiert()
    {
        var regeln = Forschungsregeln.Standard();
        foreach (var p in regeln.Projekte)
        {
            var pfad = Forschungsbaum.Pfad(regeln, p.Id).Select(x => x.Id).ToList();
            Assert.Equal(p.Id, pfad[^1]);
            Assert.True(pfad.Count <= regeln.Warteschlange, p.Id);
            foreach (var x in pfad) Assert.All(regeln.Finde(x)!.Voraussetzungen, v => Assert.InRange(pfad.IndexOf(v), 0, pfad.IndexOf(x) - 1));
        }
    }

    [Fact]
    public void Prueffall225_Abbrechen_nennt_vorher_was_mit_rausfliegt()
    {
        var f = Forschung(10000);
        f.EinreihenMitPfad("elektrik3", out _);
        Assert.Equal(new[] { "elektrik2", "elektrik3" }, f.FliegtRaus("elektrik2").Select(p => p.Id));
        f.Abbrechen("elektrik2");
        Assert.Equal(new[] { "elektrik1" }, f.Schlange);
    }
}
