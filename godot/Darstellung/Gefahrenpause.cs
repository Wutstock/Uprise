using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Springt man mit der Leertaste zu einem drohenden oder geschehenen Einsturz, hält das Spiel an (Norman 11.12.2026,
/// Test 0.6, T-132). In den Optionen abschaltbar; steht in der Einstellungsdatei des Spielers, nicht im Spielstand.
/// </summary>
internal sealed class Gefahrenpause
{
    private const string Pfad = "user://einstellungen.cfg";

    public Gefahrenpause(Meldungszentrale meldungen, Oberflaeche ui, Action pausieren)
    {
        var datei = new ConfigFile();
        An = datei.Load(Pfad) != Error.Ok || (bool)datei.GetValue("spiel", "pause_bei_gefahr", true);
        ui.Optionen.GefahrenpauseAnzeigen(An);
        ui.Optionen.GefahrenpauseGeaendert += Setzen;
        meldungen.GefahrAngesprungen += () => { if (An) pausieren(); };
    }

    public bool An { get; private set; }

    private void Setzen(bool an)
    {
        An = an;
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("spiel", "pause_bei_gefahr", an);
        datei.Save(Pfad);
    }
}
