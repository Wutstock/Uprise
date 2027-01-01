using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Wissen;

namespace Uprise.Core.Welt;

/// <summary>
/// Haelt ein Spiel zusammen (Bauplan 0.4, Teil B): welche <see cref="Spielart"/>, das Bauwerk mit Grundstueck,
/// die Uhr mit allen Spielsystemen und den Kalender. Das Bauwerk bleibt dasselbe Objekt; ein neues Spiel
/// oder Laden setzt es neu auf, damit Ansicht und Werkzeuge verbunden bleiben.
/// </summary>
public sealed partial class Spielwelt
{
    private readonly Startwerte _start;

    /// <param name="kosten">Laufende Kosten; ohne Angabe aus <c>Daten/kosten.json</c>.</param>
    /// <param name="gaeste">Gaeste-Zahlen; ohne Angabe aus <c>Daten/gaeste.json</c>.</param>
    /// <param name="personal">Personal-Zahlen; ohne Angabe aus <c>Daten/personal.json</c>.</param>
    /// <param name="forschung">Forschungen; ohne Angabe aus <c>Daten/forschung.json</c>.</param>
    public Spielwelt(Bauwerk bauwerk, Startwerte start, Raumkatalog raumarten, Kostensaetze? kosten = null, Gaesteregeln? gaeste = null,
        Personalregeln? personal = null, Forschungsregeln? forschung = null)
    {
        Bauwerk = bauwerk;
        _start = start;
        kosten ??= Kostensaetze.Standard();
        gaeste ??= Gaesteregeln.Standard();
        Kasse = new Kasse(() => Kalender.Tag);
        Kredit = new Kredit(Kasse, kosten, () => Ruf);
        Pleite = new Pleitewaechter(Kasse);
        Berichte = new Berichtswesen(Kasse, Kredit);
        Raumplan = new Raumplan(bauwerk, raumarten);
        Personal = new Personalabteilung(personal ?? Personalregeln.Standard(), () => Bauwerk.Boden.Startzahl);
        Forschung = new Forschungsabteilung(forschung ?? Forschungsregeln.Standard(), Kasse);
        Betriebskosten = new Betriebskosten(Kasse, bauwerk, Raumplan, kosten) { Personal = Personal.Team };
        Betriebskosten.Wartungsrabatt = () => Personal.Anzahl("hausmeister") > 0 ? Personal.Regeln.HausmeisterWartungsrabatt : 0;
        Aussenanlagen = new Aussenanlagen(Kasse, gaeste);
        Betriebskosten.Aussen = Aussenanlagen;
        Bewertung = new Bewertungssystem(gaeste);
        Gaeste = new Gaestesystem(gaeste, Raumplan, Kasse, Aussenanlagen, Bewertung, () => Bauwerk.Spielminuten,
            () => Bauwerk.Boden.Startzahl, () => Personal.Team);
        Forschung.Abgeschlossen += id => { if (id == "haltestelle2") Aussenanlagen.Stufe2Erlaubt = true; };
        Berichte.Gaeste = Gaeste;
        Verlauf = new Verlauf(bauwerk);
        var leitungsregeln = Leitungsregeln.Standard();
        Raumplan.ZwischendeckeKgM2 = leitungsregeln.ZwischendeckeKgM2;
        Leitungen = new Leitungsplan(leitungsregeln, new Leitungsplatz(bauwerk, Raumplan, leitungsregeln))
        {
            Erforscht = id => Art != Spielart.Motel || Forschung.Erforscht(id),
        };
        bauwerk.Geaendert += () => Leitungen.Aufraeumen();
        Raumplan.Geaendert += () => Leitungen.Aufraeumen();
        Baufirma = new Baufirma(bauwerk, Raumplan, Verlauf, Kasse, Leitungen);
        Leitungen.Platz.Geplant = () => Baufirma.GeplanteTeile; // T-162: Leitungen schon in Baustellen planen
        var versorgungsregeln = Versorgungsregeln.Standard();
        Versorgung = new Versorgungssystem(versorgungsregeln, Leitungen, Raumplan, new Hausanschluss(versorgungsregeln));
        // Mini-Techs (R17-1, Norman 12.12.2026): kleine Faktoren aus der Forschung.
        Versorgung.Haus.Faktor = m => Forschung.Faktor(m == Uprise.Core.Versorgung.Medium.Strom ? "strom" : "wasser");
        Forschung.Abgeschlossen += _ => Versorgung.Haus.Auffrischen();
        Gaeste.Forschungsfaktor = Forschung.Faktor;
        Baufirma.Tempo = () => Forschung.Faktor("bau");
        // Blindgänger (Fundliste Nr. 10, Norman 22.12.2026): Solange der Räumdienst arbeitet, ruht nur die Baustelle im Keller.
        Baufirma.Ruht = a => Funde!.BaustelleRuht && Baufirma.ImKeller(a);
        // Bauplan 0.8 (Norman R19/R20): Einbauten im Technikraum, aufgerüstete Zimmerteile.
        Einbauten = new Einbauplan(Einbauregeln.Standard(), Raumplan) { Erforscht = id => Art != Spielart.Motel || Forschung.Erforscht(id), ForschungName = id => Forschung.Regeln.Finde(id)?.Name ?? id };
        Versorgung.Erzeugung = (r, m) => Einbauten.Leistung(r, m) + (r.Benutzbar ? versorgungsregeln.Einspeisung(r.ArtId, m) : 0);
        Versorgung.Erzeugerkosten = (r, m) => Einbauten.Kosten(r, m) + versorgungsregeln.Einspeisekosten(r.ArtId, m);
        Versorgung.ForschungName = Versorgung.Haus.ForschungName = id => Forschung.Regeln.Finde(id)?.Name ?? id;
        Einbauten.Geaendert += Versorgung.Auffrischen;
        Technik = new Technikleitungen(Raumplan, Leitungen, Einbauten.Leistung);
        Einbauten.Geaendert += () => Technik.Legen();
        Raumplan.Geaendert += () => Technik.Legen();
        Raumplan.Geaendert += Versorgung.Auffrischen;
        // Bauplan 0.9 Teil A/B: Aufzug fährt nur mit Strom; Raumarten wie Aufzug und Restaurant brauchen ihre Forschung.
        Raumplan.AufzugFaehrt = r => Art != Spielart.Motel || Versorgung.HatStrom(r);
        Versorgung.Geaendert += Raumplan.WegeNeu;
        Raumplan.Erforscht = id => Art != Spielart.Motel || Forschung.Erforscht(id);
        Raumplan.ForschungName = id => Forschung.Regeln.Finde(id)?.Name ?? id;
        Bauformen = new Bauformbonus(Bauformregeln.Standard(), Raumplan);
        Gaeste.Markt.Aufpreis = r => Einbauten.Zimmerplus(r.Id).Preis + Heizung!.Zimmerplus(r).Preis + Gaeste.Regeln.Aussicht.Euro(r) // 0.9 Teil D: Aussicht
            + Bauformen.Euro(r); // Eckzimmer, Terrasse (Norman R46/R47-1)
        Betriebskosten.Versorgung = Versorgung;
        Gaeste.OhneStromFaktor = versorgungsregeln.RezeptionOhneStrom;
        Heizung = new Heizung(Heizregeln.Standard(), Raumplan);
        // Paket Heizarten (Norman 26.12.2026): Kessel im Technikraum, Heizkörper am Rohr oder elektrisch.
        Einbauten.Laeuft = id => Heizung.Regeln.Kessel.FirstOrDefault(k => k.Id == id)?.BrauchtRaum is not { } raum
            || Raumplan.Raeume.Any(r => r.ArtId == raum && r.Benutzbar);
        Versorgung.Waermebedarf = Heizung.WaermebedarfKw;
        Heizung.HeizkoerperWarm = r => r.Heizkoerper == Heizkoerper.Strom ? Versorgung.HatStrom(r) : Versorgung.HatWaerme(r);
        Heizung.Kesselkosten = () => Versorgung.Erzeugerraeume(Uprise.Core.Versorgung.Medium.Waerme)
            .Select(r => (r, Einbauten.Kosten(r, Uprise.Core.Versorgung.Medium.Waerme)));
        Heizung.BrennstoffJeZimmer = () => BrennstoffMischpreis();
        Gasunfall = new Gasunfall(Heizung.Regeln.Gas, Raumplan, r => Einbauten.Stufe(r.Id, Heizung.Regeln.Gas.Kessel) > 0);
        Gaeste.Versorgt = r => Art != Spielart.Motel || Versorgung.Erfuellt(r) && Heizung.Warm(r, Kalender.Jahreszeit);
        Raumplan.OfenpreisFuer = art => Heizung.BrauchtWaerme(art) ? Heizung.Regeln.EinbauEuro : 0;
        Auskunft = new Versorgungsauskunft(Versorgung, Heizung, Leitungen, Raumplan);
        Betriebskosten.Heizung = (belegt, f) => Heizung.Posten(Gestern.Jahreszeit, belegt.Select(r => r.Id).ToHashSet(), f);
        Betriebskosten.Bautrupps = () => Baufirma.Trupps;
        Sauberkeit = new Betrieb.Sauberkeit(Betrieb.Sauberkeitsregeln.Standard(), Raumplan);
        Raumplan.Geaendert += () => Sauberkeit.Aufraeumen();
        Laerm = new Komfort.Laermkarte(Komfort.Laermregeln.Standard(), bauwerk, Raumplan,
            () => Gaeste.Gaeste.Where(g => g.KlasseId == "rucksack").Select(g => g.ZimmerId).ToHashSet());
        Gaeste.Ruhe = r => Art != Spielart.Motel ? null : Laerm.Tag(r).Ruhe;
        Waerme = new Komfort.Waermekarte(Komfort.Waermeregeln.Standard(), bauwerk, Raumplan, r => Heizung.BrauchtWaerme(r.ArtId),
            r => r.Benutzbar && (Heizung.Brennend(Kalender.Jahreszeit, Gaeste.BelegteZimmer).Any(b => b.Id == r.Id) && !Heizung.Kalt.Contains(r.Id)
                || Heizung.MitHeizkoerper(Kalender.Jahreszeit, Gaeste.BelegteZimmer).Any(b => b.Id == r.Id)),
            r => r.Benutzbar && (r.Heizkoerper != Heizkoerper.Keiner ? Heizung.HeizkoerperWarm(r) : r.Ofen && !Heizung.Kalt.Contains(r.Id)));
        Raumklima = new Komfort.Raumklima(Komfort.Raumklimaregeln.Standard(), Raumplan);
        Heizung.Holzfaktor = r => Art != Spielart.Motel ? 1 : Waerme.Holzfaktor(r);
        Stimmungsfolgen = new Stimmungsfolgen(Personal.Regeln.Folgen);
        Gaeste.Arbeitsfaktor = rolle => Personal.Team.FirstOrDefault(m => m.Rolle == rolle) is { } k ? Stimmungsfolgen.Faktor(Stimmung(k)) : 1;
        Muell = new Betrieb.Muellsammelstelle(Betrieb.Muellregeln.Standard(), Raumplan);
        Gaeste.Zufriedenheitsabzug = r => Art != Spielart.Motel ? 0 : Muell.Gestankabzug(r, Kalender.Jahreszeit);
        Reinigung = new Betrieb.Reinigungsplan(Sauberkeit, Raumplan, Personal.Regeln) { Arbeitsfaktor = () => Gaeste.Arbeitsfaktor(Betrieb.Reinigungsplan.Rolle) };
        Betriebskosten.Reinigungsfirma = id => Sauberkeit.FirmaGebucht && !Reinigung.HeuteGeputzt.Contains(id);
        Personal.Erforscht = id => Art != Spielart.Motel || Forschung.Erforscht(id);
        Personal.Zimmerzahl = () => Raumplan.Raeume.Count(r => !r.ImBau && Raumplan.Katalog[r.ArtId].IstZimmer);
        Forschung.Abgeschlossen += id =>
        {
            foreach (var r in Personal.Regeln.Rollen.Where(r => r.Forschung == id)) Personal.BewerberDazu(r.Id, Kalender);
        };
        Gaeste.Gesundheit = r => Art != Spielart.Motel ? null
            : Raumklima.Gesundheit(r, SchmutzFuerGast(r), Muell.Stinkt(r, Kalender.Jahreszeit));
        Gaeste.Komfortabzug = r => (Art != Spielart.Motel ? 0 : Waerme.Komfortabzug(r, Kalender.Jahreszeit) - Raumklima.Fensterbonus(r) + SchmutzFuerGast(r))
            - Einbauten.Zimmerplus(r.Id).Komfort // aufgerüstete Zimmerteile (0.8 Teil C)
            - Heizung.Zimmerplus(r).Komfort // Heizkörper statt Holzofen
            - Gaeste.Regeln.Aussicht.Komfort(r) // Aussicht (0.9 Teil D)
            - Bauformen.Komfort(r) // Eckzimmer, Terrasse
            - (Parkservice ? Gaeste.Regeln.Tiefgarage.ParkserviceKomfort : 0) // Welt und Untergrund Teil E
            - (Art == Spielart.Motel && Skylobby is not null ? Skylobby.Komfort(r) : 0); // Skylobby (Norman R32)
        Raumbau = new Raumbau(bauwerk, Raumplan, Baufirma, Bauformen.Regeln) { Einbauplan = Einbauten };
        Zeit = new Zeitlauf(bauwerk);
        Kalendersystem = new Kalendersystem(bauwerk);
        Instandhaltung = new Instandhaltung(bauwerk, Raumplan, Kasse);
        Kalendersystem.Tagesabschluss += Tagesabschluss;
        Kalendersystem.Jahreszeitabschluss += Jahreszeitabschluss;
        // R28-1: vor dem Kalender, damit um 0:00 der letzte Abschnitt noch zum alten Tag zählt.
        Zeit.Anmelden(new Abrechnungstakt(bauwerk, Betriebskosten.Saetze.AbrechnungAlleStunden, Abrechnen));
        Zeit.Anmelden(Kalendersystem);
        Zeit.Anmelden(Baufirma);
        Zeit.Anmelden(Gaeste);
        Meilensteine = new Meilensteine(Welt.Meilensteine.Standard(), Messwerte, () => Bauwerk.Spielminuten);
        Zeit.Anmelden(Meilensteine);
        // Belohnungen der Meilensteine (R41-1): Prämie als Finanzierung (zählt nicht als Tagesgewinn), FP als Gutschrift.
        Belohnungen = new Belohnungen((text, betrag) => Kasse.Buchen(Buchungsgruppe.Finanzierung, text, betrag), fp => Forschung.Gutschrift += fp);
        Meilensteine.Neu += (m, tag) => { if (Art == Spielart.Motel && BelohnungenAn) Belohnungen.Bereitlegen(m, tag); };
        Bauwerk.Eingestuerzt += () => LetzterEinsturzTag = Kalender.Tag;
        Zeit.Anmelden(new Forschungstakt(Forschung, () => Art == Spielart.Motel ? Forschungsrate : 0));
        // Teil G: Keller im Grundwasser brauchen Pumpenstrom, sonst laufen sie voll.
        // Paket Fassade (R38): Leuchtschilder brauchen Strom über den Raum, an dem sie hängen.
        Reklame = new Reklame(Reklameregeln.Standard(), Raumplan, Kasse) { Erforscht = id => Forschung.Erforscht(id) };
        Versorgung.Zusatzstrom = r => (!r.ImBau && Raumplan.ImGrundwasser(r) ? Raumplan.Katalog.Keller.PumpeKw : 0) + (r.ImBau ? 0 : Reklame.Strom(r))
            + (r.ImBau ? 0 : Einbauten.Von(r.Id).Sum(e => Einbauten.Regeln[e.ArtId].VerbrauchKw)) // Router (R39-2)
            + (Art == Spielart.Motel ? Heizung.StrombedarfKw(r, Kalender.Jahreszeit) : 0); // Elektroheizkörper
        var umgebung = Uprise.Core.Umgebung.Umgebungsregeln.Standard();
        Umgebung = new Uprise.Core.Umgebung.Erkundung(umgebung, Kasse, () => Bauwerk.Boden.Startzahl);
        Ortsanbindung = new Uprise.Core.Umgebung.Ortsanbindung(umgebung.Anbindung, Kasse, Umgebung);
        Nachbarland = new Uprise.Core.Umgebung.Nachbarland(umgebung.Nachbarland, new Boden.Bodenerzeuger(Boden.Bodenregeln.Standard()), Kasse,
            bauwerk.Grundstueck, () => Bewertung.HalbeSterne);
        Reklame.HatStrom = r => Versorgung.HatStrom(r);
        Reklame.GrundstueckBreiteM = () => Bauwerk.Grundstueck.BreiteMeter;
        Reklame.Geaendert += Versorgung.Auffrischen;
        Raumplan.Schildgrund = Reklame.ImWeg;
        Gaeste.Reklamegaeste = () => Art != Spielart.Motel ? 0 : Reklame.Gaeste
            + Nachbarland.Gaeste(Raumplan.Raeume.Where(r => Raumplan.Katalog[r.ArtId].IstZimmer)); // breites Haus fällt auf
        // Neue Gästeklassen (R39-1) und Internet (R39-2), Bauplan Gästeklassen.
        Klassen = new Klassenfreischaltung(Gaeste.Regeln, Raumplan);
        Gaeste.Ortsgaeste = z => Art != Spielart.Motel ? Array.Empty<Ortsgaeste>()
            : Ortsanbindung.Gaeste(z).Where(o => KlasseKommt(o.KlasseId)).ToList();
        Gaeste.FreieKlassen = () => Art == Spielart.Motel ? Klassen.FreieKlassen(Bewertung.RufWirksam) : Array.Empty<Gaesteklasse>();
        Gaeste.Internet = r => Art != Spielart.Motel ? null : InternetDa ? 100 : 0;
        Zeit.Anmelden(new Versorgung.Grundwasser(Raumplan, Versorgung));
        // Teil D: Funde beim Graben, ausstellen (Ruf, Freizeit) oder verkaufen.
        Funde = new Fundbuero(Fundregeln.Standard(), Raumplan, bauwerk, Kasse) { Aktiv = () => Art == Spielart.Motel };
        Wetter = new Wetter.Wetterdienst(Uprise.Core.Wetter.Wetterregeln.Standard(), () => Bauwerk.Boden.Startzahl);
        Schnee = new Wetter.Schneedecke(Wetter, Uprise.Core.Wetter.Schneeregeln.Standard(), bauwerk, () => WetterWirkt);
        Zeit.Anmelden(Schnee);
        // Paket Hochbau mit Stahl (Norman R45-1): Wind am hohen Turm, Baukran.
        Wind = new Wetter.Windlage(Wetter, bauwerk, () => WetterWirkt, () => Forschung.Erforscht(HochbauForschung));
        Zeit.Anmelden(Wind);
        Kran = new Baukran(Kranregeln.Standard(), Kasse, id => Art != Spielart.Motel || Forschung.Erforscht(id));
        Baufirma.Bauzeit.Kran = Kran;
        Betriebskosten.Kran = Kran;
        // Paket Wetter, Teil E (Norman R33): Wetter wirkt auf Anreise, Baustellen und Heizung.
        Gaeste.Wetterfaktor = tag => (WetterWirkt ? Wetter.AnreiseFaktor(tag) : 1) * Belohnungen.Faktor("gaeste", tag); // + Boost (R41-1)
        Heizung.Kaelte = () => WetterWirkt && Wetter.Tagesmittel(Kalender.Tag) < Wetter.Regeln.HeizenUnter;
        var forschungsTempo = Baufirma.Tempo;
        Baufirma.Tempo = () => forschungsTempo() * (WetterWirkt ? Wetter.Regeln.BauTempo(WetterJetzt) : 1);
        var blindgaenger = Baufirma.Ruht;
        Baufirma.Ruht = a => blindgaenger(a) || WetterWirkt && WetterJetzt == Uprise.Core.Wetter.Wetterlage.Sturm && Baufirma.AmTragwerkDraussen(a);
        // Skylobby (Norman R32): Ruf als Wahrzeichen, Freizeit in Reichweite; Funde dort zählen mehr.
        Skylobby = new Skylobby(Skylobbyregeln.Standard(), Raumplan);
        Skylobby.HatStrom = r => Art != Spielart.Motel || Versorgung.HatStrom(r);
        Funde.Skylobby = Skylobby.Regeln;
        Funde.SkylobbyOffen = () => Skylobby.Wirksam is not null;
        // Spezialisierung (Norman R34/R35): Profil Herberge/Gasthaus aus den Gästenächten, Boni und kleiner Nachteil.
        Profil = new Spezialisierung.Profilwaechter(Spezialisierung.Spezialisierungsregeln.Standard());
        Gaeste.Busfaktor = () => Art == Spielart.Motel ? Profil.BusFaktor : 1;
        Gaeste.Klassenfaktor = k => Art == Spielart.Motel ? Profil.Klassenfaktor(k) : 1;
        Gaeste.Bereitschaftsbonus = () => Art == Spielart.Motel ? Profil.Bereitschaft : 1;
        Betriebskosten.Unterhaltsfaktor = a => Art == Spielart.Motel ? Profil.Unterhaltsfaktor(a) : 1;
        Forschung.Themenfaktor = t => Art == Spielart.Motel ? Profil.Forschungsfaktor(t) : 1;
        Bewertung.Zusatz = () => Art == Spielart.Motel ? Funde.RufZusatz + Skylobby.Ruf + Profil.Ruf + Reklame.Ruf : 0;
        Gaeste.Freizeitbonus = r => Art == Spielart.Motel ? Math.Max(Funde.Freizeit(r), Skylobby.Freizeit(r)) : 0;
        // Teil E: Tiefgarage (1 Stellplatz je 2 m) und Parkservice (Komfort +5 für alle Gäste).
        Gaeste.TiefgaragePlaetze = () => Raumplan.Raeume.Where(r => r.ArtId == Tiefgarage && r.Benutzbar)
            .Sum(r => (int)Math.Floor(r.BreiteM / Gaeste.Regeln.Tiefgarage.MeterJeStellplatz));
        Zeit.Anmelden(Funde);
        Raumanzeigen = new Hilfe.Raumanzeigen(Kasse, Gaeste, Raumplan, () => Art == Spielart.Motel, () => Bauwerk.Spielminuten);
        Zeit.Anmelden(Raumanzeigen);
        Gaeste.Freundlichkeit = () => Personal.Team.Where(m => m.Rolle == "rezeption")
            .Select(m => Personal.Regeln.Eigenschaft(m.Eigenschaft)?.Zufriedenheit ?? 0).DefaultIfEmpty(0).Max();
    }

