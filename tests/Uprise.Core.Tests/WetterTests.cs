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

    [Fact]
    public void Prueffall125_Wetter_wirkt_auf_Anreise_Baustelle_und_Heizung()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        Assert.True(Regeln.Anreise(Wetterlage.Sonne) > 1 && Regeln.Anreise(Wetterlage.Sturm) < Regeln.Anreise(Wetterlage.Regen));
        for (int tag = 1; tag <= 28; tag++)
        {
            double f = w.Gaeste.Wetterfaktor(tag);
            Assert.InRange(f, Regeln.Anreise(Wetterlage.Sturm) - 1e-9, Regeln.Anreise(Wetterlage.Sonne) + 1e-9);
            Assert.Equal(w.Wetter.AnreiseFaktor(tag), f, 9);
        }
        // Sturm: Arbeiten am Tragwerk über der Erde ruhen, Keller und Ausbau nicht; Regen und Schnee machen langsamer.
        var oben = new Bauteil(1, BauteilArt.Stuetze, "holz", new Punkt(0, 0), new Punkt(0, 12));
        var unten = new Bauteil(2, BauteilArt.Stuetze, "holz", new Punkt(0, -12), new Punkt(0, -4));
        Assert.True(w.Baufirma.AmTragwerkDraussen(new Bauauftrag(1, "a", new[] { new Bauschritt(oben, 2, 10) })));
        Assert.False(w.Baufirma.AmTragwerkDraussen(new Bauauftrag(2, "b", new[] { new Bauschritt(unten, 2, 10) })));
        Assert.False(w.Baufirma.AmTragwerkDraussen(new Bauauftrag(3, "c", new[] { new Bauschritt(null, 2, 10) })));
        Assert.Equal(0.75, Regeln.BauTempo(Wetterlage.Regen));
        Assert.Equal(1, Regeln.BauTempo(Wetterlage.Sonne));
        // Heizung: an kalten Tagen auch außerhalb der Heizzeit.
        Assert.Equal(w.Wetter.Tagesmittel(w.Kalender.Tag) < Regeln.HeizenUnter, w.Heizung.Kaelte());
        Assert.True(w.Heizung.IstHeizzeit(Jahreszeit.Winter));
        w.Heizung.Kaelte = () => true;
        Assert.True(w.Heizung.IstHeizzeit(Jahreszeit.Sommer));
    }

    [Fact]
    public void Bei_langsamerem_Bautempo_wird_die_Baustelle_fertig_und_die_Uhr_bleibt_nicht_haengen()
    {
        // Regen/Schnee: Bautempo 0,75 (Teil E). Vorher klebte die Uhr an winzigen Schritten, wenn nur ein Rundungsrest fehlte.
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        w.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Finanzierung, "Test", 5000);
        w.Baufirma.Tempo = () => 0.75;
        var angebot = w.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0);
        Assert.True(angebot.Moeglich, angebot.Grund);
        Assert.NotNull(w.Raumbau.Bauen(angebot, out _));
        double rest = w.Baufirma.Auftraege.Sum(a => a.RestStunden);
        Assert.Equal(w.Baufirma.Auftraege.Min(a => a.Aktuell!.Stunden - a.StundenImSchritt) / 0.75, w.Baufirma.StundenBisZumNaechstenTermin, 6);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        w.Zeit.Voranschreiten(rest / 0.75 + 0.5);
        Assert.Empty(w.Baufirma.Auftraege);
        Assert.True(uhr.Elapsed.TotalSeconds < 5, $"{uhr.Elapsed.TotalSeconds:0.0} s");
    }
}
