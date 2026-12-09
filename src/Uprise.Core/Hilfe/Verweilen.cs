namespace Uprise.Core.Hilfe;

/// <summary>
/// Info am Mauszeiger (Testrückmeldung 0.4, T-13, Norman 09.12.2026): Bleibt die Maus eine halbe Sekunde auf demselben
/// Ding, füllt sich ein Kringel und dann klappt eine kleine Karte auf. Diese Klasse zählt nur die Zeit; was „dasselbe
/// Ding“ ist (ein Raum, ein Bauteil), sagt der Aufrufer mit einem Schlüssel.
/// </summary>
public sealed class Verweilen
{
    /// <summary>So lange muss die Maus stillhalten, bis die Karte aufklappt.</summary>
    public const double WartezeitSekunden = 0.5;

    private double _gewartet;

    /// <summary>Worauf die Maus gerade zeigt; null = auf nichts.</summary>
    public string? Ziel { get; private set; }

    /// <summary>0 bis 1: wie weit der Kringel gefüllt ist.</summary>
    public double Fortschritt => Ziel is null ? 0 : Math.Min(1, _gewartet / WartezeitSekunden);

    /// <summary>Karte zeigen?</summary>
    public bool Offen => Ziel is not null && _gewartet >= WartezeitSekunden;

    /// <summary>Jedes Bild aufrufen. Wechselt das Ziel (oder fällt es weg), beginnt das Warten von vorn.</summary>
    public void Weiter(string? ziel, double sekunden)
    {
        if (ziel != Ziel)
        {
            Ziel = ziel;
            _gewartet = 0;
            return;
        }
        if (ziel is not null) _gewartet += sekunden;
    }
}