    /// <summary>
    /// Stimmung einer Kraft für die Personalakte (T-77, Team-Annahme A-P1): Rezeption und Imbiss nach Gästen im Haus,
    /// Hausmeister nach Räumen, je Kraft ihrer Rolle. Null für Rollen ohne Stimmung (Forschung) und im Sandkasten.
    /// </summary>
    public Belegschaft.Stimmung? Stimmung(Belegschaft.Mitarbeiter m)
    {
        if (Art != Spielart.Motel) return null;
        double arbeit = m.Rolle switch
        {
            "hausmeister" => Raumplan.Raeume.Count(r => r.Benutzbar),
            Betrieb.Reinigungsplan.Rolle => Reinigung.LetzteArbeit,
            _ => Gaeste.Gaeste.Count,
        };
        return Personal.Regeln.StimmungBei(m.Rolle, arbeit, Personal.Anzahl(m.Rolle));
    }

    /// <summary>Was über Räumen kurz aufsteigt: Geld, Zufriedenheit (T-74).</summary>
    public Hilfe.Raumanzeigen Raumanzeigen { get; }

    /// <summary>Bestwerte und Meilensteine der Turm-Übersicht (T-71).</summary>
    public Meilensteine Meilensteine { get; }

    /// <summary>Was die Meilensteine messen; im Sandkasten nichts.</summary>
    private IReadOnlyDictionary<string, double> Messwerte()
    {
        if (Art != Spielart.Motel) return new Dictionary<string, double>();
        int gestern = Kalender.Tag - 1;
        var ohne = new[] { Buchungsgruppe.Bau, Buchungsgruppe.Forschung, Buchungsgruppe.Finanzierung, Buchungsgruppe.Kredit };
        var werte = new Dictionary<string, double>
        {
            [Welt.Meilensteine.Gaeste] = Gaeste.Gaeste.Count,
            [Welt.Meilensteine.Zimmer] = Gaeste.ZimmerAnzahl,
            [Welt.Meilensteine.Sterne] = Bewertung.HalbeSterne,
            [Welt.Meilensteine.Stockwerke] = Raumplan.Raeume.Any(r => !r.ImBau) ? Gaeste.HoechstesStockwerk + 1 : 0, // nur fertige, stehende Räume
            [Welt.Meilensteine.Kasse] = Kasse.Kontostand,
            [Welt.Meilensteine.Forschung] = Forschung.Fertig.Count,
            [Welt.Meilensteine.Sicher] = Kalender.Tag - LetzterEinsturzTag,
            [Welt.Meilensteine.Skylobby] = Raumplan.Raeume.Count(r => r.ArtId == "skylobby" && r.Benutzbar),
        };
        foreach (var k in Klassen.Anspruchsvolle) // R41-1: erster Gast einer neuen Klasse
            werte[Welt.Meilensteine.KlassePrefix + k.Id] = Gaeste.Gaeste.Count(g => g.KlasseId == k.Id);
        // Gewinn eines ganzen Tages gibt es erst ab Tag 2 (gestern war ein voller Tag).
        if (gestern >= 1) werte[Welt.Meilensteine.Tagesgewinn] = Kasse.Summe(gestern, gestern, b => !ohne.Contains(b.Gruppe));
        return werte;
    }

