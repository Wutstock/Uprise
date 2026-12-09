using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Hauptmenue (Bauplan 0.4, Abschnitt 14; UI-Konzept 2): Weiterspielen · Neues Spiel · Sandkasten · Optionen · Beenden.
/// Mit einem Speicherplatz (OF-056) ist „Laden“ dasselbe wie „Weiterspielen“ und steht deshalb nur einmal da.
/// </summary>
public partial class Hauptmenue : Menue
{
    private readonly Button _weiter;

    public event Action? WeiterspielenGedrueckt;
    public event Action? NeuesSpielGedrueckt;
    public event Action? SandkastenGedrueckt;
    public event Action? BeendenGedrueckt;

    public Hauptmenue() : base("Uprise", 0.55f)
    {
        Untertitel = T("Check-in to Skyline");
        _weiter = Eintrag(T("Weiterspielen"), T("Den gespeicherten Stand laden"), () => WeiterspielenGedrueckt?.Invoke());
        NeuesSpiel = Eintrag(T("Neues Spiel"), T("Mit dem alten Holzmotel anfangen: Frühling, Tag 1"), () => NeuesSpielGedrueckt?.Invoke());
        Sandkasten = Eintrag(T("Sandkasten"), T("Frei bauen ohne Geld, mit Beispielbauten zum Ausprobieren der Statik"), () => SandkastenGedrueckt?.Invoke());
        var optionen = Eintrag(T("Optionen"), T("Kommt mit einer späteren Fassung (Auto-Bremse, Währung)"), () => { });
        optionen.Disabled = true;
        Eintrag(T("Beenden"), T("Spiel beenden"), () => BeendenGedrueckt?.Invoke());
    }

    internal Button NeuesSpiel { get; }

    internal Button Sandkasten { get; }

    /// <summary>Menue zeigen; „Weiterspielen“ nur, wenn es einen gespeicherten Stand gibt.</summary>
    public void Zeigen(bool spielstandDa)
    {
        _weiter.Disabled = !spielstandDa;
        Visible = true;
    }
}
