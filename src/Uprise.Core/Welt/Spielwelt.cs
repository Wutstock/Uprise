using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;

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
    public Spielwelt(Bauwerk bauwerk, Startwerte start, Raumkatalog raumarten, Kostensaetze? kosten = null, Gaesteregeln? gaeste = null)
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
        Betriebskosten = new Betriebskosten(Kasse, bauwerk, Raumplan, kosten);
        Aussenanlagen = new Aussenanlagen(Kasse, gaeste);
        Betriebskosten.Aussen = Aussenanlagen;
        Bewertung = new Bewertungssystem(gaeste);
        Gaeste = new Gaestesystem(gaeste, Raumplan, Kasse, Aussenanlagen, Bewertung, () => Bauwerk.Spielminuten,
            () => Bauwerk.Boden.Startzahl, () => Betriebskosten.Personal);
        Berichte.Gaeste = Gaeste;
        Verlauf = new Verlauf(bauwerk);
        Baufirma = new Baufirma(bauwerk, Raumplan, Verlauf, Kasse);
        Raumbau = new Raumbau(bauwerk, Raumplan, Baufirma);
        Zeit = new Zeitlauf(bauwerk);
        Kalendersystem = new Kalendersystem(bauwerk);
        Instandhaltung = new Instandhaltung(bauwerk, Raumplan, Kasse);
        Kalendersystem.Tagesabschluss += Tagesabschluss;
        Kalendersystem.Jahreszeitabschluss += Jahreszeitabschluss;
        Zeit.Anmelden(Kalendersystem);
        Zeit.Anmelden(Baufirma);
        Zeit.Anmelden(Gaeste);
    }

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
        get => Bewertung.Ruf;
        set => Bewertung.RufSetzen(value);
    }

    /// <summary>Probebohrung im Motel: kostet Geld (Bauplan 0.4; im Sandkasten frei). Wo schon gebohrt wurde, kostet sie nichts.
    /// Ergebnis: true = neu gebohrt; false mit Grund = zu wenig Geld; false ohne Grund = war schon gebohrt.</summary>
    public bool Bohren(int meter, out string? grund)
    {
        grund = null;
        if (Bauwerk.Boden.Gebohrt.Contains(meter)) return false;
        if (!Kasse.Bezahlen(Buchungsgruppe.Bau, Texte.Sprache.T("Probebohrung bei {0} m", meter), Betriebskosten.Saetze.Probebohrung, out grund)) return false;
        return Bauwerk.Grundstueck.Bohren(meter);
    }

    /// <summary>Raum abreissen: 30 % des Ausbaus zurueck (Annahme A4), das Tragwerk bleibt.</summary>
    public bool RaumAbreissen(int id)
    {
        var raum = Raumplan.Finde(id);
        double zurueck = Raumplan.Abreissen(id);
        if (zurueck < 0 || raum is null) return false;
        Kasse.Buchen(Buchungsgruppe.Bau, Texte.Sprache.T("Abriss {0}", Raumplan.Katalog[raum.ArtId].Name), zurueck);
        return true;
    }

    private void Tagesabschluss(Kalender heute, List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        Instandhaltung.Altern(1);
        Betriebskosten.Buchen(heute.Tag - 1, Gaeste.BelegteZimmer.Select(Raumplan.Finde).OfType<Raum>());
        Bewertung.Tagesabschluss(heute.Tag - 1);
        Gaeste.NeuerTag(heute, meldungen);
        Pleite.Tagesabschluss(meldungen);
    }

    private void Jahreszeitabschluss(Kalender neu, List<Meldung> meldungen)
    {
        if (Art != Spielart.Motel) return;
        Kredit.ZinsenBuchen(neu.Tag - 1);
        Berichte.Jahreszeitabschluss(neu);
    }

    public Bauwerk Bauwerk { get; }

    /// <summary>Die Raeume im Gebaeude (Bauplan 0.4, Abschnitt 7).</summary>
    public Raumplan Raumplan { get; }

    /// <summary>Rueckgaengig und Wiederholen (im Motel nur fuer Abriss und Sofort-Aktionen).</summary>
    public Verlauf Verlauf { get; }

    /// <summary>Die Baufirma: Bauauftraege mit Bauzeit (Bauplan 0.4, Abschnitt 8).</summary>
    public Baufirma Baufirma { get; }

    /// <summary>Standard-Tragwerk und Kosten fuer neue Raeume.</summary>
    public Raumbau Raumbau { get; }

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
    public void NeuesMotel(int startzahl, Schwierigkeit? grad = null)
    {
        Leeren();
        GradSetzen(grad ?? Schwierigkeit.Normal());
        Kasse.Leeren(Schwierigkeit.Startgeld, unbegrenzt: false);
        Pleite.OhnePleite = Schwierigkeit.OhnePleite;
        Betriebskosten.Personal = _start.Startteam;
        Bauwerk.Grundstueck.BodenSetzen(Startmotel.Grundstueck(_start, startzahl));
        Startmotel.Bauen(Bauwerk, _start);
        Startmotel.Abnutzen(Bauwerk, _start);
        Startmotel.RaeumeEinrichten(Raumplan, _start);
        Beginnen(Spielart.Motel);
        Gaeste.Beginnen();
    }

    /// <summary>Leerer Bau-Sandkasten wie in Stufe 0.3 (64 m, Fels).</summary>
    public void Sandkasten()
    {
        Leeren();
        Bauwerk.Grundstueck.BodenSetzen(Bodenkarte.Einheitlich(Bauwerk.Regeln.Bodenarten[^1].Id));
        Kasse.Leeren(0, unbegrenzt: true);
        Beginnen(Spielart.Sandkasten);
    }

    /// <summary>Nach dem Laden eines Spielstands (<see cref="Spielstand"/>).</summary>
    public void Geladen(Spielart art, Schwierigkeit grad)
    {
        GradSetzen(grad);
        Betriebskosten.Personal = art == Spielart.Motel ? _start.Startteam : Array.Empty<Startkraft>();
        Beginnen(art);
        Gaeste.Beginnen();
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

    private void Leeren()
    {
        Bauwerk.Leeren(1, 1, 1);
        Raumplan.Leeren();
        Baufirma.Leeren();
        Verlauf.Leeren();
        Kredit.Setzen(0);
        Pleite.Zuruecksetzen();
        Berichte.Leeren();
        Betriebskosten.Personal = Array.Empty<Startkraft>();
        Gaeste.Leeren();
        Bewertung.Leeren();
        Aussenanlagen.Setzen(0, 0, false);
        Bauwerk.Spielminuten = Bauwerk.Regeln.StartStunde * 60;
    }

    private void Beginnen(Spielart art)
    {
        Art = art;
        Gaeste.Aktiv = art == Spielart.Motel;
        Raumplan.PauschalSetzen(art == Spielart.Sandkasten);
        Baufirma.Sofort = art == Spielart.Sandkasten;
        Zeit.Zuruecksetzen();
        Zeit.SetzeTempo(0);
        Zeit.NachAenderung();
        Neubeginn?.Invoke();
    }
}
