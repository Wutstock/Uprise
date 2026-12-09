using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

namespace Uprise.Darstellung;

/// <summary>
/// Stellt ein, wie groß Oberfläche und Bild auf dem Bildschirm erscheinen (T-25, Norman 09.12.2026): wächst mit der
/// Fenstergröße mit (Regel in <see cref="Oberflaechenmassstab"/>), dazu der Regler „Oberflächengröße“ im Pause- und
/// Hauptmenü. Der Regler steht in einer eigenen Datei des Spielers, nicht im Spielstand.
/// </summary>
internal sealed class Oberflaechengroesse
{
    private const string Pfad = "user://einstellungen.cfg";
    private readonly Window _fenster;
    private readonly Oberflaeche _ui;
    private bool _aktiv;

    public Oberflaechengroesse(Window fenster, Oberflaeche ui)
    {
        _fenster = fenster;
        _ui = ui;
        Regler = Laden();
        _ui.Pausemenue.GroesseGedrueckt += Weiter;
        _ui.Hauptmenue.GroesseGedrueckt += Weiter;
        Beschriften();
    }

    /// <summary>Der sichtbare Ausschnitt hat sich geaendert: Spielflaeche neu zeichnen.</summary>
    public event Action? Geaendert;

    /// <summary>Reglerstufe in Prozent (75, 100, 125, 150).</summary>
    public int Regler { get; private set; }

    /// <summary>Ab jetzt mit der Fenstergröße mitwachsen (nur für Spieler; die Prüfhilfen bleiben bei 1:1).</summary>
    public void Anwenden()
    {
        if (!_aktiv) _fenster.SizeChanged += Einstellen;
        _aktiv = true;
        Einstellen();
    }

    private void Weiter()
    {
        Regler = Oberflaechenmassstab.Naechste(Regler);
        Speichern();
        Beschriften();
        if (_aktiv) Einstellen();
    }

    /// <summary>Grundgröße = echte Fenstergröße, darauf der Maßstab: Das Spiel sieht dann ein entsprechend kleineres Bild
    /// und zeichnet alles größer.</summary>
    private void Einstellen()
    {
        var groesse = _fenster.Size;
        float faktor = (float)Oberflaechenmassstab.Gesamt(groesse.X, groesse.Y, Regler);
        _fenster.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
        _fenster.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
        if (_fenster.ContentScaleSize != groesse) _fenster.ContentScaleSize = groesse;
        if (!Mathf.IsEqualApprox(_fenster.ContentScaleFactor, faktor)) _fenster.ContentScaleFactor = faktor;
        Geaendert?.Invoke();
    }

    private void Beschriften()
    {
        string text = T("Oberflächengröße: {0} %", Regler);
        _ui.Pausemenue.GroesseAnzeigen(text);
        _ui.Hauptmenue.GroesseAnzeigen(text);
    }

    private static int Laden()
    {
        var datei = new ConfigFile();
        return datei.Load(Pfad) == Error.Ok
            ? Oberflaechenmassstab.Gueltig((int)datei.GetValue("oberflaeche", "regler", Oberflaechenmassstab.Standard))
            : Oberflaechenmassstab.Standard;
    }

    private void Speichern()
    {
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen in der Datei behalten
        datei.SetValue("oberflaeche", "regler", Regler);
        datei.Save(Pfad);
    }
}
