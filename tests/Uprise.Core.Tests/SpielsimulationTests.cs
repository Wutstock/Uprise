using Uprise.Core.Geld;
using Uprise.Core.Welt;

namespace Uprise.Core.Tests;

/// <summary>Bauplan 0.4, Pruefung 46 (Ziel Z4): ein „ordentlicher Spieler“ mit fester Bauliste ueber das erste Jahr (28 Tage).
/// Dazu der zweite Bautrupp und eigene Preise (Teil H).</summary>
public class SpielsimulationTests
{
    /// <summary>Motel für die Jahrestests. Ohne Wetter, außer der Test prüft es (Prüffall 105, Paket Wetter Teil H).</summary>
    /// <param name="belohnungen">Meilenstein-Prämien (R41-1); die alten Jahrestests laufen ohne, wie ohne Wetter (Prüffall 160 mit).</param>
    internal static Spielwelt Motel(int startzahl, bool wetter = false, bool belohnungen = false)
    {
        var w = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        w.NeuesMotel(startzahl);
        w.WetterAn = wetter;
        w.BelohnungenAn = belohnungen;
        w.Zeit.SetzeTempo(1);
        return w;
    }

    /// <summary>Ein Bauteil ist überlastet (Statik-Warnung mit Restzeit), darauf reagiert ein Spieler bei Schnee mit Räumen.</summary>
    private static bool DachVoll(Spielwelt w) => w.Bauwerk.Statik.Teile.Values.Any(t => t.Auslastung >= w.Bauwerk.Regeln.WarnungAb);

    internal static void BisMitternacht(Spielwelt w) =>
        w.Zeit.Voranschreiten((Kalender.MinutenJeTag - w.Bauwerk.Spielminuten % Kalender.MinutenJeTag) / 60 + 0.01);

    /// <summary>Erdgeschoss rechts voll, dann Treppe und Obergeschoss. Gebaut wird, solange danach 300 € uebrig bleiben.</summary>
    private static readonly (string Art, int Von, int Bis, int Stock)[] Bauliste =
    {
        ("zimmer_einfach", 15, 18, 0), ("zimmer_einfach", 18, 21, 0), ("gemeinschaftsbad", 21, 24, 0),
        ("zimmer_einfach", 24, 27, 0), ("zimmer_einfach", 27, 30, 0),
        ("treppe", 13, 15, 1), ("zimmer_einfach", 1, 4, 1), ("zimmer_einfach", 4, 7, 1), ("zimmer_einfach", 7, 10, 1),
        ("gemeinschaftsbad", 10, 13, 1), ("zimmer_einfach", 15, 18, 1), ("zimmer_einfach", 18, 21, 1), ("zimmer_einfach", 21, 24, 1),
    };

    private static Spielwelt Erstes_Jahr(int startzahl)
    {
        var w = Motel(startzahl).OhneVersorgungspflicht(); // Ziel aus 0.4; mit Leitungen: Fall 60
        ErstesJahrSpielen(w, (_, _) => { }, dritteKraft: false); // V4 (Norman 09.12.2026): ordentlicher Spieler ohne dritte Kraft
        return w;
    }

