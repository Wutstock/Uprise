using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Einstellungen;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Ergebnis eines Speicher- oder Ladeversuchs mit Text fuer die Meldungszeile.</summary>
internal readonly record struct Dateiergebnis(bool Ok, string Text);

/// <summary>Ein Spielstand im Ordner: Datei, Art, Anzeigename und wann er gespeichert wurde.</summary>
internal sealed record Spielstandeintrag(string Pfad, Spielstandart Art, string Name, DateTime Zeit);

/// <summary>
/// Spielstaende als Dateien im Ordner „saves“ (Norman 11.12.2026, T-116/T-117/T-118): beliebig viele mit Namen, dazu
/// Schnellspeicher (F5), automatisch gespeichert und je Spiel im Fundament-Modus eine eigene Datei. Das Format selbst
/// kennt der Kern (<see cref="Spielstand"/>); hier geht es nur um Dateien und Fehler.
/// </summary>
internal sealed class Spielstandablage
{
    /// <summary>Ordner; die Eingabeprobe nutzt einen eigenen, damit Normans Staende bleiben.</summary>
    public string Ordner { get; set; } = "user://saves";

    /// <summary>Name, unter dem zuletzt selbst gespeichert oder geladen wurde (Strg+S speichert wieder dorthin).</summary>
    public string? AktuellerName { get; private set; }

    private string Global(string datei) => Path.Combine(ProjectSettings.GlobalizePath(Ordner), datei);

    /// <summary>Alle Staende, der neueste zuerst.</summary>
    public IReadOnlyList<Spielstandeintrag> Liste()
    {
        string ordner = ProjectSettings.GlobalizePath(Ordner);
        if (!Directory.Exists(ordner)) return Array.Empty<Spielstandeintrag>();
        return Directory.GetFiles(ordner, "*" + Spielstandname.Endung)
            .Select(p =>
            {
                var (art, name) = Spielstandname.Lesen(Path.GetFileName(p));
                return new Spielstandeintrag(p, art, name, File.GetLastWriteTime(p));
            })
            .OrderByDescending(e => e.Zeit)
            .ToList();
    }

    public bool Vorhanden => Liste().Count > 0;

    public bool Gibt(string name) => File.Exists(Global(Spielstandname.Dateiname(name)));

    /// <summary>Eigener Stand mit Namen (T-116); gleicher Name ueberschreibt.</summary>
    public Dateiergebnis Speichern(Spielwelt welt, string name)
    {
        if (welt.FundamentModus) return new(false, T("Im Fundament-Modus speichert das Spiel selbst."));
        var e = Schreiben(welt, Spielstandname.Dateiname(name), T("Gespeichert als „{0}“.", Spielstandname.Lesen(Spielstandname.Dateiname(name)).Name));
        if (e.Ok) AktuellerName = name;
        return e;
    }

    /// <summary>F5 (T-117).</summary>
    public Dateiergebnis Schnellspeichern(Spielwelt welt) => welt.FundamentModus
        ? new(false, T("Im Fundament-Modus speichert das Spiel selbst."))
        : Schreiben(welt, Spielstandname.Schnell + Spielstandname.Endung, T("Schnell gespeichert (F5)."));

    /// <summary>Automatisch (T-117); im Fundament-Modus in die eine Datei des Spiels (T-118).</summary>
    public Dateiergebnis Automatisch(Spielwelt welt) => welt.FundamentModus
        ? Schreiben(welt, Spielstandname.FundamentDatei(welt.Hotelname), T("Automatisch gespeichert."))
        : Schreiben(welt, Spielstandname.Automatisch + Spielstandname.Endung, T("Automatisch gespeichert."));

    public Dateiergebnis Laden(Spielwelt welt, Spielstandeintrag eintrag)
    {
        try
        {
            if (!File.Exists(eintrag.Pfad)) return new(false, T("Diesen Spielstand gibt es nicht mehr."));
            Spielstand.Laden(welt, File.ReadAllText(eintrag.Pfad));
            AktuellerName = eintrag.Art == Spielstandart.Eigener ? eintrag.Name : null;
            return new(true, T("„{0}“ geladen.", eintrag.Name));
        }
        catch (SpielstandFehler ex)
        {
            return new(false, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, T("Laden ging nicht: {0}", ex.Message));
        }
    }

    /// <summary>Nach Neues Spiel oder Sandkasten gibt es noch keinen Namen.</summary>
    public void NamenVergessen() => AktuellerName = null;

    private Dateiergebnis Schreiben(Spielwelt welt, string datei, string ok)
    {
        try
        {
            string pfad = Global(datei);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            File.WriteAllText(pfad, Spielstand.Speichern(welt));
            return new(true, ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, T("Speichern ging nicht: {0}", ex.Message));
        }
    }
}
