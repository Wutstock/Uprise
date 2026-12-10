using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>Pause-Menue mit Esc (Bauplan 0.4, Abschnitt 14): Weiter · Speichern · Laden · Optionen · Hauptmenü. Die Zeit steht, solange es offen ist.</summary>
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
        Eintrag(T("Speichern"), T("Spiel speichern (Strg+S)"), () => SpeichernGedrueckt?.Invoke());
        Laden = Eintrag(T("Laden"), T("Gespeicherten Stand laden"), () => LadenGedrueckt?.Invoke());
        Optionen = Eintrag(T("Optionen"), T("Anzeige, Grafik, Spiel und Ton einstellen"), () => OptionenGedrueckt?.Invoke());
        Hauptmenue = Eintrag(T("Hauptmenü"), T("Zurück ins Hauptmenü. Nicht gespeicherter Fortschritt geht verloren."), () => HauptmenueGedrueckt?.Invoke());
    }

    internal Button Weiter { get; }

    internal Button Hauptmenue { get; }

    internal Button Optionen { get; }

    internal Button Laden { get; }
}
