using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Geld;

namespace Uprise.Darstellung;

/// <summary>
/// Hauptmenue (Bauplan 0.4, Abschnitt 14; UI-Konzept 2): Weiterspielen · Neues Spiel · Sandkasten · Optionen · Beenden.
/// Mit einem Speicherplatz (OF-056) ist „Laden“ dasselbe wie „Weiterspielen“ und steht deshalb nur einmal da.
/// </summary>
public partial class Hauptmenue : Menue
{
    private readonly Button _weiter;
    private readonly Button _groesse;
    private readonly OptionButton _grad = new() { CustomMinimumSize = new Vector2(0, 32) };
    private readonly IReadOnlyList<Schwierigkeit> _grade;

    public event Action? WeiterspielenGedrueckt;
    public event Action? NeuesSpielGedrueckt;
    public event Action? SandkastenGedrueckt;
    public event Action? BeendenGedrueckt;
    public event Action? GroesseGedrueckt;
    public event Action? SchriftGedrueckt;

    public Hauptmenue() : base("Uprise", 0.55f)
    {
        Untertitel = T("Check-in to Skyline");
        _weiter = Eintrag(T("Weiterspielen"), T("Den gespeicherten Stand laden"), () => WeiterspielenGedrueckt?.Invoke());
        (_grade, var standard) = Schwierigkeit.Katalog();
        foreach (var g in _grade) _grad.AddItem(T("Schwierigkeit: {0}", g.Name));
        _grad.Select(_grade.ToList().IndexOf(standard));
        _grad.TooltipText = T("Entspannt: 4.500 € Start, ohne Pleite. Normal: 3.000 €, Pleite nach 7 Tagen im Minus.\nAnspruchsvoll: 1.800 €, Pleite nach 4 Tagen.");
        Hinzufuegen(_grad);
        NeuesSpiel = Eintrag(T("Neues Spiel"), T("Mit dem alten Holzmotel anfangen: Frühling, Tag 1"), () => NeuesSpielGedrueckt?.Invoke());
        Sandkasten = Eintrag(T("Sandkasten"), T("Frei bauen ohne Geld, mit Beispielbauten zum Ausprobieren der Statik"), () => SandkastenGedrueckt?.Invoke());
        _groesse = Eintrag(T("Oberflächengröße: {0} %", 100), T("Größer oder kleiner: Schrift, Knöpfe und Bild. Wächst schon von selbst mit dem Bildschirm mit (bei 4K doppelt so groß)."), () => GroesseGedrueckt?.Invoke());
        _schrift = Eintrag(T("Schriftgröße: {0} %", 100), T("Nur die Texte kleiner oder größer, Knöpfe und Bild bleiben. Das Spielfeld zoomst du mit dem Mausrad."), () => SchriftGedrueckt?.Invoke());
        var optionen = Eintrag(T("Optionen"), T("Kommt mit einer späteren Fassung (Auto-Bremse, Währung)"), () => { });
        optionen.Disabled = true;
        Eintrag(T("Beenden"), T("Spiel beenden"), () => BeendenGedrueckt?.Invoke());
    }

    internal Button NeuesSpiel { get; }

    /// <summary>Gewaehlter Schwierigkeitsgrad fuer „Neues Spiel“ (Zahlenpaket 12).</summary>
    public Schwierigkeit Schwierigkeit => _grade[Math.Max(0, _grad.Selected)];

    internal Button Sandkasten { get; }

    private readonly Button _schrift;

    internal Button Schrift => _schrift;

    public void SchriftAnzeigen(string text) => _schrift.Text = text;

    public void GroesseAnzeigen(string text) => _groesse.Text = text;

    /// <summary>Menue zeigen; „Weiterspielen“ nur, wenn es einen gespeicherten Stand gibt.</summary>
    public void Zeigen(bool spielstandDa)
    {
        _weiter.Disabled = !spielstandDa;
        Visible = true;
    }
}
