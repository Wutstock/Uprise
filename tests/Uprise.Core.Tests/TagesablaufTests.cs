using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.7, Teil D: Gäste kommen an, warten an der Rezeption, gehen zu Bad und Imbiss (Prüffall 82, DR 1.5).</summary>
public class TagesablaufTests
{
    [Fact]
    public void Fall82_Viele_auf_einmal_an_der_Rezeption_stehen_an()
    {
        var w = SpielsimulationTests.Motel(3).OhneVersorgungspflicht();
        foreach (int x in new[] { 40, 43, 46 }) w.Raumplan.Einsetzen(new Raum(900 + x, "zimmer_einfach", x, x + 3, 0));
        int frei = w.Gaeste.ZimmerAnzahl - w.Gaeste.Gaeste.Count;
        Assert.True(frei >= 3, $"freie Zimmer {frei}");
        Assert.Equal(1, w.Gaeste.Rezeptionskraefte);
        double jetzt = w.Bauwerk.Spielminuten % Kalender.MinutenJeTag;
        double um = Math.Max(jetzt + 1, 10 * 60);
        var ankunft = Enumerable.Range(0, 3).Select(_ => new Ankunft(um, "rucksack", Anreiseart.Bus)).ToList();
        w.Gaeste.Setzen(w.Gaeste.Gaeste, ankunft, w.Gaeste.NaechsteId, 0, Array.Empty<KeyValuePair<string, int>>(), Array.Empty<Belegungstag>());
        w.Zeit.Voranschreiten((um - jetzt) / 60 + 0.01);
        var neu = w.Gaeste.Gaeste.Where(g => g.AnkunftMinute == um).OrderBy(g => g.Id).ToList();
        Assert.Equal(3, neu.Count);
        Assert.Equal(new[] { 0.0, 5, 10 }, neu.Select(g => g.Checkinwarte));
    }

    [Fact]
    public void Nachts_sind_alle_im_Zimmer_morgens_gehen_welche_ins_Bad()
    {
        var w = SpielsimulationTests.Motel(3).OhneVersorgungspflicht();
        w.Aussenanlagen.HaltestelleBauen(out _);
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        foreach (int x in new[] { 40, 43, 46 }) w.Raumplan.Einsetzen(new Raum(900 + x, "zimmer_einfach", x, x + 3, 0));
        w.Raumplan.Einsetzen(new Raum(999, "gemeinschaftsbad", 49, 52, 0));
        for (int i = 0; i < 4 && w.Gaeste.Gaeste.Count < 2; i++) SpielsimulationTests.BisMitternacht(w);
        Assert.NotEmpty(w.Gaeste.Gaeste);
        w.Zeit.Voranschreiten(3);
        Assert.All(Aufenthalte.Berechnen(w.Gaeste, w.Raumplan), a => Assert.Equal(Tun.ImZimmer, a.Tun));
        var gaenge = w.Gaeste.GaengeHeute;
        Assert.NotEmpty(gaenge);
        var erster = gaenge.OrderBy(x => x.Los).First();
        // Halb auf dem Hinweg: unterwegs, zwischen Zimmer und Dienst.
        double minute = w.Bauwerk.Spielminuten % Kalender.MinutenJeTag;
        w.Zeit.Voranschreiten((erster.Los + (erster.Ankunft - erster.Los) / 2 - minute) / 60);
        var a = Aufenthalte.Berechnen(w.Gaeste, w.Raumplan).Single(x => x.GastId == erster.GastId);
        Assert.Equal(Tun.Unterwegs, a.Tun);
        var zimmer = w.Raumplan.Finde(erster.ZimmerId)!;
        var dienst = w.Raumplan.Finde(erster.DienstId)!;
        Assert.InRange(a.XM, Math.Min(zimmer.VonM, dienst.VonM) - 2, Math.Max(zimmer.BisM, dienst.BisM) + 2);
        // Während der Bedienung ist er im Dienst.
        if (!erster.Aufgegeben)
        {
            minute = w.Bauwerk.Spielminuten % Kalender.MinutenJeTag;
            w.Zeit.Voranschreiten((erster.Ankunft + erster.Wartezeit + 1 - minute) / 60);
            var b = Aufenthalte.Berechnen(w.Gaeste, w.Raumplan).Single(x => x.GastId == erster.GastId);
            Assert.Equal(Tun.WirdBedient, b.Tun);
            Assert.InRange(b.XM, dienst.VonM, dienst.BisM);
        }
    }

    [Fact]
    public void Pfad_fuehrt_ueber_die_Treppe()
    {
        var netz = new Uprise.Core.Wege.Wegenetz(new[]
        {
            new Raum(1, "treppe", 0, 2, 0), new Raum(2, "flur", 0, 6, 1), new Raum(3, "zimmer", 6, 10, 1),
        }, _ => true, r => r.ArtId == "treppe", 6);
        var pfad = netz.Pfad(new(0, 5), new(1, 8));
        Assert.Equal(new[] { 0, 0, 1, 1 }, pfad.Select(p => p.Stockwerk));
        Assert.Equal(new[] { 5, 1, 1, 8.0 }, pfad.Select(p => p.XM));
    }
}
