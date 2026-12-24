using Uprise.Core.Gaeste;
using Uprise.Core.Spezialisierung;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Paket „Spezialisierung“ (Norman R34/R35, 24.12.2026): Prüffälle 128–131.</summary>
public class SpezialisierungTests
{
    private static Profilwaechter Waechter() => new(Spezialisierungsregeln.Standard());

    private static Dictionary<string, int> Nacht(int rucksack, int standard) => new() { ["rucksack"] = rucksack, ["standard"] = standard };

    /// <summary>Gleiche Nächte an mehreren Tagen eintragen; gibt die Meldungen des letzten Tags zurück.</summary>
    private static List<Meldung> Tage(Profilwaechter p, ref int tag, int anzahl, int rucksack, int standard)
    {
        var m = new List<Meldung>();
        for (int i = 0; i < anzahl; i++)
        {
            m = new List<Meldung>();
            p.Tagesabschluss(tag++, Nacht(rucksack, standard), m);
        }
        return m;
    }

    [Fact]
    public void Prueffall128_70_Prozent_und_6_Zimmer_ergibt_Herberge_Bronze_69_Prozent_nichts()
    {
        var p = Waechter();
        int tag = 1;
        Tage(p, ref tag, 6, 7, 3);
        Assert.Null(p.Profil); // S-2: erst nach 7 Tagen
        var m = Tage(p, ref tag, 1, 7, 3);
        Assert.Equal("herberge", p.Profil?.Id);
        Assert.Equal(1, p.Stufe);
        Assert.Contains(m, x => x.Text.Contains("Herberge"));

        var q = Waechter();
        tag = 1;
        Tage(q, ref tag, 7, 69, 31);
        Assert.Null(q.Profil);

        var wenig = Waechter(); // 100 % Rucksack, aber nur 5 Zimmer im Schnitt
        tag = 1;
        Tage(wenig, ref tag, 7, 5, 0);
        Assert.Null(wenig.Profil);
    }

    [Fact]
    public void Stufen_Silber_und_Gold_brauchen_Anteil_und_Zimmer()
    {
        var p = Waechter();
        int tag = 1;
        Tage(p, ref tag, 7, 2, 10); // 83 % Standard, 12 Zimmer
        Assert.Equal(("gasthaus", 2), (p.Profil?.Id, p.Stufe));
        Tage(p, ref tag, 7, 2, 20); // 91 %, 22 Zimmer
        Assert.Equal(3, p.Stufe);
        Tage(p, ref tag, 7, 2, 10); // zurück auf 83 %: sinkt auf Silber
        Assert.Equal(2, p.Stufe);
        Tage(p, ref tag, 7, 3, 6); // 67 %: unter Bronze, aber über 60 % → bleibt Bronze
        Assert.Equal(("gasthaus", 1), (p.Profil?.Id, p.Stufe));
        Assert.Null(p.Schonfrist);
    }

    [Fact]
    public void Prueffall129_unter_60_Prozent_Warnung_nach_3_Tagen_weg_vorher_gerettet_bleibt()
    {
        var p = Waechter();
        int tag = 1;
        Tage(p, ref tag, 7, 8, 2);
        Assert.Equal("herberge", p.Profil?.Id);
        // Ein Tag mit vielen Standardgästen drückt den 7-Tage-Anteil unter 60 %.
        var m = Tage(p, ref tag, 1, 0, 30);
        Assert.Equal(3, p.Schonfrist);
        Assert.Contains(m, x => x.Art == Meldungsart.Warnung && x.Text.Contains("Gefahr"));
        Tage(p, ref tag, 2, 5, 5);
        Assert.Equal(1, p.Schonfrist);
        m = Tage(p, ref tag, 1, 5, 5); // gemischt: auch kein neues Profil
        Assert.Null(p.Profil);
        Assert.Equal(0, p.Stufe);
        Assert.Contains(m, x => x.Text.Contains("verloren"));

        var r = Waechter();
        tag = 1;
        Tage(r, ref tag, 7, 8, 2);
        Tage(r, ref tag, 1, 0, 30);
        Assert.Equal(3, r.Schonfrist);
        m = Tage(r, ref tag, 1, 60, 0); // viele Rucksackgäste: Anteil wieder über 60 %
        Assert.Equal("herberge", r.Profil?.Id);
        Assert.Null(r.Schonfrist);
        Assert.Contains(m, x => x.Text.Contains("gehalten"));
    }