    /// <summary>Spielt das erste Jahr mit der Bauliste und liefert die Messwerte je Tag (auch fuer <see cref="BalanceMessung"/>).</summary>
    /// <param name="vorTag">Stufe 0.5 (Fall 60): was der Spieler morgens vor dem Bauen erledigt (Leitungen, Oefen).</param>
    internal static List<Messtag> ErstesJahrSpielen(Spielwelt w, Action<int, Spielwelt> nachTag, bool dritteKraft = true,
        Action<int, Spielwelt>? vorTag = null, Func<string, bool>? bauenErlaubt = null,
        IReadOnlyList<(string Art, int Von, int Bis, int Stock)>? bauliste = null, int tageAnzahl = 28)
    {
        bauliste ??= Balance08Tests.Bauliste08(mitImbiss: false); // Bauplan 0.9 Teil G: Treppe im EG (alte Liste: S1 seit 0.7 unerreichbar)
        w.Aussenanlagen.HaltestelleBauen(out _);
        w.Instandhaltung.Reparieren(w.Raumplan.Raeume.Single(r => r.Kaputt), out _);
        vorTag?.Invoke(0, w); // Stufe 0.5: Vorbereitung vor dem ersten Tag (z. B. Elektrik 1 zuerst forschen)
        w.Forschung.Einreihen("mauerwerk", out _);
        if (dritteKraft)
        {
            var b = w.Personal.Bewerber.FirstOrDefault(x => x.Rolle == "rezeption") ?? w.Personal.Bewerber.First(x => x.Rolle != "forscher");
            w.Personal.Einstellen(b.Id, out _);
        }
        int naechster = 0;
        var tage = new List<Messtag>();
        var teamVorher = w.Personal.Team.Select(m => m.Rolle).ToList();
        for (int tag = 1; tag <= tageAnzahl; tag++) // 28 Tage = 1 Spieljahr (Bauplan 0.9 Teil G: auch 2 Jahre)
        {
            // Hat eine Kraft gekündigt (Überlastung), stellt der Spieler morgens einen Bewerber derselben Rolle ein (Paket Spezialisierung:
            // mit mehr Gästen kam das auf Karte 3 vor, und ohne Rezeption kam danach niemand mehr ins Haus).
            foreach (var rolle in teamVorher.Distinct().ToList())
                for (int fehlt = teamVorher.Count(r => r == rolle) - w.Personal.Anzahl(rolle); fehlt > 0; fehlt--)
                    if (w.Personal.Bewerber.FirstOrDefault(x => x.Rolle == rolle) is { } ersatz) w.Personal.Einstellen(ersatz.Id, out _);
            vorTag?.Invoke(tag, w);
            teamVorher = w.Personal.Team.Select(m => m.Rolle).ToList();
            while (naechster < bauliste.Count)
            {
                var (art, von, bis, stock) = bauliste[naechster];
                var angebot = w.Raumbau.Anbieten(art, von, bis, stock);
                // Mit Meilenstein-Prämien (R41-1) ist Geld manchmal früher da als die Forschung: dann wartet der Testspieler.
                if (!angebot.Moeglich && angebot.Grund?.Contains("Forschung") == true) break;
                Assert.True(angebot.Moeglich, angebot.Grund);
                if (w.Kasse.Kontostand - angebot.GesamtEuro < 300 || bauenErlaubt?.Invoke(art) == false) break;
                Assert.NotNull(w.Raumbau.Bauen(angebot, out _));
                naechster++;
            }
            int ankuenfte = w.Gaeste.Ankuenfte.Count;
            string jahreszeit = w.Kalender.Jahreszeit.ToString();
            // Kurz vor Mitternacht ablesen, wer weitergezogen ist (wird um Mitternacht geleert).
            // Paket Wetter (Norman R33): Der Spieler folgt dem Hinweis „Viel Schnee“ oder der Statik-Warnung und räumt die Dächer (stündlich geprüft).
            while (Kalender.MinutenJeTag - 2 - w.Bauwerk.Spielminuten % Kalender.MinutenJeTag > 1e-6)
            {
                w.Zeit.Voranschreiten(Math.Min(1, (Kalender.MinutenJeTag - 2 - w.Bauwerk.Spielminuten % Kalender.MinutenJeTag) / 60));
                if (w.Schnee.HoeheCm >= w.Schnee.Regeln.WarnCm || w.Schnee.HoeheCm >= 5 && DachVoll(w))
                    w.Schnee.Raeumen(w.Kasse, out _);
            }
            var gruende = w.Gaeste.Weitergezogen.ToDictionary(x => x.Key, x => x.Value);
            BisMitternacht(w);
            var belegt = w.Gaeste.Belegung.LastOrDefault();
            tage.Add(new Messtag(tag, jahreszeit, w.Kasse.Kontostand, w.Kasse.Tagesbilanz(tag),
                w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau), belegt?.Belegt ?? 0, ankuenfte, gruende, w.Bewertung.Ruf));
            nachTag(tag, w);
        }
        return tage;
    }

    [Fact]
    public void Pruefung_46_Ordentlicher_Spieler_hat_nach_einem_Jahr_8_bis_12_Zimmer_Mauerwerk_und_ist_im_Plus()
    {
        var welten = Enumerable.Range(1, 6).Select(Erstes_Jahr).ToList();
        foreach (var w in welten)
        {
            Assert.InRange(w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer") && !r.ImBau), 8, 12);
            Assert.True(w.Forschung.Erforscht("mauerwerk"));
            Assert.False(w.Pleite.Pleite);
        }
        // Mit V1–V4 (Balance 0.4, Norman 09.12.2026) rund 12 Zimmer und im Mittel gut 400 € im Plus.
        Assert.True(welten.Average(w => w.Kasse.Kontostand) > 0);
    }

    [Fact]
    public void Zweiter_Bautrupp_baut_gleichzeitig_an_anderer_Stelle_und_kostet_40_Euro()
    {
        var eins = Motel(3);
        var zwei = Motel(3);
        zwei.Baufirma.TruppsSetzen(2);
        foreach (var w in new[] { eins, zwei })
        {
            w.Kasse.Buchen(Buchungsgruppe.Betrieb, "Polster", 5000);
            w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0), out _);
            w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 22, 25, 0), out _);
        }
        Assert.Single(eins.Baufirma.InArbeit);
        Assert.Equal(2, zwei.Baufirma.InArbeit.Count);
        Assert.Equal(40, zwei.Betriebskosten.Tageskosten() - eins.Betriebskosten.Tageskosten(), 6);
        double dauer = eins.Baufirma.Auftraege.Sum(a => a.GesamtStunden);
        zwei.Zeit.Voranschreiten(dauer * 0.6);
        Assert.Empty(zwei.Baufirma.Auftraege);
        Assert.NotEmpty(eins.Baufirma.Auftraege);
    }

    [Fact]
    public void Zweiter_Bautrupp_wartet_wenn_der_Auftrag_an_den_vorigen_grenzt()
    {
        var w = Motel(3);
        w.Kasse.Buchen(Buchungsgruppe.Betrieb, "Polster", 5000);
        w.Baufirma.TruppsSetzen(2);
        w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 15, 18, 0), out _);
        w.Raumbau.Bauen(w.Raumbau.Anbieten("zimmer_einfach", 18, 21, 0), out _);
        Assert.Single(w.Baufirma.InArbeit);
    }

    [Fact]
    public void Eigene_Preise_erst_nach_Buchhaltung_in_5_Euro_Schritten_und_mit_Grenzen()
    {
        var w = Motel(3);
        Assert.False(w.PreisSetzen("zimmer_einfach", 45, out var grund));
        Assert.Contains("Buchhaltung", grund);
        w.Forschung.Setzen(new[] { "buchhaltung1" }, Array.Empty<KeyValuePair<string, double>>(),
            Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
        Assert.True(w.PreisSetzen("zimmer_einfach", 43, out _));
        var zimmer = w.Raumplan.Raeume.First(r => r.ArtId == "zimmer_einfach");
        Assert.Equal(45, w.Gaeste.Markt.Preis(zimmer, false));
        w.PreisSetzen("zimmer_einfach", 500, out _);
        Assert.Equal(80, w.Gaeste.Markt.PreisVon("zimmer_einfach"));
        w.PreisSetzen("zimmer_einfach", 1, out _);
        Assert.Equal(20, w.Gaeste.Markt.PreisVon("zimmer_einfach"));
        var json = Spielstand.Speichern(w);
        var neu = new Spielwelt(new Bauwerk(Materialkatalog.Standard(), Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        Spielstand.Laden(neu, json);
        Assert.Equal(20, neu.Gaeste.Markt.PreisVon("zimmer_einfach"));
        Assert.Equal(json, Spielstand.Speichern(neu));
    }

    [Fact]
    public void Teurer_als_die_Zahlungsbereitschaft_vertreibt_die_Gaeste()
    {
        int Gaeste(double preis)
        {
            int summe = 0;
            foreach (int sz in Enumerable.Range(1, 6))
            {
                var w = Motel(sz);
                w.Aussenanlagen.HaltestelleBauen(out _);
                w.Forschung.Setzen(new[] { "buchhaltung1" }, Array.Empty<KeyValuePair<string, double>>(),
                    Array.Empty<KeyValuePair<string, double>>(), Array.Empty<string>(), 0);
                w.PreisSetzen("zimmer_einfach", preis, out _);
                for (int t = 0; t < 7; t++) BisMitternacht(w);
                summe += w.Gaeste.Belegung.Sum(b => b.Belegt);
            }
            return summe;
        }
        Assert.True(Gaeste(60) < Gaeste(35) / 2);
    }
}
