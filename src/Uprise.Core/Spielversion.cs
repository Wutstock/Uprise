using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Welche Spielversion läuft (Norman 22.12.2026: im Esc-Menü anzeigen). Die Stufe steht in Daten/version.json,
/// Buildnummer, Datum und Commit schreibt der Exe-Bau in Daten/build.json. Ohne build.json ist es ein Entwicklerstand.</summary>
public sealed record Spielversion(string Stufe, int? Build = null, string? Datum = null, string? Commit = null)
{
    /// <summary>Kurzer Text für das Menü, z. B. „Version 0.9 · Build 812 vom 22.12.2026 (a1b2c3d)“.</summary>
    public string Text => Build is int b
        ? T("Version {0} · Build {1} vom {2} ({3})", Stufe, b, Datum ?? "?", Commit ?? "?")
        : T("Version {0} · Entwicklerstand", Stufe);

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
        new(v.Stufe ?? "?", b?.Build, b?.Datum, b?.Commit);

    public sealed class VersionDto { public string? Stufe { get; set; } }

    public sealed class BuildDto
    {
        public int? Build { get; set; }
        public string? Datum { get; set; }
        public string? Commit { get; set; }
    }
}