    /// <summary>Team und Bewerber (Bauplan 0.4, Abschnitt 12).</summary>
    public Personalabteilung Personal { get; }

    /// <summary>Forschung mit Warteschlange (Bauplan 0.4, Abschnitt 12).</summary>
    public Forschungsabteilung Forschung { get; }

    /// <summary>Arbeitsplaetze fuer Forscher: je 2 m Planungsbuero, benutzbar und erreichbar (Zahlenpaket 11).</summary>
    /// <summary>Personal eines Serviceraums mit leeren Plätzen (Normans Test 0.9, T-192); null bei Räumen ohne Personal.</summary>
    public Belegschaft.Besetzung? Besetzung(Raum raum) =>
        Belegschaft.Arbeitsplaetze.Fuer(raum, Personal.Regeln.Arbeitsplaetze, Raumplan.Raeume, Personal.Team);

    public int Forscherplaetze => Buero(nurOhneStrom: false);

    private int Buero(bool nurOhneStrom) => Raumplan.Raeume.Where(r => r.ArtId == "planungsbuero" && r.Benutzbar && Raumplan.Erreichbar(r))
        .Where(r => !nurOhneStrom || Art == Spielart.Motel && !Versorgung.HatStrom(r))
        .Sum(r => r.BreiteM / Personal.Regeln.PlanungsbueroMeterJePlatz);

