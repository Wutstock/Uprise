using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.5, Teil D: Holzoefen (Prueffall 55) und kleines Ofenfeuer (Prueffall 56).</summary>
public class HeizungTests
{
    private static readonly Heizregeln Regeln = Heizregeln.Standard();

    private static (Raumplan Plan, Heizung Heizung) Haus(params Raum[] raeume)
    {
        var plan = new Raumplan(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Raumkatalog.Standard());
        foreach (var r in raeume) plan.Einsetzen(r);
        return (plan, new Heizung(Regeln, plan));
    }

    private static Raum Zimmer(int id, int von, bool ofen = true, double zustand = 1) =>
        new(id, "zimmer_einfach", von, von + 3, 0, zustand, Ofen: ofen);

    private static readonly IReadOnlySet<int> Keiner = new HashSet<int>();

    [Fact]
    public void Fall55_Waerme_ist_nur_im_Herbst_und_Winter_Pflicht()
    {
        var (plan, h) = Haus(Zimmer(1, 0, ofen: false), new Raum(2, "abstellraum", 3, 5, 0));
        var zimmer = plan.Finde(1)!;
        Assert.True(h.Warm(zimmer, Jahreszeit.Fruehling));
        Assert.True(h.Warm(zimmer, Jahreszeit.Sommer));
        Assert.False(h.Warm(zimmer, Jahreszeit.Herbst));
        Assert.False(h.Warm(zimmer, Jahreszeit.Winter));
        Assert.True(h.Warm(plan.Finde(2)!, Jahreszeit.Winter)); // Abstellraum braucht keine Waerme
        h.OefenEinbauen();
        Assert.True(h.Warm(plan.Finde(1)!, Jahreszeit.Winter));
        Assert.False(plan.Finde(2)!.Ofen);
    }

    [Fact]
    public void Fall55_Holz_nur_an_Brenntagen_Zimmer_nur_belegt_Rezeption_braucht_keinen()
    {
        // Norman 10.12.2026 (T-64): Ofen nur noch in Gaestezimmern; ein alter Ofen in der Rezeption brennt nicht.
        var (_, h) = Haus(Zimmer(1, 0), Zimmer(2, 3), new Raum(3, "rezeption", 6, 9, 0, Ofen: true), new Raum(4, "abstellraum", 9, 11, 0));
        Assert.False(h.BrauchtWaerme("rezeption"));
        Assert.Empty(h.Posten(Jahreszeit.Sommer, new HashSet<int> { 1, 2 }, 1));
        var winter = h.Posten(Jahreszeit.Winter, new HashSet<int> { 1 }, 1).ToList();
        Assert.Equal(new int?[] { 1 }, winter.Select(p => p.RaumId).OrderBy(i => i).ToArray());
        Assert.All(winter, p => Assert.Equal(Regeln.HolzJeBrenntag, p.Betrag, 6)); // Holzlager vorhanden
    }

    [Fact]
    public void Fall55_Ohne_Holzlager_kostet_Holz_die_Haelfte_mehr()
    {
        var (_, h) = Haus(Zimmer(1, 0));
        Assert.Equal(Regeln.HolzJeBrenntag * 1.5, h.HolzpreisJeOfen, 6);
    }

    [Fact]
    public void Fall55_Hausmeister_reicht_oder_Ofen_geht_aus()
    {
        var raeume = Enumerable.Range(1, 14).Select(i => Zimmer(i, (i - 1) * 3, zustand: 1 - i * 0.01)).ToArray();
        var (plan, h) = Haus(raeume);
        var alle = raeume.Select(r => r.Id).ToHashSet();
        Assert.Equal(12, h.Schafft(1)); // 120 min / 10 min

        var meldungen = new List<Meldung>();
        h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, Keiner, alle, 1, new Random(1), meldungen);
        Assert.Equal(2, h.Kalt.Count);
        Assert.Contains(14, h.Kalt); // schlechtester Zustand zuerst kalt
        Assert.Contains(13, h.Kalt);
        Assert.False(h.Warm(plan.Finde(14)!, Jahreszeit.Winter));
        Assert.Single(meldungen);

