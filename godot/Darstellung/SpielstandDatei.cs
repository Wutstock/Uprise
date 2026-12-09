using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Ergebnis eines Speicher- oder Ladeversuchs mit Text fuer die Meldungszeile.</summary>
internal readonly record struct Dateiergebnis(bool Ok, string Text);

/// <summary>
/// Liest und schreibt den Spielstand als Datei (ein Speicherplatz, OF-056).
/// Das Format selbst kennt der Kern (<see cref="Spielstand"/>); hier geht es nur um Datei und Fehler.
/// </summary>
internal sealed class SpielstandDatei
{
    /// <summary>Speicherort; die Eingabeprobe nutzt eine eigene Datei, damit Normans Bau nicht ueberschrieben wird.</summary>
    public string Pfad { get; set; } = "user://saves/sandkasten.json";

    /// <summary>Gibt es schon einen gespeicherten Stand (fuer „Weiterspielen“)?</summary>
    public bool Vorhanden => File.Exists(ProjectSettings.GlobalizePath(Pfad));

    public Dateiergebnis Speichern(Spielwelt welt)
    {
        try
        {
            string pfad = ProjectSettings.GlobalizePath(Pfad);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            File.WriteAllText(pfad, Spielstand.Speichern(welt));
            return new(true, T("Gespeichert ({0} Bauteile).", welt.Bauwerk.Anzahl));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, T("Speichern ging nicht: {0}", ex.Message));
        }
    }

    public Dateiergebnis Laden(Spielwelt welt)
    {
        string pfad = ProjectSettings.GlobalizePath(Pfad);
        try
        {
            if (!File.Exists(pfad)) return new(false, T("Es gibt noch keinen gespeicherten Bau."));
            Spielstand.Laden(welt, File.ReadAllText(pfad));
            return new(true, T("Geladen ({0} Bauteile).", welt.Bauwerk.Anzahl));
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
}