    /// <summary>Forschungspunkte am Tag: Grundforschung aller plus Forscher im Planungsbuero; ein Buero ohne Strom bringt nur
    /// die Haelfte (Bauplan 0.5, 6.1).</summary>
    public double Forschungsrate
    {
        get
        {
            double buero = Personal.Bueroforschung(Forscherplaetze);
            int dunkel = Buero(nurOhneStrom: true);
            if (dunkel > 0)
            {
                double mitStrom = Personal.Bueroforschung(Forscherplaetze - dunkel);
                buero = mitStrom + (buero - mitStrom) * Versorgung.Regeln.BueroOhneStrom;
            }
            return (Personal.Grundforschung + buero) * Forschung.Faktor("forschung") * Belohnungen.Faktor("forschung", Kalender.Tag);
        }
    }

    /// <summary>Warnzeichen mit Stelle und Zahlen in der Bau-Vorschau: im Sandkasten immer, im Motel nach „Statik-Grundlagen“
    /// (Zahlenpaket 11; Bauplan 0.4, 7.3). Vorher nur „⚠ Das wird knapp“.</summary>
    public bool StatikWarnzeichen => Art != Spielart.Motel || Forschung.Erforscht("statik");

    /// <summary>Eigene Zimmerpreise gibt es nach der Forschung „Buchhaltung 1“ (Zahlenpaket 11).</summary>
    public bool PreiseEinstellbar => Art == Spielart.Motel && Forschung.Erforscht("buchhaltung1");

