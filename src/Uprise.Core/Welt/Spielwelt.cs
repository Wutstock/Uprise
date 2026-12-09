using Uprise.Core.Boden;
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

    public Spielwelt(Bauwerk bauwerk, Startwerte start, Raumkatalog raumarten)
    {
        Bauwerk = bauwerk;
        _start = start;
        Raumplan = new Raumplan(bauwerk, raumarten);
        Verlauf = new Verlauf(bauwerk);
        Baufirma = new Baufirma(bauwerk, Raumplan, Verlauf);
        Raumbau = new Raumbau(bauwerk, Raumplan, Baufirma);
        Zeit = new Zeitlauf(bauwerk);
        Kalendersystem = new Kalendersystem(bauwerk);
        Instandhaltung = new Instandhaltung(bauwerk, Raumplan);
        Kalendersystem.Tagesabschluss += _ => { if (Art == Spielart.Motel) Instandhaltung.Altern(1); };
        Zeit.Anmelden(Kalendersystem);
        Zeit.Anmelden(Baufirma);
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

    /// <summary>Neues Motelspiel: 30-m-Grundstueck mit Moorlinse, Startmotel, Fruehling Tag 1, 8:00.</summary>
    public void NeuesMotel(int startzahl)
    {
        Leeren();
        Bauwerk.Grundstueck.BodenSetzen(Startmotel.Grundstueck(_start, startzahl));
        Startmotel.Bauen(Bauwerk, _start);
        Startmotel.Abnutzen(Bauwerk, _start);
        Startmotel.RaeumeEinrichten(Raumplan, _start);
        Beginnen(Spielart.Motel);
    }

    /// <summary>Leerer Bau-Sandkasten wie in Stufe 0.3 (64 m, Fels).</summary>
    public void Sandkasten()
    {
        Leeren();
        Bauwerk.Grundstueck.BodenSetzen(Bodenkarte.Einheitlich(Bauwerk.Regeln.Bodenarten[^1].Id));
        Beginnen(Spielart.Sandkasten);
    }

    /// <summary>Nach dem Laden eines Spielstands (<see cref="Spielstand"/>).</summary>
    public void Geladen(Spielart art) => Beginnen(art);

    private void Leeren()
    {
        Bauwerk.Leeren(1, 1, 1);
        Raumplan.Leeren();
        Baufirma.Leeren();
        Verlauf.Leeren();
        Bauwerk.Spielminuten = Bauwerk.Regeln.StartStunde * 60;
    }

    private void Beginnen(Spielart art)
    {
        Art = art;
        Raumplan.PauschalSetzen(art == Spielart.Sandkasten);
        Baufirma.Sofort = art == Spielart.Sandkasten;
        Zeit.Zuruecksetzen();
        Zeit.SetzeTempo(0);
        Zeit.NachAenderung();
        Neubeginn?.Invoke();
    }
}
