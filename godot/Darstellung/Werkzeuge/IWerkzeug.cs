using Godot;
using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Mausposition einmal in Bildschirm- und Weltpixeln; Meter daraus (Leitplanke L3: Meter nur im Kern).</summary>
internal readonly record struct Mauspunkt(Vector2 Bildschirm, Vector2 Welt)
{
    public (double X, double Y) Meter => Mass.ZuMeter(Welt);
}

/// <summary>
/// Ein Werkzeug der Werkzeugleiste (Code-Richtlinie 4.5): reagiert auf Druecken, Loslassen und Bewegen der linken Maustaste.
/// Neue Werkzeuge kommen als neue Klasse dazu, ohne die Hauptszene zu aendern.
/// </summary>
internal interface IWerkzeug
{
    /// <summary>Welcher Knopf der Werkzeugleiste dazugehoert.</summary>
    Werkzeug Art { get; }

    /// <summary>Bauteilart fuer die Materialreihe; null = keine Materialwahl.</summary>
    BauteilArt? Bauteilart => null;

    void Gedrueckt(Mauspunkt p);

    void Losgelassen(Mauspunkt p) { }

    void Bewegt(Mauspunkt p);

    /// <summary>Wird gerade etwas aufgezogen? Dann bricht Esc das ab, statt das Pause-Menü zu öffnen.</summary>
    bool Beschaeftigt => false;

    /// <summary>Laufendes Aufziehen verwerfen (Werkzeugwechsel, Esc).</summary>
    void Abbrechen() { }
}