    /// <summary>Gaeste: Anreise, Rezeption, Zimmer, Abreise (Bauplan 0.4, Abschnitt 11).</summary>
    public Gaestesystem Gaeste { get; }

    /// <summary>Bewertung und Ruf (Bauplan 0.4, Abschnitt 11.3).</summary>
    public Bewertungssystem Bewertung { get; }

    /// <summary>Bushaltestelle und Parkplatz (Bauplan 0.4, Abschnitt 13).</summary>
    public Aussenanlagen Aussenanlagen { get; }

    /// <summary>Kasse mit allen Buchungen (Bauplan 0.4, Abschnitt 10).</summary>
    public Kasse Kasse { get; }

    public Kredit Kredit { get; }

    public Betriebskosten Betriebskosten { get; }

    public Pleitewaechter Pleite { get; }

    public Berichtswesen Berichte { get; }

    /// <summary>Schwierigkeitsgrad des laufenden Motelspiels.</summary>
    public Schwierigkeit Schwierigkeit { get; private set; } = Schwierigkeit.Normal();

    /// <summary>Ruf des Motels, 1 bis 5 Sterne (Start 2,0); wandert taeglich zur Bewertung.</summary>
    public double Ruf
    {
        get => Bewertung.RufWirksam; // mit Vitrinen (Teil D)
        set => Bewertung.RufSetzen(value);
    }

