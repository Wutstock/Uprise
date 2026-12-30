using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Hauptmenue (Bauplan 0.4, Abschnitt 14; UI-Konzept 2): Weiterspielen · Neues Spiel · Sandkasten · Optionen (T-65) · Beenden.
/// Seit T-116 (11.12.2026) mit „Laden …“; die Einstellungen fürs neue Spiel stehen seit T-128 im <see cref="Neuesspielfenster"/>.
/// </summary>
public partial class Hauptmenue : Menue
{
    private readonly Button _weiter;

    public event Action? WeiterspielenGedrueckt;
    public event Action? NeuesSpielGedrueckt;
    public event Action? SandkastenGedrueckt;
    public event Action? BeendenGedrueckt;
    public event Action? OptionenGedrueckt;
    public event Action? LadenGedrueckt;

    public Hauptmenue() : base("Uprise", 0.55f)
    {
        Untertitel = T("Check-in to Skyline");
        _weiter = Eintrag(T("Weiterspielen"), T("Den zuletzt gespeicherten Stand laden"), () => WeiterspielenGedrueckt?.Invoke());
        Laden = Eintrag(T("Laden …"), T("Einen gespeicherten Stand auswählen"), () => LadenGedrueckt?.Invoke());
        NeuesSpiel = Eintrag(T("Neues Spiel …"), T("Schwierigkeit, Name des Hauses und Fundament-Modus wählen"), () => NeuesSpielGedrueckt?.Invoke());
        Sandkasten = Eintrag(T("Sandkasten"), T("Frei bauen ohne Geld, mit Beispielbauten zum Ausprobieren der Statik"), () => SandkastenGedrueckt?.Invoke());
        Optionen = Eintrag(T("Optionen"), T("Anzeige, Grafik, Spiel und Ton einstellen"), () => OptionenGedrueckt?.Invoke());
        Eintrag(T("Beenden"), T("Spiel beenden"), () => BeendenGedrueckt?.Invoke());
        Version = Versionszeile();
    }

    internal Label Version { get; }

    internal Button NeuesSpiel { get; }

    internal Button Laden { get; }

    internal Button Sandkasten { get; }

    internal Button Optionen { get; }

    /// <summary>Menue zeigen; „Weiterspielen“ nur, wenn es einen gespeicherten Stand gibt.</summary>
    public void Zeigen(bool spielstandDa)
    {
        _weiter.Disabled = !spielstandDa;
        Laden.Disabled = !spielstandDa;
        Visible = true;
    }
}
