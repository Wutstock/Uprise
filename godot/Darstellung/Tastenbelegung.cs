using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Alle Tasten des Spiels an einer Stelle, als Aktionen der Godot-Eingabetabelle (InputMap, Code-Richtlinie 5).
/// Der Code fragt nur Aktionen ab („statik_ansicht“), nie Tasten. So lassen sich Tasten spaeter in den
/// Einstellungen umbelegen, ohne Code zu aendern. Belegung nach UI-Konzept v0.4; Norman 11.12.2026 (Test 0.6, T-108): 1–3 Tempo, ^ Pause, Q Ansichten, E Baumenü.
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
    public const string Baumenue = "baumenue";

    /// <summary>Taste nach ihrem Platz auf der Tastatur (^ links neben der 1 liegt je nach Sprache anders beschriftet).</summary>
    private const bool Platz = true;

    private static readonly (string Aktion, Key Taste, bool Strg, bool NachPlatz)[] Standard =
    {
        (Rueckgaengig, Key.Z, true, false),
        (Wiederholen, Key.Y, true, false),
        (Speichern, Key.S, true, false),
        (Abreissen, Key.Delete, false, false),
        (StatikAnsicht, Key.Q, false, false),
        (Verformung, Key.V, false, false),
        (ZurMeldung, Key.Space, false, false),
        (Pause, Key.Quoteleft, false, Platz),
        (Baumenue, Key.E, false, false),
        (Tempo1, Key.Key1, false, false),
        (Tempo2, Key.Key2, false, false),
        (Tempo4, Key.Key3, false, false),
        (Abbrechen, Key.Escape, false, false),
        (Verwaltung, Key.O, false, false),
        (Forschung, Key.R, false, false),
        (Karte, Key.M, false, false),
        (Vollbild, Key.F11, false, false),
        (KameraLinks, Key.A, false, false), (KameraLinks, Key.Left, false, false),
        (KameraRechts, Key.D, false, false), (KameraRechts, Key.Right, false, false),
        (KameraHoch, Key.W, false, false), (KameraHoch, Key.Up, false, false),
        (KameraRunter, Key.S, false, false), (KameraRunter, Key.Down, false, false),
    };

    /// <summary>Traegt die Standardbelegung ein, soweit eine Aktion noch keine Tasten hat (einmal beim Start).</summary>
    public static void Eintragen()
    {
        foreach (var gruppe in Standard.GroupBy(s => s.Aktion))
        {
            if (!InputMap.HasAction(gruppe.Key)) InputMap.AddAction(gruppe.Key);
            if (InputMap.ActionGetEvents(gruppe.Key).Count > 0) continue;
            foreach (var (_, taste, strg, platz) in gruppe)
                InputMap.ActionAddEvent(gruppe.Key, platz
                    ? new InputEventKey { PhysicalKeycode = taste, CtrlPressed = strg }
                    : new InputEventKey { Keycode = taste, CtrlPressed = strg });
        }
    }

    /// <summary>Beschriftung der ersten Taste einer Aktion („Q“, „^“), für Hilfetexte; folgt einer späteren Umbelegung.</summary>
    public static string Name(string aktion)
    {
        if (!InputMap.HasAction(aktion)) Eintragen();
        if (!InputMap.HasAction(aktion)) return "?";
        foreach (var e in InputMap.ActionGetEvents(aktion))
            if (e is InputEventKey k)
            {
                var taste = k.Keycode != Key.None ? k.Keycode : DisplayServer.KeyboardGetLabelFromPhysical(k.PhysicalKeycode);
                string name = OS.GetKeycodeString(taste);
                return taste == Key.Asciicircum || name == "QuoteLeft" ? "^" : name;
            }
        return "?";
    }
}