    /// <summary>Forschung fuer das Bodengutachten (Paket Welt und Untergrund, Teil C).</summary>
    public const string GutachtenForschung = "bodengutachten";

    public Bauwerk Bauwerk { get; }

    /// <summary>Die Raeume im Gebaeude (Bauplan 0.4, Abschnitt 7).</summary>
    /// <summary>
    /// Hochrechnung für heute (T-95, Norman 10.12.2026): was die Gäste im Haus je Nacht bringen, minus Tageskosten und
    /// Kosten der belegten Nächte. Ohne Bau, Forschung und Kredit, wie die Betriebsbilanz. Rechnet mit dem Stand von jetzt.
    /// </summary>
    public double Hochrechnung()
    {
        var belegt = Gaeste.BelegteZimmer.Select(id => Raumplan.Finde(id)).OfType<Raum>().ToList();
        return Gaeste.EinnahmenJeNachtJetzt() - Betriebskosten.Tageskosten() - Betriebskosten.Nachtkosten(belegt).Sum(p => p.Betrag);
    }

    public Raumplan Raumplan { get; }

    /// <summary>Rueckgaengig und Wiederholen (im Motel nur fuer Abriss und Sofort-Aktionen).</summary>
    public Verlauf Verlauf { get; }

    /// <summary>Die Baufirma: Bauauftraege mit Bauzeit (Bauplan 0.4, Abschnitt 8).</summary>
    public Baufirma Baufirma { get; }

    /// <summary>Strom- und Wasserleitungen (Stufe 0.5).</summary>
    public Leitungsplan Leitungen { get; }

    /// <summary>Startwerte (Startmotel, Grundstueck).</summary>
    public Startwerte Start => _start;

    /// <summary>Hausanschluss, Netze, Pflicht und Kosten fuer Strom und Wasser (Stufe 0.5).</summary>
    public Versorgungssystem Versorgung { get; }

    /// <summary>Raumart der Tiefgarage (Teil E).</summary>
    public const string Tiefgarage = "tiefgarage";

    /// <summary>Parkservice wirkt: erforscht, eine Kraft eingestellt und eine Tiefgarage in Betrieb (Teil E).</summary>
    public bool Parkservice => Art == Spielart.Motel && Forschung.Erforscht("parkservice") && Personal.Anzahl("parkservice") > 0
        && Raumplan.Raeume.Any(r => r.ArtId == Tiefgarage && r.Benutzbar);

    /// <summary>Funde beim Graben (Paket Welt und Untergrund, Teil D).</summary>
    public Fundbuero Funde { get; }

    /// <summary>Wetter und Temperatur (Paket Wetter, Teil A/B); folgt aus der Startzahl der Karte.</summary>
    public Wetter.Wetterdienst Wetter { get; }

