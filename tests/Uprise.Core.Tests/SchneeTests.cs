using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using Uprise.Core.Wetter;

namespace Uprise.Core.Tests;

/// <summary>Paket Wetter, Teil C/D (Norman R33 „Freigeben wie vorgeschlagen“): Prüffälle 123, 124 und 126.</summary>
public class SchneeTests
{
    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    /// <summary>Eine Stunde Schneedecke rechnen, mit der Uhr am Ende der Stunde.</summary>
    private static void Stunde(Spielwelt w, double h, List<Meldung> meldungen)
    {
        w.Bauwerk.Spielminuten = (h + 1) * 60;
        w.Schnee.Fortschreiten(1, meldungen);
    }

    private static double ErsteStunde(Spielwelt w, Func<double, bool> bedingung)
    {
        for (double h = 0; h < 3 * 28 * 24; h++) if (bedingung(h + 0.5)) return h;
        throw new InvalidOperationException("nicht gefunden");
    }

    [Fact]
    public void Prueffall123_Schnee_waechst_bei_Schneefall_und_taut_ueber_null_Grad()
    {
        var w = Motel();
        var r = w.Schnee.Regeln;
        var meldungen = new List<Meldung>();
        double h = ErsteStunde(w, t => w.Wetter.Lage(t) == Wetterlage.Schnee);
        Stunde(w, h, meldungen);
        Assert.Equal(r.CmJeStunde, w.Schnee.HoeheCm, 6);
        Assert.Empty(w.Bauwerk.Wetterlasten); // 2 cm: unter der halben Laststufe (5 cm), die Statik rechnet noch nicht nach
        Stunde(w, h + 1, meldungen);
        Assert.NotEmpty(w.Bauwerk.Wetterlasten); // 4 cm → Stufe 5 cm
        w.Schnee.Setzen(40);
        double warm = ErsteStunde(w, t => w.Wetter.Lage(t) != Wetterlage.Schnee && w.Wetter.Temperatur(t) > r.WarmAb);
        Stunde(w, warm, meldungen);
        Assert.Equal(40 - r.TauenWarmCmJeStunde, w.Schnee.HoeheCm, 6);
        // Höchstens 60 cm, auch nach langem Schneefall.
        w.Schnee.Setzen(r.HoechstensCm);
        Stunde(w, h, meldungen);
        Assert.Equal(r.HoechstensCm, w.Schnee.HoeheCm, 6);
    }

    [Fact]
    public void Prueffall123_Schnee_liegt_nur_auf_dem_obersten_Bauteil_jedes_Meters()
    {
        var w = Motel();
        var dach = w.Schnee.Dachmeter();
        Assert.NotEmpty(dach);
        foreach (var (meter, teil) in dach)
        {
            int mitte = meter * Punkt.ViertelJeMeter + 2;
            Assert.DoesNotContain(w.Bauwerk.Bauteile, b => b.Art is BauteilArt.Decke or BauteilArt.Traeger
                && Math.Min(b.Start.X, b.Ende.X) <= mitte && mitte <= Math.Max(b.Start.X, b.Ende.X) && b.Start.Y > teil.Start.Y);
        }
        w.Schnee.Setzen(30);
        Assert.Equal(dach.Count, w.Bauwerk.Wetterlasten.Count);
        Assert.All(w.Bauwerk.Wetterlasten, l => Assert.Equal(0.3 * w.Schnee.Regeln.DichteKgM3 * Materialkatalog.GebaeudetiefeMeter / 1000, l.Tonnen, 6));
    }

    [Fact]
    public void Prueffall124_Schneelast_geht_in_die_Statik_und_Raeumen_nimmt_sie_weg()
    {
        var w = Motel();
        var dachIds = w.Schnee.Dachflaechen().Select(b => b.Id).ToList();
        double ohne = dachIds.Max(id => w.Bauwerk.Statik.Teile[id].Auslastung);
        w.Schnee.Setzen(w.Schnee.Regeln.HoechstensCm);
        double mit = dachIds.Max(id => w.Bauwerk.Statik.Teile[id].Auslastung);
        Assert.True(mit > ohne * 1.2, $"ohne {ohne:0.00}, mit {mit:0.00}");
        double geld = w.Kasse.Kontostand, kosten = w.Schnee.RaeumenKosten;
        Assert.Equal(w.Schnee.Dachmeter().Count * w.Schnee.Regeln.RaeumenEuroJeMeter, kosten);
        Assert.True(w.Schnee.Raeumen(w.Kasse, out var grund), grund);
        Assert.Equal(geld - kosten, w.Kasse.Kontostand, 2);
        Assert.Equal(0, w.Schnee.HoeheCm);
        Assert.Empty(w.Bauwerk.Wetterlasten);
        Assert.Equal(ohne, dachIds.Max(id => w.Bauwerk.Statik.Teile[id].Auslastung), 6);
        Assert.False(w.Schnee.Raeumen(w.Kasse, out grund));
    }

    [Fact]
    public void Prueffall126_Spielstand_speichert_die_Schneehoehe_alte_Staende_ohne_Schnee()
    {
        var w = Motel();
        w.Schnee.Setzen(25);
        string json = Spielstand.Speichern(w);
        var neu = Motel();
        Spielstand.Laden(neu, json);
        Assert.Equal(25, neu.Schnee.HoeheCm, 6);
        Assert.NotEmpty(neu.Bauwerk.Wetterlasten);
        w.Schnee.Setzen(0);
        Assert.DoesNotContain("schneeCm", Spielstand.Speichern(w), StringComparison.OrdinalIgnoreCase);
        neu.Schnee.Setzen(10);
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(0, neu.Schnee.HoeheCm);
    }

    [Fact]
    public void Viel_Schnee_gibt_einmal_einen_Hinweis_mit_Preis()
    {
        var w = Motel();
        var meldungen = new List<Meldung>();
        double h = ErsteStunde(w, t => w.Wetter.Lage(t) == Wetterlage.Schnee);
        w.Schnee.Setzen(w.Schnee.Regeln.WarnCm - 1);
        Stunde(w, h, meldungen);
        Stunde(w, h, meldungen);
        Assert.Single(meldungen);
        Assert.Contains("Dach räumen", meldungen[0].Text);
    }
}
