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
public sealed class Spielwelt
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
        Versorgung.Erzeugung = Einbauten.Leistung;
        Versorgung.Erzeugerkosten = Einbauten.Kosten;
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
        Gaeste.Markt.Aufpreis = r => Einbauten.Zimmerplus(r.Id).Preis + Gaeste.Regeln.Aussicht.Euro(r); // 0.9 Teil D: Aussicht
        Betriebskosten.Versorgung = Versorgung;
        Gaeste.OhneStromFaktor = versorgungsregeln.RezeptionOhneStrom;
        Heizung = new Heizung(Heizregeln.Standard(), Raumplan);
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
            r => r.Benutzbar && Heizung.Brennend(Kalender.Jahreszeit, Gaeste.BelegteZimmer).Any(b => b.Id == r.Id) && !Heizung.Kalt.Contains(r.Id),
            r => r.Benutzbar && r.Ofen && !Heizung.Kalt.Contains(r.Id));
        Raumklima = new Komfort.Raumklima(Komfort.Raumklimaregeln.Standard(), Raumplan);
        Heizung.Holzfaktor = r => Art != Spielart.Motel ? 1 : Waerme.Holzfaktor(r);
        Stimmungsfolgen = new Stimmungsfolgen(Personal.Regeln.Folgen);
        Gaeste.Arbeitsfaktor = rolle => Personal.Team.FirstOrDefault(m => m.Rolle == rolle) is { } k ? Stimmungsfolgen.Faktor(Stimmung(k)) : 1;
        Muell = new Betrieb.Muellsammelstelle(Betrieb.Muellregeln.Standard(), Raumplan);
        Gaeste.Zufriedenheitsabzug = r => Art != Spielart.Motel ? 0 : Muell.Gestankabzug(r, Kalender.Jahreszeit);
        Reinigung = new Betrieb.Reinigungsplan(Sauberkeit, Raumplan, Personal.Regeln) { Arbeitsfaktor = () => Gaeste.Arbeitsfaktor(Betrieb.Reinigungsplan.Rolle) };
        Betriebskosten.Reinigungsfirma = id => Sauberkeit.FirmaGebucht && !Reinigung.HeuteGeputzt.Contains(id);
        Personal.Erforscht = id => Art != Spielart.Motel || Forschung.Erforscht(id);
        Forschung.Abgeschlossen += id =>
        {
            foreach (var r in Personal.Regeln.Rollen.Where(r => r.Forschung == id)) Personal.BewerberDazu(r.Id, Kalender);
        };
        Gaeste.Gesundheit = r => Art != Spielart.Motel ? null
            : Raumklima.Gesundheit(r, SchmutzFuerGast(r), Muell.Stinkt(r, Kalender.Jahreszeit));
        Gaeste.Komfortabzug = r => (Art != Spielart.Motel ? 0 : Waerme.Komfortabzug(r, Kalender.Jahreszeit) - Raumklima.Fensterbonus(r) + SchmutzFuerGast(r))
            - Einbauten.Zimmerplus(r.Id).Komfort // aufgerüstete Zimmerteile (0.8 Teil C)
            - Gaeste.Regeln.Aussicht.Komfort(r) // Aussicht (0.9 Teil D)
            - (Parkservice ? Gaeste.Regeln.Tiefgarage.ParkserviceKomfort : 0) // Welt und Untergrund Teil E
            - (Art == Spielart.Motel && Skylobby is not null ? Skylobby.Komfort(r) : 0); // Skylobby (Norman R32)
        Raumbau = new Raumbau(bauwerk, Raumplan, Baufirma) { Einbauplan = Einbauten };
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
        Zeit.Anmelden(new Forschungstakt(Forschung, () => Art == Spielart.Motel ? Forschungsrate : 0));
        // Teil G: Keller im Grundwasser brauchen Pumpenstrom, sonst laufen sie voll.
        Versorgung.Zusatzstrom = r => !r.ImBau && Raumplan.ImGrundwasser(r) ? Raumplan.Katalog.Keller.PumpeKw : 0;
        Zeit.Anmelden(new Versorgung.Grundwasser(Raumplan, Versorgung));
        // Teil D: Funde beim Graben, ausstellen (Ruf, Freizeit) oder verkaufen.
        Funde = new Fundbuero(Fundregeln.Standard(), Raumplan, bauwerk, Kasse) { Aktiv = () => Art == Spielart.Motel };
        Wetter = new Wetter.Wetterdienst(Uprise.Core.Wetter.Wetterregeln.Standard(), () => Bauwerk.Boden.Startzahl);
        Schnee = new Wetter.Schneedecke(Wetter, Uprise.Core.Wetter.Schneeregeln.Standard(), bauwerk, () => WetterWirkt);
        Zeit.Anmelden(Schnee);
        // Paket Wetter, Teil E (Norman R33): Wetter wirkt auf Anreise, Baustellen und Heizung.
        Gaeste.Wetterfaktor = tag => WetterWirkt ? Wetter.AnreiseFaktor(tag) : 1;
        Heizung.Kaelte = () => WetterWirkt && Wetter.Tagesmittel(Kalender.Tag) < Wetter.Regeln.HeizenUnter;
        var forschungsTempo = Baufirma.Tempo;
        Baufirma.Tempo = () => forschungsTempo() * (WetterWirkt ? Wetter.Regeln.BauTempo(WetterJetzt) : 1);
        var blindgaenger = Baufirma.Ruht;
        Baufirma.Ruht = a => blindgaenger(a) || WetterWirkt && WetterJetzt == Uprise.Core.Wetter.Wetterlage.Sturm && Baufirma.AmTragwerkDraussen(a);
        // Skylobby (Norman R32): Ruf als Wahrzeichen, Freizeit in Reichweite; Funde dort zählen mehr.
        Skylobby = new Skylobby(Skylobbyregeln.Standard(), Raumplan);
        Funde.Skylobby = Skylobby.Regeln;
        Bewertung.Zusatz = () => Art == Spielart.Motel ? Funde.RufZusatz + Skylobby.Ruf : 0;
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
            [Welt.Meilensteine.Stockwerke] = Raumplan.Raeume.Count() == 0 ? 0 : Raumplan.Raeume.Max(r => r.Stockwerk) + 1,
            [Welt.Meilensteine.Kasse] = Kasse.Kontostand,
        };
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
            return (Personal.Grundforschung + buero) * Forschung.Faktor("forschung");
        }
    }

    /// <summary>Warnzeichen mit Stelle und Zahlen in der Bau-Vorschau: im Sandkasten immer, im Motel nach „Statik-Grundlagen“
    /// (Zahlenpaket 11; Bauplan 0.4, 7.3). Vorher nur „⚠ Das wird knapp“.</summary>
    public bool StatikWarnzeichen => Art != Spielart.Motel || Forschung.Erforscht("statik");

    /// <summary>Eigene Zimmerpreise gibt es nach der Forschung „Buchhaltung 1“ (Zahlenpaket 11).</summary>
    public bool PreiseEinstellbar => Art == Spielart.Motel && Forschung.Erforscht("buchhaltung1");

    /// <summary>Preis einer Zimmerart setzen; false mit Grund, wenn es noch nicht geht.</summary>
    public bool PreisSetzen(string art, double euro, out string? grund)
    {
        grund = PreiseEinstellbar ? null : Texte.Sprache.T("Eigene Preise gibt es nach der Forschung „Buchhaltung 1“.");
        if (grund is not null) return false;
        Gaeste.Markt.PreisSetzen(art, euro);
        Gaeste.PreiseGeaendert();
        return true;
    }

    /// <summary>Darf dieses Material fuer dieses Bauteil gebaut werden? Im Motel erst nach der Forschung (Annahme F-A1:
    /// Fundamente aus Stein gehen immer, sonst waere die Moorlinse am Anfang nicht zu bebauen).</summary>
    public bool MaterialErforscht(string materialId, BauteilArt art) =>
        Art != Spielart.Motel || art == BauteilArt.Fundament || Forschung.MaterialFrei(materialId);

    /// <summary>Upgrade-Werkzeug (Normans Test 0.9, T-195): Preis, Statik und ob das Material schon erforscht ist.</summary>
    public Aufwertungsangebot Aufwertung(int teilId, string materialId)
    {
        var a = Baufirma.Aufwertung(teilId, materialId);
        if (a.Erlaubt && a.Teil is { } t && !MaterialErforscht(materialId, t.Art))
            a = a with { Grund = T("Braucht die Forschung „{0}“ (Taste R).", Forschung.FuerMaterial(materialId)?.Name ?? materialId) };
        return a;
    }

    /// <summary>Ein Bauteil in einem besseren Material neu bauen lassen (T-195).</summary>
    public bool Aufwerten(int teilId, string materialId, out string? grund) => Baufirma.Aufwerten(Aufwertung(teilId, materialId), out grund);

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

    /// <summary>Probebohrung im Motel: kostet Geld (Bauplan 0.4; im Sandkasten frei). Wo schon gebohrt wurde, kostet sie nichts.
    /// Ergebnis: true = neu gebohrt; false mit Grund = zu wenig Geld; false ohne Grund = war schon gebohrt.</summary>
    public bool Bohren(int meter, out string? grund)
    {
        grund = null;
        if (Bauwerk.Boden.Gebohrt.Contains(meter)) return false;
        if (!Kasse.Bezahlen(Buchungsgruppe.Bau, Texte.Sprache.T("Probebohrung bei {0} m", meter), Betriebskosten.Saetze.Probebohrung, out grund)) return false;
        return Bauwerk.Grundstueck.Bohren(meter, (int)Bauwerk.Regeln.BohrtiefeM);
    }

    /// <summary>Forschung fuer das Bodengutachten (Paket Welt und Untergrund, Teil C).</summary>
    public const string GutachtenForschung = "bodengutachten";

    /// <summary>Streifen (von/bis Meter), den ein Gutachten an dieser Stelle aufdeckt.</summary>
    public (int Von, int Bis) GutachtenStreifen(int meter)
    {
        int b = Betriebskosten.Saetze.GutachtenBreiteM;
        int von = Math.Clamp(meter, 0, Bauwerk.Grundstueck.BreiteMeter - 1) / b * b;
        return (von, Math.Min(Bauwerk.Grundstueck.BreiteMeter, von + b));
    }

    /// <summary>
    /// Bodengutachten: deckt einen 5-m-Streifen bis 15 m Tiefe auf (150 €, braucht die Forschung). Ergebnis wie
    /// <see cref="Bohren"/>: true = aufgedeckt; false mit Grund = nicht moeglich; false ohne Grund = war schon bekannt.
    /// </summary>
    public bool Gutachten(int meter, out string? grund)
    {
        grund = null;
        if (Art == Spielart.Motel && !Forschung.Erforscht(GutachtenForschung))
        {
            grund = Texte.Sprache.T("Ein Bodengutachten braucht zuerst die Forschung „{0}“.", Forschung.Regeln.Finde(GutachtenForschung)?.Name ?? GutachtenForschung);
            return false;
        }
        var (von, bis) = GutachtenStreifen(meter);
        int tiefe = Betriebskosten.Saetze.GutachtenTiefeM;
        bool unbekannt = false;
        for (int m = von; m < bis && !unbekannt; m++)
            for (int t = 0; t < tiefe && !unbekannt; t++) unbekannt = !Bauwerk.Boden.IstAufgedeckt(m, t);
        if (!unbekannt) return false;
        if (Art == Spielart.Motel && !Kasse.Bezahlen(Buchungsgruppe.Bau, Texte.Sprache.T("Bodengutachten {0}–{1} m", von, bis),
                Betriebskosten.Saetze.Bodengutachten, out grund)) return false;
        Bauwerk.Grundstueck.Aufdecken(von, bis, 0, tiefe);
        return true;
    }

    /// <summary>
    /// Raum abreissen: 30 % des Ausbaus zurueck (Annahme A4), das Tragwerk bleibt. Lag er zwischen zwei Raeumen, bleibt an
    /// seiner Stelle ein leerer Flur stehen, kostenlos, statt eines Lochs im Haus (Norman 10.12.2026, T-56).
    /// </summary>
    public bool RaumAbreissen(int id)
    {
        var raum = Raumplan.Finde(id);
        bool luecke = raum is not null && !raum.ImBau && Raumplan.Eingebettet(raum);
        double zurueck = Raumplan.Abreissen(id);
        if (zurueck < 0 || raum is null) return false;
        if (luecke)
            Raumplan.Einsetzen(new Raum(Raumplan.NaechsteId, Raumplan.LueckenArt, raum.VonM, raum.BisM, raum.Stockwerk,
                Zustand: raum.Zustand, Zwischendecke: raum.Zwischendecke));
        if (raum.Zwischendecke) zurueck += Baufirma.ZwischendeckePreis(raum) * Leitungen.Regeln.AbrissErstattung;
        Kasse.Buchen(Buchungsgruppe.Bau, Texte.Sprache.T("Abriss {0}", Raumplan.Katalog[raum.ArtId].Name), zurueck);
        return true;
    }

    /// <summary>Leitung abreissen: 30 % des Preises zurueck (Bauplan 0.5, 4.3).</summary>
    public bool LeitungAbreissen(int id)
    {
        var l = Leitungen.Finde(id);
        double zurueck = Leitungen.Abreissen(id);
        if (zurueck < 0 || l is null) return false;
        Kasse.Buchen(Buchungsgruppe.Bau, Texte.Sprache.T("Abriss {0}", Leitungen.Regeln[l.MaterialId].Name), zurueck);
        return true;
    }

    private void Tagesabschluss(Kalender heute, List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        Instandhaltung.Altern(1);
        Hausmeistern();
        if (Personal.Anzahl("hausmeister") > 0) Versorgung.Hausmeistern();
        meldungen.AddRange(Versorgung.MeldungenAbholen());
        var belegtGestern = Gaeste.BelegteZimmer;
        Verschmutzen(heute, belegtGestern, meldungen);
        Betriebskosten.Nacht(heute.Tag - 1, belegtGestern.Select(Raumplan.Finde).OfType<Raum>());
        Bewertung.Tagesabschluss(heute.Tag - 1);
        Gaeste.NeuerTag(heute, meldungen);
        var feuer = Heizung.NeuerTag(Gestern.Jahreszeit, heute.Jahreszeit, belegtGestern, Gaeste.BelegteZimmer,
            Personal.Anzahl("hausmeister"), Zufall.Fuer(Bauwerk.Boden.Startzahl, heute.Tag, -2), meldungen);
        foreach (var r in feuer) Gaeste.FeuerImZimmer(r.Id, heute.Tag);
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

    /// <summary>Holzoefen: Waerme im Herbst und Winter, Nachlegen durch den Hausmeister, kleines Ofenfeuer (Stufe 0.5 Teil D).</summary>
    public Heizung Heizung { get; }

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

    /// <summary>Holzofen ausbauen (Kontextmenue Raum): sofort, ohne Erstattung.</summary>
    public bool OfenAusbauen(int raumId)
    {
        if (Raumplan.Finde(raumId) is not { Ofen: true } r) return false;
        Raumplan.Aendern(r with { Ofen = false });
        return true;
    }

    /// <summary>
    /// Raum reparieren (Normans Test 0.8, T-187): fehlt die Decke darüber (eingestürzt), gibt die Spielwelt sie gleich mit in
    /// Auftrag – im Material der Nachbardecke, sonst Holz. <paramref name="hinweis"/> sagt, was mit der Decke passiert ist.
    /// Gibt die Reparaturkosten zurück, -1 mit Grund, wenn es nicht geht.
    /// </summary>
    public double RaumReparieren(int raumId, out string? grund, out string? hinweis)
    {
        hinweis = null;
        if (Raumplan.Finde(raumId) is not { ImBau: false } raum)
        {
            grund = T("Den Raum gibt es nicht mehr.");
            return -1;
        }
        double euro = Instandhaltung.Reparieren(raum, out grund);
        if (euro < 0) return -1;
        int hoehe = raum.DeckeM(Raumplan.Katalog.RaumhoeheM), y = hoehe * Punkt.ViertelJeMeter;
        // Stützen/Wände, die bis zu dieser Höhe reichen: die neue Decke läuft bis zur nächsten (höchstens 1 m weiter), sonst hinge sie in der Luft.
        var auflager = Bauwerk.Bauteile.Concat(Baufirma.GeplanteTeile)
            .Where(b => b.IstSenkrecht && Math.Max(b.Start.Y, b.Ende.Y) == y).Select(b => b.Start.X).ToList();
        foreach (var (lueckeVon, lueckeBis) in Raumplan.DeckenLuecken(raum.VonM, raum.BisM, hoehe, Baufirma.GeplanteTeile))
        {
            int von = auflager.Where(x => x <= lueckeVon && x >= lueckeVon - Punkt.ViertelJeMeter).DefaultIfEmpty(lueckeVon).Max();
            int bis = auflager.Where(x => x >= lueckeBis && x <= lueckeBis + Punkt.ViertelJeMeter).DefaultIfEmpty(lueckeBis).Min();
            string material = Bauwerk.Bauteile.Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y)
                .OrderBy(b => Math.Min(Math.Abs(b.Start.X - von), Math.Abs(b.Ende.X - bis))).Select(b => b.MaterialId).FirstOrDefault() ?? "holz";
            hinweis = Baufirma.Teil(BauteilArt.Decke, material, new Punkt(von, y), new Punkt(bis, y), out var g) is null
                ? T("Die fehlende Decke darüber ging nicht: {0}", g ?? "")
                : T("Die fehlende Decke darüber ist mit in Auftrag.");
        }
        return euro;
    }

    /// <summary>Technik nachrüsten (Bauplan 0.8 Teil B): Platz, Voraussetzung, Geld; nur in einem fertigen Technikraum.</summary>
    public bool Einbauen(int raumId, string artId, out string? grund)
    {
        grund = Raumplan.Finde(raumId) is not { ImBau: false } r ? T("Der Raum ist noch nicht fertig.") : null;
        return grund is null && Einbauten.Einbauen(Raumplan.Finde(raumId)!, artId, Kasse, out grund);
    }

    /// <summary>Einbau oder Zimmerteil eine Stufe höher (Bauplan 0.8 Teile B, C); Zimmer nur, wenn gerade niemand darin wohnt (P3).</summary>
    public bool Aufruesten(int raumId, string artId, out string? grund)
    {
        if (Raumplan.Finde(raumId) is not { ImBau: false } r)
        {
            grund = T("Der Raum ist noch nicht fertig.");
            return false;
        }
        return Einbauten.Aufruesten(r, artId, Kasse, Gaeste.BelegteZimmer.Contains(raumId), out grund);
    }

    /// <summary>Warum ein Teil gerade nicht aufgerüstet werden kann (null = es geht).</summary>
    public string? AufruestenGrund(int raumId, string artId) => Raumplan.Finde(raumId) is { ImBau: false } r
        ? Einbauten.AufruestenGrund(r, artId, Gaeste.BelegteZimmer.Contains(raumId)) : T("Der Raum ist noch nicht fertig.");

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

    /// <summary>Neues Motelspiel: 30-m-Grundstueck mit Moorlinse, Startmotel, Fruehling Tag 1, 8:00, Startgeld nach Schwierigkeit.</summary>
    /// <param name="name">Name des Hauses aus dem Hauptmenue; leer = Zufallsvorschlag (T-40).</param>
    /// <param name="fundament">Fundament-Modus (Norman 11.12.2026, T-118): kein eigenes Speichern und Laden.</param>
    public void NeuesMotel(int startzahl, Schwierigkeit? grad = null, string? name = null, bool fundament = false)
    {
        Leeren();
        FundamentModus = fundament;
        SpielKennung = NeueKennung();
        Hotelname = Welt.Hotelname.Bereinigen(name, NamensVorschlag(startzahl));
        GradSetzen(grad ?? Schwierigkeit.Normal());
        Kasse.Leeren(Schwierigkeit.Startgeld, unbegrenzt: false);
        Pleite.OhnePleite = Schwierigkeit.OhnePleite;
        Bauwerk.Grundstueck.BodenSetzen(Startmotel.Grundstueck(_start, startzahl));
        Startmotel.Bauen(Bauwerk, _start);
        Startmotel.Abnutzen(Bauwerk, _start);
        Startmotel.RaeumeEinrichten(Raumplan, _start);
        Versorgung.Haus.Setzen(Startmotel.HausanschlussOrt(_start));
        Startmotel.LeitungenVerlegen(Leitungen, _start);
        Heizung.OefenEinbauen();
        Personal.Startteam(_start.Startteam);
        Personal.NeueBewerber(Kalender);
        Beginnen(Spielart.Motel);
        Gaeste.Beginnen();
    }

    /// <summary>Warnsymbol oben: ausgeblendete Probleme (T-45).</summary>
    public Hilfe.Warnliste Warnungen { get; } = new();

    /// <summary>Name des eigenen Hauses, oben links angezeigt (Norman 09.12.2026, T-40).</summary>
    public string Hotelname { get; private set; } = Welt.Hotelname.Ohne;

    /// <summary>Zufallsvorschlag fuer den Namen („Pension Seeblick“).</summary>
    public string NamensVorschlag(int zahl) => Welt.Hotelname.Vorschlag(_start, zahl);

    /// <summary>Name nach dem Laden setzen (alte Staende ohne Namen heissen „Motel“).</summary>
    public void HotelnameSetzen(string? name) => Hotelname = Welt.Hotelname.Bereinigen(name, Welt.Hotelname.Ohne);

    /// <summary>Leerer Bau-Sandkasten wie in Stufe 0.3 (64 m, Fels).</summary>
    public void Sandkasten()
    {
        Leeren();
        SpielKennung = NeueKennung();
        Bauwerk.Grundstueck.BodenSetzen(Bodenkarte.Einheitlich(Bauwerk.Regeln.Bodenarten[^1].Id));
        Kasse.Leeren(0, unbegrenzt: true);
        Versorgung.Haus.Setzen(new Punkt(0, Raster.StockwerkMeter * Punkt.ViertelJeMeter));
        Beginnen(Spielart.Sandkasten);
    }

    /// <summary>Nach dem Laden eines Spielstands (<see cref="Spielstand"/>).</summary>
    public void Geladen(Spielart art, Schwierigkeit grad, bool fundament = false)
    {
        GradSetzen(grad);
        FundamentModus = fundament && art == Spielart.Motel;
        if (art == Spielart.Motel)
        {
            Personal.Startteam(_start.Startteam); // aeltere Staende ohne Personal; Spielstand setzt danach das echte Team
            Personal.NeueBewerber(Kalender);
        }
        Beginnen(art);
        Gaeste.Beginnen();
        Technik.Neu();
    }

    private void GradSetzen(Schwierigkeit grad)
    {
        Schwierigkeit = grad;
        Kredit.Grad = grad;
        Betriebskosten.Grad = grad;
        Pleite.Grad = grad;
        Gaeste.Zahlungsfaktor = grad.Zahlungsbereitschaft;
        Gaeste.Ansprueche = grad.Ansprueche;
    }

    /// <summary>
    /// Fundament-Modus (Norman 11.12.2026, T-118): Das Spiel speichert nur selbst, der Spieler kann weder speichern noch
    /// einen alten Stand laden – jede Entscheidung bleibt stehen. Nur im Motelspiel.
    /// </summary>
    public bool FundamentModus { get; private set; }

    /// <summary>
    /// Kurze Kennung des Spiels (T-131): Alle Spielstaende eines Spiels – eigene, automatische, Schnellspeicher – liegen
    /// zusammen. Neu bei „Neues Spiel“ und „Sandkasten“, beim Laden aus dem Stand.
    /// </summary>
    public string SpielKennung { get; private set; } = NeueKennung();

    public void SpielKennungSetzen(string? kennung) => SpielKennung = string.IsNullOrWhiteSpace(kennung) ? "alt" : kennung;

    private static string NeueKennung() => Guid.NewGuid().ToString("N")[..6];

    private void Leeren()
    {
        FundamentModus = false;
        Warnungen.Leeren();
        Bauwerk.Leeren(1, 1, 1);
        Raumplan.Leeren();
        Baufirma.Leeren();
        Leitungen.Leeren();
        Versorgung.SicherungenSetzen(Array.Empty<int>());
        Heizung.KaltSetzen(Array.Empty<int>());
        Sauberkeit.Leeren();
        Reinigung.Leeren();
        Muell.Leeren();
        Stimmungsfolgen.Leeren();
        Verlauf.Leeren();
        Kredit.Setzen(0);
        Pleite.Zuruecksetzen();
        Berichte.Leeren();
        Personal.Leeren();
        Forschung.Leeren();
        Gaeste.Leeren();
        Meilensteine.Zuruecksetzen();
        Raumanzeigen.Zuruecksetzen();
        Gaeste.Markt.PreiseSetzen(Array.Empty<KeyValuePair<string, double>>());
        Bewertung.Leeren();
        Aussenanlagen.Setzen(0, 0, false);
        Bauwerk.Spielminuten = Bauwerk.Regeln.StartStunde * 60;
    }

    private void Beginnen(Spielart art)
    {
        Art = art;
        Gaeste.Aktiv = art == Spielart.Motel;
        Gaeste.RufWirkt = art == Spielart.Motel;
        Forschung.AllesFrei = art != Spielart.Motel;
        Raumplan.PauschalSetzen(art == Spielart.Sandkasten);
        Baufirma.Sofort = art == Spielart.Sandkasten;
        Zeit.Zuruecksetzen();
        Zeit.SetzeTempo(0);
        Zeit.NachAenderung();
        Neubeginn?.Invoke();
    }
}
