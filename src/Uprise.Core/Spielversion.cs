using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Welche Spielversion läuft (Norman 22.12.2026: im Esc-Menü anzeigen). Die Nummer steht nur in Daten/version.json (Regel: docs/Versionen.md),
/// Buildnummer, Datum und Commit schreibt der Exe-Bau in Daten/build.json. Ohne build.json ist es ein Entwicklerstand.</summary>
public sealed record Spielversion(string Nummer, int? Build = null, string? Datum = null, string? Commit = null)
{
    /// <summary>Kurzer Text für das Menü, z. B. „Version 0.9.1 · Build 812 vom 22.12.2026 (a1b2c3d)“.</summary>
    public string Text => Build is int b
        ? T("Version {0} · Build {1} vom {2} ({3})", Nummer, b, Datum ?? "?", Commit ?? "?")
        : T("Version {0} · Entwicklerstand", Nummer);

    /// <summary>Nummer in der Windows-Schreibweise für die Exe: „0.10.0-beta“ wird „0.10.0.0“.</summary>
    public string Exenummer => Nummer.Split('-')[0] + ".0";

    /// <summary>Liest die eingebauten Dateien; build.json darf fehlen.</summary>
    public static Spielversion Aktuell()
    {
        var v = Datenquelle.Json<VersionDto>(Datenquelle.Text("version.json"));
        BuildDto? b = null;
        try { b = Datenquelle.Json<BuildDto>(Datenquelle.Text("build.json")); }
        catch (InvalidOperationException) { }
        return Lesen(v, b);
    }

    public static Spielversion Lesen(VersionDto v, BuildDto? b) =>
        new(v.Nummer ?? "?", b?.Build, b?.Datum, b?.Commit);

    public sealed class VersionDto { public string? Nummer { get; set; } }

    public sealed class BuildDto
    {
        public int? Build { get; set; }
        public string? Datum { get; set; }
        public string? Commit { get; set; }
    }
}
