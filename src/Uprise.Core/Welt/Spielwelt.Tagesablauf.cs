using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Wissen;

namespace Uprise.Core.Welt;

/// <summary>Spielwelt: Tages- und Jahreszeitabschluss, Abrechnung, Stimmung, Schmutz, Hausmeister (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Spielwelt
{
    private void Tagesabschluss(Kalender heute, List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        Instandhaltung.Altern(1);
        Reklame.Altern(1);
        Hausmeistern();
        Reklame.Hausmeistern(Personal.Anzahl("hausmeister"));
        if (Personal.Anzahl("hausmeister") > 0) Versorgung.Hausmeistern();
        meldungen.AddRange(Versorgung.MeldungenAbholen());
        var belegtGestern = Gaeste.BelegteZimmer;
        Verschmutzen(heute, belegtGestern, meldungen);
        Betriebskosten.Nacht(heute.Tag - 1, belegtGestern.Select(Raumplan.Finde).OfType<Raum>());
        Bewertung.Tagesabschluss(heute.Tag - 1);
        Profil.Tagesabschluss(heute.Tag - 1, Gaeste.Gaeste.GroupBy(g => g.KlasseId).ToDictionary(g => g.Key, g => g.Count()), meldungen);
        Umgebung.NeuerTag(heute.Tag, belegtGestern.Count, meldungen);
        Nachbarland.NeuerTag(heute.Tag, meldungen);
        KlassenMelden(meldungen); // Neue Gästeklassen (R39-1)
        Belohnungen.NeuerTag(heute.Tag, meldungen); // R41-1: nach 3 Tagen automatisch abholen, Boosts laufen ab
        Gaeste.NeuerTag(heute, meldungen);
        var feuer = Heizung.NeuerTag(Gestern.Jahreszeit, heute.Jahreszeit, belegtGestern, Gaeste.BelegteZimmer,
            Personal.Anzahl("hausmeister"), Zufall.Fuer(Bauwerk.Boden.Startzahl, heute.Tag, -2), meldungen);
        foreach (var r in feuer) Gaeste.FeuerImZimmer(r.Id, heute.Tag);
        foreach (var r in Gasunfall.NeuerTag(Heizung.IstHeizzeit(heute.Jahreszeit), Zufall.Fuer(Bauwerk.Boden.Startzahl, heute.Tag, -5), meldungen))
            Gaeste.FeuerImZimmer(r.Id, heute.Tag);
        if (Raumplan.Raeume.Any(r => r.Heizkoerper == Heizkoerper.Strom)) Versorgung.Auffrischen(); // Strombedarf wechselt mit der Heizzeit
        Forschung.Tagesabschluss(0, Bauwerk.Bauteile.GroupBy(b => b.MaterialId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.LaengeMeter)), meldungen, Forschungsrate);
        StimmungFolgen(meldungen);
        Kasse.Verdichten(heute.Tag - 1);
        Pleite.Tagesabschluss(meldungen);
    }

    /// <summary>R28-2: Was im Gebäude steckt, zum Baupreis (Tragwerk, Räume mit Ausbau und Fenstern, fertige Leitungen).</summary>
    public IReadOnlyList<(string Name, double Euro)> Anlagewerte() => new[]
    {
        (Texte.Sprache.T("Tragwerk"), Bauwerk.Bauteile.Sum(b => Bauwerk.Katalog.Berechne(b).PreisEuro)),
        (Texte.Sprache.T("Räume"), Raumplan.Raeume.Where(r => !r.ImBau && !r.Kaputt).Sum(r => Raumplan.Kosten(r))),
        (Texte.Sprache.T("Leitungen"), Leitungen.Alle.Where(l => l.Fertig).Sum(Leitungen.Preis)),
    };

    /// <summary>R28-2: Kontenblatt für den Reiter „Konten“ (Zeitraum von Tag bis Tag).</summary>
    public Kontenblatt Konten(int vonTag, int bisTag) => Kontenblatt.Erstellen(Kasse, Kredit.Schuld, Anlagewerte(), vonTag, bisTag);

    /// <summary>R28-1: Zwischenabrechnung (alle 4 Stunden): Anteil der Tageskosten, Zimmer anteilig, fertige Essen.</summary>
    private void Abrechnen(int tag, double bisMinute, double anteil)
    {
        if (Art != Spielart.Motel) return;
        Betriebskosten.Anteil(tag, bisMinute / Kalender.MinutenJeTag - anteil, bisMinute / Kalender.MinutenJeTag);
        Gaeste.Zwischenabrechnung(tag, bisMinute, anteil);
    }

    /// <summary>Stufe 0.6, Teil E: Überlastungstage zählen; Warnung nach 4 Tagen, Kündigung nach 7.</summary>
    private void StimmungFolgen(List<Meldung> meldungen)
    {
        foreach (var (k, folge) in Stimmungsfolgen.Tagesabschluss(Personal.Team.Select(m => (m, Stimmung(m))).ToList()))
        {
            string rolle = Personal.Regeln.Rolle(k.Rolle).Name;
            if (folge == Stimmungsfolge.Kuendigung)
            {
                Personal.Entlassen(k.Id);
                meldungen.Add(new Meldung(Meldungsart.Warnung, Texte.Sprache.T("{0} ({1}) hat gekündigt: {2} Tage am Stück überlastet.", k.Name, rolle,
                    Stimmungsfolgen.Regeln.KuendigungAbTag)));
            }
            else meldungen.Add(new Meldung(Meldungsart.Hinweis, Texte.Sprache.T("{0} ({1}) ist seit {2} Tagen überlastet und denkt an Kündigung.", k.Name, rolle,
                Stimmungsfolgen.Regeln.WarnungAbTag)));
        }
    }

    /// <summary>Stufe 0.6, Teile A–C: Räume verschmutzen, eigene Kräfte putzen, die Firma (falls gebucht) den Rest; der Müll
    /// kommt in die Sammelstelle, die Müllabfuhr holt ihn an ihrem Tag.</summary>
    private void Verschmutzen(Kalender heute, IReadOnlySet<int> belegtGestern, List<Meldung> meldungen)
    {
        var bad = Gaeste.Markt.BadZuteilung();
        var offene = Gaeste.Imbisse.Offene();
        var schmutzig = Sauberkeit.Verschmutzen(belegtGestern, r => Uprise.Core.Gaeste.Imbissreichweite.IstEssen(r.ArtId)
            ? belegtGestern.Count(id => Raumplan.Finde(id) is { } z && Gaeste.Imbisse.Fuer(z, offene)?.Id == r.Id)
            : bad.Count(z => z.Value == r.Id && belegtGestern.Contains(z.Key)));
        var geputzt = Reinigung.Putzen(Personal.Team).Concat(Sauberkeit.FirmaPutzt()).Distinct().ToList();
        Muell.Tragen(geputzt, Sauberkeit);
        if (Muell.Abfuhr(heute.Tag) is double abfuhr)
            Kasse.Buchen(Buchungsgruppe.Dienstleister, Texte.Sprache.T("Müllabfuhr"), -abfuhr * Schwierigkeit.Kosten, null, heute.Tag - 1);
        foreach (var r in schmutzig.Where(r => Sauberkeit.Stufe(r.Id) == Betrieb.Sauberkeitsstufe.Schmutzig))
            meldungen.Add(new Meldung(Meldungsart.Hinweis, Texte.Sprache.T("{0} ist schmutzig – die Gäste beschweren sich.", Raumplan.Katalog[r.ArtId].Name),
                (r.VonM + r.BisM) / 2.0, r.BodenM(Raumplan.Katalog.RaumhoeheM) + 1));
    }

    /// <summary>Jeder Hausmeister bessert den schlechtesten Raum um 2 % am Tag aus (× Qualitaet; Zahlenpaket 10).
    /// Kaputte Raeume repariert er nicht, die braucht die Baufirma.</summary>
    private void Hausmeistern()
    {
        foreach (var h in Personal.Team.Where(m => m.Rolle == "hausmeister"))
        {
            var raum = Raumplan.Raeume.Where(r => !r.Kaputt && !r.ImBau && r.Zustand < 1).MinBy(r => r.Zustand);
            if (raum is null) return;
            Raumplan.Aendern(raum with { Zustand = Math.Min(1, raum.Zustand + Personal.Regeln.HausmeisterJeTag * Personal.Regeln.Qualitaet(h)
                * Stimmungsfolgen.Faktor(Stimmung(h))) });
        }
    }

    private void Jahreszeitabschluss(Kalender neu, List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        Kredit.ZinsenBuchen(neu.Tag - 1);
        Berichte.Jahreszeitabschluss(neu);
        Personal.NeueBewerber(neu);
    }
}