        meldungen.Clear();
        h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, Keiner, alle, 2, new Random(1), meldungen);
        Assert.Empty(h.Kalt);
        Assert.Empty(meldungen);

        h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, Keiner, Keiner, 0, new Random(1), meldungen);
        Assert.Equal(14, h.Kalt.Count); // niemand legt nach: auch freie Zimmer bleiben kalt
        h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Sommer, Keiner, alle, 0, new Random(1), meldungen);
        Assert.Empty(h.Kalt); // im Sommer wird nicht geheizt
    }

    [Fact]
    public void Fall56_Ofenfeuer_Haeufigkeit_ueber_10000_Ofentage()
    {
        var (plan, h) = Haus(Zimmer(1, 0), Zimmer(2, 10)); // zwei belegte Zimmer (seit T-64 nur Zimmer mit Ofen)
        var belegt = new HashSet<int> { 1, 2 };
        var z = new Random(4711);
        int feuer = 0;
        for (int tag = 0; tag < 5000; tag++)
        {
            var brannte = h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, belegt, belegt, 1, z, new List<Meldung>());
            feuer += brannte.Count;
            foreach (var r in plan.Raeume.ToList()) plan.Aendern(r with { Zustand = 1 }); // Zustand fest auf 100 %
        }
        // 10.000 Ofentage × 0,3 % = 30 erwartet; grob ±3 Standardabweichungen
        Assert.InRange(feuer, 14, 47);
    }

    [Fact]
    public void Fall56_Feuer_sperrt_den_Raum_einen_Tag_und_greift_nicht_ueber()
    {
        var (plan, h) = Haus(Zimmer(1, 0), Zimmer(2, 3));
        var belegt = new HashSet<int> { 1, 2 };
        var nieFeuer = new Festzufall(0.99);
        // Nur Zimmer 1 brennt: erster Wurf 0, zweiter 0,99
        var brannte = h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, belegt, belegt, 1, new Folge(0.0, 0.99), new List<Meldung>());
        Assert.Single(brannte);
        Assert.True(plan.Finde(1)!.Gesperrt);
        Assert.False(plan.Finde(1)!.Benutzbar);
        Assert.Equal(0.8, plan.Finde(1)!.Zustand, 6);
        Assert.False(plan.Finde(2)!.Gesperrt);

        h.NeuerTag(Jahreszeit.Winter, Jahreszeit.Winter, belegt, belegt, 1, nieFeuer, new List<Meldung>());
        Assert.False(plan.Finde(1)!.Gesperrt); // nach einem Tag wieder frei
    }

    [Fact]
    public void Feuerchance_hoeher_bei_altem_Ofen_und_neben_dem_Holzlager()
    {
        var (plan, h) = Haus(Zimmer(1, 0, zustand: 0.3), new Raum(2, "abstellraum", 3, 5, 0), Zimmer(3, 10));
        Assert.Equal(0.012, h.Feuerchance(plan.Finde(1)!), 6);
        Assert.Equal(0.003, h.Feuerchance(plan.Finde(3)!), 6);
    }

    [Fact]
    public void Motel_hat_Oefen_und_kalte_Zimmer_nehmen_im_Winter_keine_Gaeste()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3);
        Assert.All(welt.Raumplan.Raeume.Where(r => welt.Heizung.BrauchtWaerme(r.ArtId)), r => Assert.True(r.Ofen));
        var zimmer = welt.Raumplan.Raeume.First(r => r.ArtId.StartsWith("zimmer"));
        welt.Heizung.KaltSetzen(new[] { zimmer.Id });
        Assert.False(welt.Heizung.Warm(zimmer, Jahreszeit.Winter));
        Assert.True(welt.Heizung.Warm(zimmer, Jahreszeit.Sommer));
    }

    /// <summary>Gibt immer denselben Wurf.</summary>
    private sealed class Festzufall(double wert) : Random
    {
        public override double NextDouble() => wert;
    }

    /// <summary>Gibt die Wuerfe der Reihe nach, danach 0,99.</summary>
    private sealed class Folge(params double[] werte) : Random
    {
        private int _i;
        public override double NextDouble() => _i < werte.Length ? werte[_i++] : 0.99;
    }
}
