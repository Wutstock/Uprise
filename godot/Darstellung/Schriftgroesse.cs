using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

namespace Uprise.Darstellung;

/// <summary>
/// Regler „Schriftgröße“ in den Optionen (T-65) (Norman 09.12.2026, R5-2, T-39): nur die Texte kleiner oder größer,
/// unabhängig von der Oberflächengröße (<see cref="Oberflaechengroesse"/>). Steht wie diese in der Einstellungsdatei des
/// Spielers, nicht im Spielstand. Regel in <see cref="Schriftmassstab"/>.
/// </summary>
internal sealed class Schriftgroesse
{
    private const string Pfad = "user://einstellungen.cfg";
    /// <summary>Godots eingebaute Grundschrift in Punkt (Texte ohne eigene Größe).</summary>
    private const int GrundPunkt = 16;
    private readonly Oberflaeche _ui;
    /// <summary>Gemeinsames Thema der obersten Bausteine (eine CanvasLayer gibt kein Thema weiter).</summary>
    private static readonly Theme Thema = new();

    public Schriftgroesse(Oberflaeche ui)
    {
        _ui = ui;
        Regler = Laden();
        _ui.Optionen.SchriftGeaendert += Setzen;
        Anwenden();
    }

    /// <summary>Die Schrift hat sich geändert: selbst gezeichnete Texte (Spielfeld, Karte) neu zeichnen.</summary>
    public event Action? Geaendert;

    /// <summary>Reglerstufe in Prozent.</summary>
    public int Regler { get; private set; }

    private void Setzen(int prozent)
    {
        if (Schriftmassstab.Gueltig(prozent) == Regler) return;
        Regler = Schriftmassstab.Gueltig(prozent);
        Speichern();
        Anwenden();
        Geaendert?.Invoke();
    }

    private void Anwenden()
    {
        UiBaukasten.SchriftRegler = Regler;
        ThemeDB.FallbackFontSize = UiBaukasten.Schrift(GrundPunkt);
        // T-55: Die Ersatzgroesse wirkt nur beim Start. Texte ohne eigene Groesse (Legende, Baufirma, Listen) folgen dem
        // Regler ueber ein eigenes Thema an der Oberflaeche.
        Thema.DefaultFont = Stilthema.Textschrift;
        Thema.DefaultFontSize = Stilthema.Stil.Groesse(UiBaukasten.Schrift(GrundPunkt));
        Stilthema.SchriftAnwenden(UiBaukasten.Schrift(GrundPunkt));
        foreach (var kind in _ui.GetChildren())
            if (kind is Control c && c.Theme is null) c.Theme = Thema;
        UiBaukasten.SchriftenAuffrischen(_ui);
        _ui.PropagateNotification((int)Control.NotificationThemeChanged);
        _ui.Optionen.SchriftAnzeigen(Regler);
    }

    private static int Laden()
    {
        var datei = new ConfigFile();
        return datei.Load(Pfad) == Error.Ok
            ? Schriftmassstab.Gueltig((int)datei.GetValue("schrift", "regler", Schriftmassstab.Standard))
            : Schriftmassstab.Standard;
    }

    private void Speichern()
    {
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen (Oberflächengröße) behalten
        datei.SetValue("schrift", "regler", Regler);
        datei.Save(Pfad);
    }
}