    /// <summary>Schnee und Regen auf den Dächern (Paket Wetter, Teil C/D).</summary>
    public Wetter.Schneedecke Schnee { get; }

    /// <summary>Forschung für Windverband und starke Stahlstützen (Paket Hochbau).</summary>
    public const string HochbauForschung = "hochbau1";

    /// <summary>Wind am hohen Turm (Paket Hochbau, R45-1).</summary>
    public Wetter.Windlage Wind { get; }

    /// <summary>Der Baukran neben dem Turm (Paket Hochbau).</summary>
    public Baukran Kran { get; }

    /// <summary>Wirkt das Wetter aufs Spiel (Last, Gäste, Bau, Heizung)? Nur im Motel. Die alten Jahrestests der Stufen 0.5–0.8
    /// schalten es ab, damit sie weiter nur ihr eigenes Thema prüfen; das Wetter prüfen Prüffall 105 und 127.</summary>
    public bool WetterAn { get; set; } = true;

    public bool WetterWirkt => WetterAn && Art == Spielart.Motel;

    /// <summary>Wetterlage jetzt.</summary>
    public Wetter.Wetterlage WetterJetzt => Wetter.Lage(Bauwerk.Spielminuten / 60);

    /// <summary>Temperatur jetzt in °C.</summary>
    public double TemperaturJetzt => Wetter.Temperatur(Bauwerk.Spielminuten / 60);

    /// <summary>„Regen 8 °C“ für die Kopfleiste.</summary>
    public string WetterAnzeige => Texte.Sprache.T("{0} {1} °C", Uprise.Core.Wetter.Wetterdienst.Name(WetterJetzt), (int)Math.Round(TemperaturJetzt));

    /// <summary>Die Skylobby hoch im Turm (Norman R32, 22.12.2026).</summary>
    public Skylobby Skylobby { get; private set; } = null!;

    /// <summary>Eckzimmer und Terrassen (Paket Bauformen, Norman R46/R47-1).</summary>
    public Bauformbonus Bauformen { get; }

    /// <summary>Karte der Umgebung mit Nebel und Orten (Norman R43, 26.12.2026).</summary>
    public Uprise.Core.Umgebung.Erkundung Umgebung { get; private set; } = null!;

    /// <summary>Nachbargrundstücke zum Kaufen (R10, Runde R44).</summary>
    public Uprise.Core.Umgebung.Nachbarland Nachbarland { get; private set; } = null!;

    /// <summary>Angebundene Orte der Umgebung (Norman R43-2).</summary>
    public Uprise.Core.Umgebung.Ortsanbindung Ortsanbindung { get; private set; } = null!;

    /// <summary>Kommt diese Gästeklasse schon ins Haus (R39-1: Ruf und Angebot)? Rucksacktouristen und Standardgäste immer.</summary>
    public bool KlasseKommt(string klasseId) => Gaeste.Regeln.Klassen.First(k => k.Id == klasseId) is var klasse && Klassen.Frei(klasse, Bewertung.RufWirksam);

    /// <summary>Reklame- und Neonschilder am Haus (Paket Fassade, Norman R38).</summary>
    public Reklame Reklame { get; private set; } = null!;

    /// <summary>Belohnungen der Meilensteine (R41-1).</summary>
    public Belohnungen Belohnungen { get; private set; } = null!;

    /// <summary>Schalter für Meilenstein-Prämien (Tests der alten Jahresbalance laufen ohne, wie ohne Wetter).</summary>
    public bool BelohnungenAn { get; set; } = true;

    /// <summary>Spieltag des letzten Einsturzes (Meilensteine „ohne Einsturz“); Spielbeginn = 1.</summary>
    public int LetzterEinsturzTag { get; set; } = 1;

    /// <summary>Freischaltung der neuen Gästeklassen (R39-1).</summary>
    public Klassenfreischaltung Klassen { get; private set; } = null!;

    /// <summary>Klassen, deren Freischaltung schon gemeldet wurde (Spielstand „klassenFrei“).</summary>
    public HashSet<string> KlassenGemeldet { get; } = new();

    /// <summary>Internet im Haus (R39-2): ein Router in einem benutzbaren Technikraum mit Strom.</summary>
    public bool InternetDa => Raumplan.Raeume.Any(r => r.ArtId == Einbauplan.Technikraum && r.Benutzbar
        && Einbauten.Von(r.Id).Any(e => e.ArtId == "router") && Versorgung.HatStrom(r));

    /// <summary>Meldung beim ersten Freischalten einer Gästeklasse (Bauplan Gästeklassen, Teil G).</summary>
    public void KlassenMelden(List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        foreach (var k in Klassen.FreieKlassen(Bewertung.RufWirksam).Where(k => KlassenGemeldet.Add(k.Id)))
            meldungen.Add(new Meldung(Meldungsart.Hinweis, Texte.Sprache.T("Erste {0} fragen an! Ruf und Angebot passen jetzt.", k.Mehrzahl)));
    }

    /// <summary>Räume, deren Holzofen gerade brennt (Heizzeit, Ofen gebaut, nicht ausgegangen): für Rauch und Knistern
    /// (Paket „Lebendige Baustelle und Klangwelt“, Norman 25.12.2026).</summary>
    public IEnumerable<Raum> BrennendeOefen => Art != Spielart.Motel || !Heizung.IstHeizzeit(Kalender.Jahreszeit) ? Enumerable.Empty<Raum>()
        : Raumplan.Raeume.Where(r => r.Benutzbar && r.Ofen && Heizung.BrauchtWaerme(r.ArtId) && !Heizung.Kalt.Contains(r.Id));

