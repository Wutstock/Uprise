using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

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
    public const string Schnellspeichern = "schnellspeichern";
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
    public const string Uebersicht = "uebersicht";
    public const string Inventar = "inventar";

    /// <summary>Taste nach ihrem Platz auf der Tastatur (^ links neben der 1 liegt je nach Sprache anders beschriftet).</summary>
    private const bool Platz = true;

    private static readonly (string Aktion, Key Taste, bool Strg, bool NachPlatz)[] Standard =
    {
        (Rueckgaengig, Key.Z, true, false),
        (Wiederholen, Key.Y, true, false),
        (Speichern, Key.S, true, false),
        (Schnellspeichern, Key.F9, false, false),
        (Abreissen, Key.Delete, false, false),
        (StatikAnsicht, Key.Q, false, false),
        (Verformung, Key.V, false, false),
        (ZurMeldung, Key.Space, false, false),
        (Pause, Key.Quoteleft, false, Platz),
        // Norman 22.12.2026: Menüs auf den F-Tasten (F1 Firma, F2 Baumenü, F3 Karte), Schnellspeichern auf F9. Die alten
        // Buchstaben bleiben als zweite Taste (nicht umbelegbar, nur die erste Taste steht in den Optionen).
        (Verwaltung, Key.F1, false, false), (Verwaltung, Key.O, false, false),
        (Baumenue, Key.F2, false, false), (Baumenue, Key.E, false, false),
        (Karte, Key.F3, false, false), (Karte, Key.M, false, false),
        (Forschung, Key.F4, false, false), (Forschung, Key.R, false, false),
        (Uebersicht, Key.F5, false, false),
        (Inventar, Key.F6, false, false),
        (Tempo1, Key.Key1, false, false),
        (Tempo2, Key.Key2, false, false),
        (Tempo4, Key.Key3, false, false),
        (Abbrechen, Key.Escape, false, false),
        (Vollbild, Key.F11, false, false),
        (KameraLinks, Key.A, false, false), (KameraLinks, Key.Left, false, false),
        (KameraRechts, Key.D, false, false), (KameraRechts, Key.Right, false, false),
        (KameraHoch, Key.W, false, false), (KameraHoch, Key.Up, false, false),
        (KameraRunter, Key.S, false, false), (KameraRunter, Key.Down, false, false),
    };

    private const string Pfad = "user://tasten.cfg";

    /// <summary>Tasten, die nach ihrem Platz gelten (siehe <see cref="Platz"/>).</summary>
    private static readonly HashSet<Key> NachPlatzTasten = Standard.Where(s => s.NachPlatz).Select(s => s.Taste).ToHashSet();

    private static Tastenplan? _plan;

    /// <summary>Je Aktion die erste Taste, selbst belegbar (T-109); Esc bleibt fest.</summary>
    private static Tastenplan Plan => _plan ??= new Tastenplan(
        Standard.Select(s => (s.Aktion, new Tastenwahl((long)s.Taste, s.Strg))), new[] { Abbrechen });

    /// <summary>Was in den Optionen unter „Tasten“ steht, in dieser Reihenfolge (T-109).</summary>
    private static (string Aktion, string Name)[] Namen() => new[]
    {
        (Pause, T("Pause")), (Tempo1, T("Tempo 1")), (Tempo2, T("Tempo 2")), (Tempo4, T("Tempo 3")),
        (StatikAnsicht, T("Ansichten (antippen/halten)")), (Baumenue, T("Baumenü")), (ZurMeldung, T("Zur Meldung springen")),
        (Verwaltung, T("Firma / Verwaltung")), (Forschung, T("Forschung")), (Karte, T("Karte")),
        (Uebersicht, T("Übersicht rechts (Wird gebaut)")), (Inventar, T("Inventar (Funde)")),
        (Rueckgaengig, T("Rückgängig")), (Wiederholen, T("Wiederholen")), (Abreissen, T("Abreißen")),
        (Verformung, T("Verformung zeigen")), (Speichern, T("Speichern (letzter Name)")), (Schnellspeichern, T("Schnellspeichern")),
        (Vollbild, T("Vollbild")), (KameraLinks, T("Kamera links")), (KameraRechts, T("Kamera rechts")),
        (KameraHoch, T("Kamera hoch")), (KameraRunter, T("Kamera runter")), (Abbrechen, T("Menü / Abbrechen (fest)")),
    };

    /// <summary>Zeilen für die Optionen: Aktion, Name, Taste, fest?</summary>
    public static IReadOnlyList<(string Aktion, string Name, string Taste, bool Fest)> Liste() =>
        Namen().Select(n => (n.Aktion, n.Name, Name(n.Aktion), Plan.Fest(n.Aktion))).ToList();

    /// <summary>
    /// Neue erste Taste für eine Aktion (T-109); hatte eine andere Aktion die Taste, bekommt sie die alte (Tausch).
    /// Rückgabe: Text für die Meldungszeile.
    /// </summary>
    public static string Umbelegen(string aktion, InputEventKey taste)
    {
        var code = taste.Keycode != Key.None ? taste.Keycode : taste.PhysicalKeycode;
        var (ok, getauscht) = Plan.Umbelegen(aktion, new Tastenwahl((long)code, taste.CtrlPressed));
        if (!ok) return T("Diese Taste lässt sich nicht vergeben (Esc bleibt fürs Menü).");
        Anwenden(aktion);
        if (getauscht is not null) Anwenden(getauscht);
        Speichern_();
        string name = Namen().First(n => n.Aktion == aktion).Name;
        return getauscht is null
            ? T("{0}: jetzt {1}.", name, Name(aktion))
            : T("{0}: jetzt {1}. {2} hat dafür {3} bekommen.", name, Name(aktion), Namen().First(n => n.Aktion == getauscht).Name, Name(getauscht));
    }

    /// <summary>Alle Tasten wieder wie am Anfang.</summary>
    public static void Zuruecksetzen()
    {
        Plan.Zuruecksetzen();
        foreach (var a in Plan.Jetzt.Keys) Anwenden(a);
        Speichern_();
    }

    /// <summary>Erste Taste der Aktion in der Eingabetabelle ersetzen; weitere (z. B. Pfeiltasten) bleiben.</summary>
    private static void Anwenden(string aktion)
    {
        var wahl = Plan.Von(aktion);
        var key = (Key)wahl.Code;
        var neu = NachPlatzTasten.Contains(key)
            ? new InputEventKey { PhysicalKeycode = key, CtrlPressed = wahl.Strg }
            : new InputEventKey { Keycode = key, CtrlPressed = wahl.Strg };
        var rest = InputMap.ActionGetEvents(aktion).Skip(1).ToList();
        InputMap.ActionEraseEvents(aktion);
        InputMap.ActionAddEvent(aktion, neu);
        foreach (var e in rest) InputMap.ActionAddEvent(aktion, e);
    }

    /// <summary>Die Eingabeprobe belegt Tasten probeweise um, ohne Normans gespeicherte Tasten zu überschreiben.</summary>
    internal static bool Speichert { get; set; } = true;

    private static void Speichern_()
    {
        if (!Speichert) return;
        var datei = new ConfigFile();
        foreach (var (a, t) in Plan.Abweichungen()) datei.SetValue("tasten", a, new Godot.Collections.Array { t.Code, t.Strg });
        datei.Save(Pfad);
    }

    private static void GespeicherteLaden()
    {
        var datei = new ConfigFile();
        if (datei.Load(Pfad) != Error.Ok || !datei.HasSection("tasten")) return;
        var liste = new List<(string, Tastenwahl)>();
        foreach (string a in datei.GetSectionKeys("tasten"))
            if (datei.GetValue("tasten", a).AsGodotArray() is { Count: 2 } w) liste.Add((a, new Tastenwahl(w[0].AsInt64(), w[1].AsBool())));
        Plan.Uebernehmen(liste);
        foreach (var (a, _) in Plan.Abweichungen()) Anwenden(a);
    }

    /// <summary>Traegt die Standardbelegung ein, soweit eine Aktion noch keine Tasten hat (einmal beim Start), danach
    /// die selbst belegten Tasten aus der Einstellungsdatei (T-109).</summary>
    public static void Eintragen()
    {
        bool neu = false;
        foreach (var gruppe in Standard.GroupBy(s => s.Aktion))
        {
            if (!InputMap.HasAction(gruppe.Key)) InputMap.AddAction(gruppe.Key);
            if (InputMap.ActionGetEvents(gruppe.Key).Count > 0) continue;
            neu = true;
            foreach (var (_, taste, strg, platz) in gruppe)
                InputMap.ActionAddEvent(gruppe.Key, platz
                    ? new InputEventKey { PhysicalKeycode = taste, CtrlPressed = strg }
                    : new InputEventKey { Keycode = taste, CtrlPressed = strg });
        }
        if (neu) GespeicherteLaden();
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
                name = taste == Key.Asciicircum || name == "QuoteLeft" ? "^" : name;
                return k.CtrlPressed ? T("Strg+{0}", name) : name;
            }
        return "?";
    }
}
