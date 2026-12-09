using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>Pause-Menue mit Esc (Bauplan 0.4, Abschnitt 14): Weiter · Speichern · Laden · Hauptmenü. Die Zeit steht, solange es offen ist.</summary>
public partial class Pausemenue : Menue
{
    public event Action? WeiterGedrueckt;
    public event Action? SpeichernGedrueckt;
    public event Action? LadenGedrueckt;
    public event Action? HauptmenueGedrueckt;
    public event Action? TippsGedrueckt;
    public event Action? GroesseGedrueckt;
    public event Action? SchriftGedrueckt;

    public Pausemenue() : base(T("Pause"), 0.35f)
    {
        Weiter = Eintrag(T("Weiter"), T("Zurück ins Spiel (Esc)"), () => WeiterGedrueckt?.Invoke());
        Eintrag(T("Speichern"), T("Spiel speichern (Strg+S)"), () => SpeichernGedrueckt?.Invoke());
        Laden = Eintrag(T("Laden"), T("Gespeicherten Stand laden"), () => LadenGedrueckt?.Invoke());
        Tipps = Eintrag(T("Tipps vom Hausmeister: an"), T("Tipp-Kärtchen ein- oder ausschalten"), () => TippsGedrueckt?.Invoke());
        Groesse = Eintrag(T("Oberflächengröße: {0} %", 100), T("Größer oder kleiner: Schrift, Knöpfe und Bild. Wächst schon von selbst mit dem Bildschirm mit (bei 4K doppelt so groß)."), () => GroesseGedrueckt?.Invoke());
        _schrift = Eintrag(T("Schriftgröße: {0} %", 100), T("Nur die Texte kleiner oder größer, Knöpfe und Bild bleiben. Das Spielfeld zoomst du mit dem Mausrad."), () => SchriftGedrueckt?.Invoke());
        Hauptmenue = Eintrag(T("Hauptmenü"), T("Zurück ins Hauptmenü. Nicht gespeicherter Fortschritt geht verloren."), () => HauptmenueGedrueckt?.Invoke());
    }

    internal Button Weiter { get; }

    internal Button Tipps { get; }

    public void TippsAnzeigen(bool an) => Tipps.Text = an ? T("Tipps vom Hausmeister: an") : T("Tipps vom Hausmeister: aus");

    internal Button Hauptmenue { get; }

    internal Button Groesse { get; }

    private readonly Button _schrift;

    internal Button Schrift => _schrift;

    public void SchriftAnzeigen(string text) => _schrift.Text = text;

    public void GroesseAnzeigen(string text) => Groesse.Text = text;

    internal Button Laden { get; }
}