    /// <summary>Spezialisierung: Profil des Hauses (Herberge, Gasthaus) mit Stufe (Norman R34/R35, 24.12.2026).</summary>
    public Spezialisierung.Profilwaechter Profil { get; private set; } = null!;

    /// <summary>Holzoefen: Waerme im Herbst und Winter, Nachlegen durch den Hausmeister, kleines Ofenfeuer (Stufe 0.5 Teil D).</summary>
    public Heizung Heizung { get; }

    /// <summary>Gasexplosion im vernachlässigten Technikraum (Paket Heizarten, R42-1).</summary>
    public Gasunfall Gasunfall { get; }

    /// <summary>Brennstoff je Zimmer und Heiztag: Mittel der laufenden Kessel nach Leistung (Öl und Gas im selben Haus).</summary>
    private double BrennstoffMischpreis()
    {
        var kessel = Versorgung.Erzeugerraeume(Uprise.Core.Versorgung.Medium.Waerme).SelectMany(r => Einbauten.Von(r.Id))
            .Where(e => Einbauten.Laeuft(e.ArtId))
            .Join(Heizung.Regeln.Kessel, e => e.ArtId, k => k.Id, (e, k) => (Einbauten.Regeln[e.ArtId].Leistung, k.EuroJeHeiztag)).ToList();
        double kw = kessel.Sum(k => k.Leistung);
        return kw <= 0 ? 0 : kessel.Sum(k => k.Leistung * k.EuroJeHeiztag) / kw;
    }

    /// <summary>Sauberkeit je Raum und Reinigungsfirma (Stufe 0.6, Teil A).</summary>
    public Betrieb.Sauberkeit Sauberkeit { get; }

    /// <summary>Was ein Gast an Schmutz spürt: Zimmer, sein Bad, sein Imbiss (Teil A, B11).</summary>
    private double SchmutzFuerGast(Raum r) => Sauberkeit.AbzugFuerGast(r.Id,
        Gaeste.Markt.BadZuteilung().TryGetValue(r.Id, out var bad) ? bad : null,
        Gaeste.Imbisse.Fuer(r) is { } imbiss ? new[] { imbiss.Id } : Enumerable.Empty<int>());

    /// <summary>Tageslicht und Raumklima (Stufe 0.6, Teil I).</summary>
    public Komfort.Raumklima Raumklima { get; }

    /// <summary>Wärme mit Ausbreitung (Stufe 0.6, Teil H).</summary>
    public Komfort.Waermekarte Waerme { get; }

    /// <summary>Lärm und Ruhe (Stufe 0.6, Teil G).</summary>
    public Komfort.Laermkarte Laerm { get; }

    /// <summary>Überlastung wirkt (Stufe 0.6, Teil E).</summary>
    public Stimmungsfolgen Stimmungsfolgen { get; }

    /// <summary>Müll und Müllabfuhr (Stufe 0.6, Teil C).</summary>
    public Betrieb.Muellsammelstelle Muell { get; }

    /// <summary>Eigene Reinigungskräfte (Stufe 0.6, Teil B).</summary>
    public Betrieb.Reinigungsplan Reinigung { get; }

    /// <summary>Texte zu Strom, Wasser und Waerme fuer Infofenster und Kontextmenue.</summary>
    public Versorgungsauskunft Auskunft { get; }

    /// <summary>Kalender eine Minute vor jetzt; im Tagesabschluss (0:00) ist das der gestrige Tag.</summary>
    private Kalender Gestern => new(Math.Max(0, Bauwerk.Spielminuten - 1));

    /// <summary>Standard-Tragwerk und Kosten fuer neue Raeume.</summary>
    public Raumbau Raumbau { get; }

    /// <summary>Einbauten und aufgerüstete Zimmerteile (Bauplan 0.8).</summary>
    public Einbauplan Einbauten { get; }

    /// <summary>Kabel/Rohr rund um den Technikraum, sobald er Strom/Wasser erzeugt (T-190).</summary>
    public Technikleitungen Technik { get; }

    public Zeitlauf Zeit { get; }

    /// <summary>Zustand, Alterung und Reparatur (Bauplan 0.4, Abschnitt 9).</summary>
    public Instandhaltung Instandhaltung { get; }

    public Kalendersystem Kalendersystem { get; }

    public Spielart Art { get; private set; } = Spielart.Sandkasten;

    /// <summary>Wird ausgeloest, wenn ein anderes Spiel beginnt (neu, Sandkasten, Laden).</summary>
    public event Action? Neubeginn;

    public Kalender Kalender => new(Bauwerk.Spielminuten);

    /// <summary>Anzeige fuer die Uhr: im Motel mit Jahreszeit, im Sandkasten nur Tag und Uhrzeit.</summary>
    public string Uhrzeit => Art == Spielart.Motel ? Kalender.Anzeige : Zeit.Uhrzeit;

    /// <summary>Warnsymbol oben: ausgeblendete Probleme (T-45).</summary>
    public Hilfe.Warnliste Warnungen { get; } = new();

    /// <summary>Name des eigenen Hauses, oben links angezeigt (Norman 09.12.2026, T-40).</summary>
    public string Hotelname { get; private set; } = Welt.Hotelname.Ohne;

    /// <summary>
    /// Kurze Kennung des Spiels (T-131): Alle Spielstaende eines Spiels – eigene, automatische, Schnellspeicher – liegen
    /// zusammen. Neu bei „Neues Spiel“ und „Sandkasten“, beim Laden aus dem Stand.
    /// </summary>
    public string SpielKennung { get; private set; } = NeueKennung();
}
