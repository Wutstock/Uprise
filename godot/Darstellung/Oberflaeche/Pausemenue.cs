using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>Pause-Menue mit Esc (Bauplan 0.4, Abschnitt 14): Weiter · Speichern … · Laden … (mit Namen, T-116) · Optionen · Hauptmenü. Die Zeit steht, solange es offen ist.</summary>
public partial class Pausemenue : Menue
{
    public event Action? WeiterGedrueckt;
    public event Action? SpeichernGedrueckt;
    public event Action? LadenGedrueckt;
    public event Action? HauptmenueGedrueckt;
    public event Action? OptionenGedrueckt;

    public Pausemenue() : base(T("Pause"), 0.35f)
    {
        Weiter = Eintrag(T("Weiter"), T("Zurück ins Spiel (Esc)"), () => WeiterGedrueckt?.Invoke());
        Speichern = Eintrag(T("Speichern …"), T("Spielstand mit Namen speichern (Strg+S: unter dem letzten Namen, F9: schnell)"), () => SpeichernGedrueckt?.Invoke());
        Laden = Eintrag(T("Laden …"), T("Einen gespeicherten Stand auswählen und laden"), () => LadenGedrueckt?.Invoke());
        Optionen = Eintrag(T("Optionen"), T("Anzeige, Grafik, Spiel und Ton einstellen"), () => OptionenGedrueckt?.Invoke());
        Hauptmenue = Eintrag(T("Hauptmenü"), T("Zurück ins Hauptmenü. Nicht gespeicherter Fortschritt geht verloren."), () => HauptmenueGedrueckt?.Invoke());
        // Spielversion (Norman 22.12.2026): damit Testbilder einem Stand zugeordnet werden können.
        Version = new Label { Text = Uprise.Core.Spielversion.Aktuell().Text, HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(1, 1, 1, 0.6f) };
        Version.AddThemeFontSizeOverride("font_size", 13);
        Hinzufuegen(Version);
    }

    internal Button Weiter { get; }

    internal Label Version { get; }

    internal Button Hauptmenue { get; }

    internal Button Optionen { get; }

    internal Button Laden { get; }

    internal Button Speichern { get; }

    /// <summary>Im Fundament-Modus (T-118) gibt es kein eigenes Speichern und Laden; die Knöpfe sagen warum.</summary>
    public void Fundament(bool an)
    {
        Speichern.Disabled = an;
        Laden.Disabled = an;
        string grund = T("Fundament-Modus: Das Spiel speichert selbst, Laden gibt es nicht. Jede Entscheidung bleibt stehen.");
        Speichern.TooltipText = an ? grund : T("Spielstand mit Namen speichern (Strg+S: unter dem letzten Namen, F9: schnell)");
        Laden.TooltipText = an ? grund : T("Einen gespeicherten Stand auswählen und laden");
    }
}
