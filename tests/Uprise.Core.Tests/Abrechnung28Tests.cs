using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>R28-1 (Norman 21.12.2026): laufende Einnahmen und Ausgaben alle 4 Spielstunden.</summary>
public class Abrechnung28Tests
{
    private static Spielwelt Motel()
    {
        var welt = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        welt.NeuesMotel(3, Schwierigkeit.Finde("normal"));
        welt.Zeit.SetzeTempo(1);
        return welt;
    }

    [Fact]
    public void Takt_rechnet_alle_4_Stunden_und_um_Mitternacht_fuer_den_alten_Tag()
    {
        var bw = new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard());
        var zeit = new Uprise.Core.Versagen.Zeitlauf(bw);
        var aufrufe = new List<(int Tag, double Minute, double Anteil)>();
        zeit.Anmelden(new Abrechnungstakt(bw, 4, (t, m, a) => aufrufe.Add((t, m, a))));
        zeit.SetzeTempo(1);
        zeit.Voranschreiten(16.5); // 8 Uhr Tag 1 → 0:30 Tag 2
        Assert.Equal(new[] { (1, 720.0), (1, 960.0), (1, 1200.0), (1, 1440.0) }, aufrufe.Select(a => (a.Tag, a.Minute)));
        Assert.All(aufrufe, a => Assert.Equal(1 / 6.0, a.Anteil, 9));
    }

    [Fact]
    public void Kosten_kommen_ueber_den_Tag_verteilt()
    {
        var welt = Motel();
        double kosten = welt.Betriebskosten.Tageskosten();
        welt.Zeit.Voranschreiten(4.01); // 8 → 12 Uhr
        Assert.Equal(3000 - kosten / 6, welt.Kasse.Kontostand, 0);
    }

    [Fact]
    public void Gaeste_zahlen_laufend_und_insgesamt_genau_den_Preis()
    {
        var welt = Motel();
        for (int stunde = 0; stunde < 24 * 5 && !welt.Gaeste.Gaeste.Any(g => g.Bezahlt > 0); stunde++) welt.Zeit.Voranschreiten(1);
        Assert.Contains(welt.Gaeste.Gaeste, g => g.Bezahlt > 0); // gezahlt, bevor er abreist
        Assert.All(welt.Gaeste.Gaeste, g => Assert.InRange(g.Bezahlt, 0, g.Gesamtpreis + 1e-6));
        Assert.Contains(welt.Kasse.Buchungen, b => b.Gruppe == Buchungsgruppe.Zimmer && b.Betrag > 0);
        // Speichern und Laden behalten, was schon bezahlt ist.
        var bezahlt = welt.Gaeste.Gaeste.ToDictionary(g => g.Id, g => g.Bezahlt);
        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(welt));
        Assert.All(neu.Gaeste.Gaeste, g => Assert.Equal(bezahlt[g.Id], g.Bezahlt, 6));
    }

    [Fact]
    public void Konten_Aktiva_und_Passiva_sind_gleich_gross_mit_Unterkonten()
    {
        var welt = Motel();
        welt.Kredit.Aufnehmen(1000, out _);
        welt.Zeit.Voranschreiten(24 * 3);
        var blatt = welt.Konten(1, welt.Kalender.Tag);
        Assert.Equal(blatt.SummeAktiva, blatt.SummePassiva, 6);
        Assert.Contains(blatt.Aktiva, k => k.Unterkonten.Any(u => u.Name == "Tragwerk" && u.Euro > 0));
        Assert.Contains(blatt.Passiva, k => k.Name == "Kredit" && k.Euro == 1000);
        var personal = Assert.Single(blatt.Aufwand, k => k.Name == "Personal");
        Assert.True(personal.Unterkonten.Count >= 2); // Lohn je Mitarbeiter
        Assert.Equal(personal.Euro, personal.Unterkonten.Sum(u => u.Euro), 6);
        Assert.Equal("Zimmer Standardgast", Kontenblatt.Unterkonto("3 Nächte Standardgast"));
        Assert.Equal("Imbiss: Umsatz", Kontenblatt.Unterkonto("Imbiss: 4 Gäste"));
    }

    [Fact]
    public void Verdichten_fasst_die_Abschnitte_eines_Tags_zusammen()
    {
        var kasse = new Kasse(() => 1) { Unbegrenzt = false };
        for (int i = 0; i < 6; i++) kasse.Buchen(Buchungsgruppe.Personal, "Lohn", -3.67, tag: 1);
        kasse.Buchen(Buchungsgruppe.Zimmer, "Zimmer Einfach", 5, 7, 1);
        kasse.Buchen(Buchungsgruppe.Zimmer, "Zimmer Einfach", 5, 7, 1);
        kasse.Buchen(Buchungsgruppe.Personal, "Lohn", -3.67, tag: 2);
        double vorher = kasse.Summe(1, 2);
        kasse.Verdichten(1);
        Assert.Equal(3, kasse.Buchungen.Count);
        Assert.Equal(vorher, kasse.Summe(1, 2), 6);
        Assert.Contains(kasse.Buchungen, b => b.Tag == 1 && b.Text == "Lohn" && Math.Abs(b.Betrag + 22.02) < 1e-9);
    }
}
