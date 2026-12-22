using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Einstellungen;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Ergebnis eines Speicher- oder Ladeversuchs mit Text fuer die Meldungszeile.</summary>
internal readonly record struct Dateiergebnis(bool Ok, string Text);

/// <summary>
/// Ein Spielstand: Datei, Art, Anzeigename, wann er gespeichert wurde und zu welchem Spiel er gehoert
/// (<paramref name="Gruppe"/> = Ordnername, leer bei alten Staenden ohne Ordner).
/// </summary>
internal sealed record Spielstandeintrag(string Pfad, Spielstandart Art, string Name, DateTime Zeit, string Gruppe = "")
{
    /// <summary>Ueberschrift der Gruppe im Fenster.</summary>
    public string Spiel => Gruppe.Length == 0 ? T("Ältere Spielstände") : Spielstandname.Spielname(Gruppe);
}

/// <summary>
/// Spielstaende als Dateien (Norman 11.12.2026, T-116–T-118, zweiter Test T-129–T-131): je Spiel ein Ordner unter
/// „saves“, darin eigene Staende mit Namen, Schnellspeicher (F9), drei Autosaves reihum und im Fundament-Modus die eine
/// Datei des Spiels. Das Format selbst kennt der Kern (<see cref="Spielstand"/>); hier geht es nur um Dateien und Fehler.
/// </summary>
internal sealed class Spielstandablage
{
    /// <summary>Ordner; die Eingabeprobe nutzt einen eigenen, damit Normans Staende bleiben.</summary>
    public string Ordner { get; set; } = "user://saves";

    /// <summary>Name, unter dem zuletzt selbst gespeichert oder geladen wurde (Strg+S speichert wieder dorthin).</summary>
    public string? AktuellerName { get; private set; }

    private string Wurzel => ProjectSettings.GlobalizePath(Ordner);

    /// <summary>Ordnername des laufenden Spiels.</summary>
    public static string Gruppe(Spielwelt welt) =>
        Spielstandname.Ordner(welt.Art == Spielart.Motel ? welt.Hotelname : T("Sandkasten"), welt.SpielKennung);

    private string Pfad(Spielwelt welt, string datei) => Path.Combine(Wurzel, Gruppe(welt), datei);

    /// <summary>Alle Staende, der neueste zuerst.</summary>
    public IReadOnlyList<Spielstandeintrag> Liste()
    {
        if (!Directory.Exists(Wurzel)) return Array.Empty<Spielstandeintrag>();
        var alle = new List<Spielstandeintrag>();
        Sammeln(Wurzel, "", alle);
        foreach (var ordner in Directory.GetDirectories(Wurzel)) Sammeln(ordner, Path.GetFileName(ordner), alle);
        return alle.OrderByDescending(e => e.Zeit).ToList();
    }

    private static void Sammeln(string ordner, string gruppe, List<Spielstandeintrag> alle)
    {
        foreach (var p in Directory.GetFiles(ordner, "*" + Spielstandname.Endung))
        {
            var (art, name) = Spielstandname.Lesen(Path.GetFileName(p));
            alle.Add(new Spielstandeintrag(p, art, name, File.GetLastWriteTime(p), gruppe));
        }
    }

    public bool Vorhanden => Liste().Count > 0;

    /// <summary>Gibt es im laufenden Spiel schon einen Stand mit diesem Namen (T-129: dann erst fragen)?</summary>
    public bool Gibt(Spielwelt welt, string name) => File.Exists(Pfad(welt, Spielstandname.Dateiname(name)));

    /// <summary>Eigener Stand mit Namen (T-116); gleicher Name ueberschreibt (das Fenster fragt vorher, T-129).</summary>
    public Dateiergebnis Speichern(Spielwelt welt, string name)
    {
        if (welt.FundamentModus) return new(false, T("Im Fundament-Modus speichert das Spiel selbst."));
        string datei = Spielstandname.Dateiname(name);
        var e = Schreiben(Pfad(welt, datei), welt, T("Gespeichert als „{0}“.", Spielstandname.Lesen(datei).Name));
        if (e.Ok) AktuellerName = name;
        return e;
    }

    /// <summary>F9 (T-117).</summary>
    public Dateiergebnis Schnellspeichern(Spielwelt welt) => welt.FundamentModus
        ? new(false, T("Im Fundament-Modus speichert das Spiel selbst."))
        : Schreiben(Pfad(welt, Spielstandname.SchnellDatei), welt, T("Schnell gespeichert ({0}).", Tastenbelegung.Name(Tastenbelegung.Schnellspeichern)));

    /// <summary>
    /// Automatisch (T-117): reihum in drei Plaetze, der aelteste wird ueberschrieben (T-130); im Fundament-Modus in die
    /// eine Datei des Spiels (T-118).
    /// </summary>
    public Dateiergebnis Automatisch(Spielwelt welt)
    {
        if (welt.FundamentModus) return Schreiben(Pfad(welt, Spielstandname.FundamentDatei), welt, T("Automatisch gespeichert."));
        var zeiten = Enumerable.Range(0, Spielstandname.AutoAnzahl)
            .Select(i => Pfad(welt, Spielstandname.AutoDatei(i)))
            .Select(p => File.Exists(p) ? File.GetLastWriteTime(p) : (DateTime?)null)
            .ToList();
        return Schreiben(Pfad(welt, Spielstandname.AutoDatei(Spielstandname.AutoPlatz(zeiten))), welt, T("Automatisch gespeichert."));
    }

    public Dateiergebnis Laden(Spielwelt welt, Spielstandeintrag eintrag)
    {
        try
        {
            if (!File.Exists(eintrag.Pfad)) return new(false, T("Diesen Spielstand gibt es nicht mehr."));
            // Code-Prüfung D-01: Ist die Datei kaputt (Absturz beim Speichern), den vorigen Stand (.bak) laden.
            var (text, ausSicherung) = SichereDatei.Lesen(eintrag.Pfad, t => Spielstand.Laden(welt, t));
            AktuellerName = eintrag.Art == Spielstandart.Eigener ? eintrag.Name : null;
            return new(true, ausSicherung
                ? T("„{0}“ war beschädigt. Der vorige Stand wurde geladen.", eintrag.Name)
                : T("„{0}“ geladen.", eintrag.Name));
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

    private static Dateiergebnis Schreiben(string pfad, Spielwelt welt, string ok)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            SichereDatei.Schreiben(pfad, Spielstand.Speichern(welt)); // Code-Prüfung D-01: Absturz zerstört den alten Stand nicht
            return new(true, ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(false, T("Speichern ging nicht: {0}", ex.Message));
        }
    }
}
