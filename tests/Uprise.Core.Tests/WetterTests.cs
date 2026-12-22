using Uprise.Core.Welt;
using Uprise.Core.Wetter;

namespace Uprise.Core.Tests;

/// <summary>Paket Wetter, Teil A/B (Bauplan_Wetter.md): Prüffälle 121 und 122.</summary>
public class WetterTests
{
    private static readonly Wetterregeln Regeln = Wetterregeln.Standard();

    [Fact]
    public void Prueffall121_Phasen_sind_wiederholbar_halten_ihre_Laenge_und_passen_zur_Jahreszeit()
    {
        var a = new Wetterdienst(Regeln, () => 7);
        var b = new Wetterdienst(Regeln, () => 7);
        var c = new Wetterdienst(Regeln, () => 8);
        int stunden = 3 * 28 * 24, anders = 0;
        Wetterphase? vorher = null;
        for (int h = 0; h < stunden; h++)
        {
            var p = a.Phase(h);
            Assert.Equal(p, b.Phase(h));
            if (a.Lage(h) != c.Lage(h)) anders++;
            if (vorher is not null && p != vorher)
            {
                Assert.Equal(vorher.BisStunde, p.VonStunde);
                Assert.False(vorher.Lage == Wetterlage.Sturm && p.Lage == Wetterlage.Sturm, "zweimal Sturm");
            }
            var (min, max) = Regeln.Phase(p.Lage);
            Assert.InRange(p.BisStunde - p.VonStunde, min, max);
            if (new Kalender(p.VonStunde * 60).Jahreszeit == Jahreszeit.Sommer) Assert.NotEqual(Wetterlage.Schnee, p.Lage);
            vorher = p;
        }
        Assert.True(anders > stunden / 10, "andere Karte, anderes Wetter");
        // Rückwärts fragen gibt dasselbe (Laden eines älteren Stands).
        Assert.Equal(a.Phase(100), new Wetterdienst(Regeln, () => 7).Phase(100));
    }

    [Fact]
    public void Prueffall121_Ueber_viele_Karten_kommt_jede_Wetterlage_vor_und_Winter_bringt_Schnee()
    {
        var zaehler = new Dictionary<Wetterlage, int>();
        int winterSchnee = 0, winter = 0;
        for (int karte = 1; karte <= 20; karte++)
        {
            var w = new Wetterdienst(Regeln, () => karte);
            for (int h = 0; h < 28 * 24; h++)
            {
                var l = w.Lage(h);
                zaehler[l] = zaehler.GetValueOrDefault(l) + 1;
                if (new Kalender(h * 60.0).Jahreszeit == Jahreszeit.Winter) { winter++; if (l == Wetterlage.Schnee) winterSchnee++; }
            }
        }
        Assert.All(Enum.GetValues<Wetterlage>(), l => Assert.True(zaehler.GetValueOrDefault(l) > 0, l.ToString()));
        Assert.True(winterSchnee > winter / 5, $"Winter mit Schnee: {winterSchnee}/{winter}");
        Assert.True(zaehler[Wetterlage.Sonne] > zaehler[Wetterlage.Sturm] * 3);
    }

    [Fact]
    public void Prueffall122_Temperatur_kuehlster_Punkt_5_Uhr_waermster_15_Uhr_und_Schnee_wird_Regen()
    {
        var w = new Wetterdienst(Regeln, () => 3);
        Assert.Equal(-1, w.Tageskurve(5), 6);
        Assert.Equal(1, w.Tageskurve(15), 6);
        Assert.InRange(w.Tageskurve(10), -0.01, 0.01);
        for (double h = 0; h < 24; h += 0.5) Assert.InRange(w.Tageskurve(h), -1, 1);
        // Gleiche Phase: 15 Uhr wärmer als 5 Uhr, sofern beide in derselben Phase liegen.
        for (int tag = 0; tag < 28; tag++)
        {
            double frueh = tag * 24 + 5, mittag = tag * 24 + 15;
            if (w.Phase(frueh) == w.Phase(mittag))
                Assert.Equal(2 * Regeln.TagesSchwankung, w.Temperatur(mittag) - w.Temperatur(frueh), 6);
        }
        // Schnee sieht man nur bis zur Schneegrenze.
        for (int karte = 1; karte <= 10; karte++)
        {
            var k = new Wetterdienst(Regeln, () => karte);
            for (int h = 0; h < 28 * 24; h++)
            {
                if (k.Lage(h) == Wetterlage.Schnee) Assert.True(k.Temperatur(h) <= Regeln.SchneeHoechstens);
                if (k.Phase(h).Lage == Wetterlage.Schnee && k.Temperatur(h) > Regeln.SchneeHoechstens) Assert.Equal(Wetterlage.Regen, k.Lage(h));
            }
        }
    }

    [Fact]
    public void Die_Spielwelt_kennt_Wetter_und_Temperatur()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        Assert.Equal(w.Wetter.Lage(w.Bauwerk.Spielminuten / 60), w.WetterJetzt);
        Assert.InRange(w.TemperaturJetzt, -20, 40);
    }
}
