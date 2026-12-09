using Godot;
using Uprise.Core;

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

    public Dateiergebnis Speichern(Bauwerk bauwerk)
    {
        try
        {
            string pfad = ProjectSettings.GlobalizePath(Pfad);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            File.WriteAllText(pfad, Spielstand.Speichern(bauwerk));
            return new(true, $"Gespeichert ({bauwerk.Anzahl} Bauteile).");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, "Speichern ging nicht: " + ex.Message);
        }
    }

    public Dateiergebnis Laden(Bauwerk bauwerk)
    {
        string pfad = ProjectSettings.GlobalizePath(Pfad);
        try
        {
            if (!File.Exists(pfad)) return new(false, "Es gibt noch keinen gespeicherten Bau.");
            Spielstand.Laden(bauwerk, File.ReadAllText(pfad));
            return new(true, $"Geladen ({bauwerk.Anzahl} Bauteile).");
        }
        catch (SpielstandFehler ex)
        {
            return new(false, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, "Laden ging nicht: " + ex.Message);
        }
    }
}
