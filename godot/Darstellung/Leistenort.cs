using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Wo die Bauleiste steht (Norman 22.12.2026): rechts am Rand (Standard) oder unten. Die Wahl steht in der
/// Einstellungsdatei des Spielers, nicht im Spielstand.
/// </summary>
internal sealed class Leistenort
{
    private const string Pfad = "user://einstellungen.cfg";
    private readonly Oberflaeche _ui;

    public Leistenort(Oberflaeche ui)
    {
        _ui = ui;
        var datei = new ConfigFile();
        Rechts = datei.Load(Pfad) != Error.Ok || (bool)datei.GetValue("anzeige", "leiste_rechts", true);
        _ui.LeisteSetzen(Rechts);
        _ui.Optionen.LeisteAnzeigen(Rechts);
        _ui.Optionen.LeisteGeaendert += Setzen;
    }

    public bool Rechts { get; private set; }

    /// <summary>Die Eingabeprobe stellt um, ohne Normans Einstellung zu überschreiben.</summary>
    internal static bool Speichert { get; set; } = true;

    private void Setzen(bool rechts)
    {
        Rechts = rechts;
        _ui.LeisteSetzen(rechts);
        if (!Speichert) return;
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("anzeige", "leiste_rechts", rechts);
        datei.Save(Pfad);
    }
}
