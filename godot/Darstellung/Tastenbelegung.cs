using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Alle Tasten des Spiels an einer Stelle, als Aktionen der Godot-Eingabetabelle (InputMap, Code-Richtlinie 5).
/// Der Code fragt nur Aktionen ab („statik_ansicht“), nie Tasten. So lassen sich Tasten spaeter in den
/// Einstellungen umbelegen, ohne Code zu aendern. Belegung nach UI-Konzept v0.4 und Norman 09.12.2026 (Q = Pause).
/// </summary>
internal static class Tastenbelegung
{
    public const string Rueckgaengig = "rueckgaengig";
    public const string Wiederholen = "wiederholen";
    public const string Speichern = "speichern";
    public const string Abreissen = "abreissen";
    public const string StatikAnsicht = "statik_ansicht";
    public const string Verformung = "verformung";
    public const string ZurMeldung = "zur_meldung";
    public const string Pause = "tempo_pause";
    public const string Tempo1 = "tempo_1";
    public const string Tempo2 = "tempo_2";
    public const string Tempo4 = "tempo_4";
    public const string Abbrechen = "abbrechen";
    public const string Verwaltung = "verwaltung";
    public const string Forschung = "forschung";
    public const string Karte = "karte";
    public const string Vollbild = "vollbild";
    public const string KameraLinks = "kamera_links";
    public const string KameraRechts = "kamera_rechts";
    public const string KameraHoch = "kamera_hoch";
    public const string KameraRunter = "kamera_runter";

    private static readonly (string Aktion, Key Taste, bool Strg)[] Standard =
    {
        (Rueckgaengig, Key.Z, true),
        (Wiederholen, Key.Y, true),
        (Speichern, Key.S, true),
        (Abreissen, Key.Delete, false),
        (StatikAnsicht, Key.T, false),
        (Verformung, Key.V, false),
        (ZurMeldung, Key.Space, false),
        (Pause, Key.Q, false),
        (Tempo1, Key.Key1, false),
        (Tempo2, Key.Key2, false),
        (Tempo4, Key.Key3, false),
        (Abbrechen, Key.Escape, false),
        (Verwaltung, Key.O, false),
        (Forschung, Key.R, false),
        (Karte, Key.M, false),
        (Vollbild, Key.F11, false),
        (KameraLinks, Key.A, false), (KameraLinks, Key.Left, false),
        (KameraRechts, Key.D, false), (KameraRechts, Key.Right, false),
        (KameraHoch, Key.W, false), (KameraHoch, Key.Up, false),
        (KameraRunter, Key.S, false), (KameraRunter, Key.Down, false),
    };

    /// <summary>Traegt die Standardbelegung ein, soweit eine Aktion noch keine Tasten hat (einmal beim Start).</summary>
    public static void Eintragen()
    {
        foreach (var gruppe in Standard.GroupBy(s => s.Aktion))
        {
            if (!InputMap.HasAction(gruppe.Key)) InputMap.AddAction(gruppe.Key);
            if (InputMap.ActionGetEvents(gruppe.Key).Count > 0) continue;
            foreach (var (_, taste, strg) in gruppe)
                InputMap.ActionAddEvent(gruppe.Key, new InputEventKey { Keycode = taste, CtrlPressed = strg });
        }
    }
}