    [Fact]
    public void Wirkungen_je_Stufe_und_Nachteil_fuer_die_andere_Klasse()
    {
        var p = Waechter();
        Assert.Equal(1, p.BusFaktor);
        Assert.Equal(1, p.Klassenfaktor("standard"));
        p.Laden(new Profilstand("herberge", 3, 0, Array.Empty<Profiltag>()));
        Assert.Equal(1.35, p.BusFaktor, 6);
        Assert.Equal(0.80, p.Unterhaltsfaktor("zimmer_einfach"), 6);
        Assert.Equal(1, p.Unterhaltsfaktor("zimmer_standard"));
        Assert.Equal(1.20, p.Forschungsfaktor("betrieb"), 6);
        Assert.Equal(1, p.Forschungsfaktor("komfort"));
        Assert.Equal(0.95, p.Klassenfaktor("standard"), 6);
        Assert.Equal(1, p.Klassenfaktor("rucksack"));
        Assert.Equal(1, p.Bereitschaft);
        p.Laden(new Profilstand("gasthaus", 2, 0, Array.Empty<Profiltag>()));
        Assert.Equal(1.08, p.Bereitschaft, 6);
        Assert.Equal(0.2, p.Ruf, 6);
        Assert.Equal(1, p.BusFaktor);
    }

    private static Spielwelt Motel()
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(3);
        return w;
    }

    [Fact]
    public void Prueffall130_Boni_wirken_im_Spiel_Unterhalt_Ruf_Forschung_Busse_Nachteil()
    {
        var w = Motel();
        var einfach = w.Raumplan.Raeume.First(r => r.ArtId == "zimmer_einfach" && !r.ImBau);
        double kostenVorher = w.Betriebskosten.Raumkosten(einfach), rufVorher = w.Bewertung.RufWirksam;
        w.Profil.Laden(new Profilstand("herberge", 1, 0, Array.Empty<Profiltag>()));
        Assert.True(w.Betriebskosten.Raumkosten(einfach) < kostenVorher * 0.95);
        w.Profil.Laden(new Profilstand("gasthaus", 3, 0, Array.Empty<Profiltag>()));
        Assert.Equal(rufVorher + 0.3, w.Bewertung.RufWirksam, 6);

        // Forschung im passenden Thema (Gasthaus: Wohnkomfort) +20 % bei Gold.
        Assert.True(w.Forschung.Einreihen("wohnkomfort1", out var grund), grund);
        w.Forschung.Forschen(1, new List<Meldung>());
        Assert.Equal(1.2, w.Forschung.PunkteVon("wohnkomfort1"), 6);

        // Busse und Nachteil: über viele Tage mehr Busgäste, weniger Gäste der anderen Klasse.
        var anreise = new Anreise(Gaesteregeln.Standard());
        int Bus(double faktor) => Enumerable.Range(1, 300).Sum(t => anreise.Plan(5, t, Jahreszeit.Sommer, 3, 1, 0, busFaktor: faktor).Count(a => a.Art == Anreiseart.Bus));
        int ohne = Bus(1), mit = Bus(1.35);
        Assert.InRange(mit / (double)ohne, 1.25, 1.45);
        int Standard(Func<string, double>? f) => Enumerable.Range(1, 2000).Sum(t => anreise.Plan(5, t, Jahreszeit.Sommer, 3, 1, 0, klassenfaktor: f).Count(a => a.KlasseId == "standard"));
        double verhaeltnis = Standard(k => k == "standard" ? 0.95 : 1) / (double)Standard(null);
        Assert.InRange(verhaeltnis, 0.92, 0.98);
    }

    [Fact]
    public void Prueffall131_Speichern_und_Laden_behalten_Profil_Stufe_und_Schonfrist()
    {
        var w = Motel();
        var m = new List<Meldung>();
        for (int t = 1; t <= 7; t++) w.Profil.Tagesabschluss(t, Nacht(8, 2), m);
        w.Profil.Tagesabschluss(8, Nacht(0, 30), m);
        Assert.Equal(("herberge", 1, 3), (w.Profil.Profil?.Id, w.Profil.Stufe, w.Profil.Schonfrist));

        var neu = Motel();
        Spielstand.Laden(neu, Spielstand.Speichern(w));
        Assert.Equal(("herberge", 1, 3), (neu.Profil.Profil?.Id, neu.Profil.Stufe, neu.Profil.Schonfrist));
        Assert.Equal(7, neu.Profil.Tage.Count);
        Assert.Equal(w.Profil.Anteil("rucksack"), neu.Profil.Anteil("rucksack"), 9);

        neu.NeuesMotel(4); // neues Spiel: Profil weg
        Assert.Null(neu.Profil.Profil);
        Assert.Empty(neu.Profil.Tage);
    }

    [Fact]
    public void Hinweis_bis_zur_naechsten_Stufe()
    {
        var p = Waechter();
        int tag = 1;
        Tage(p, ref tag, 3, 7, 3);
        Assert.Contains("Noch 4 Tage", p.BisZurNaechstenStufe());
        Tage(p, ref tag, 4, 7, 3);
        Assert.Equal("Noch 10 % und 2 Zimmer bis Silber", p.BisZurNaechstenStufe());
    }
}
