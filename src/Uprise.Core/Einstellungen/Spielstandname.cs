using System.Text;

namespace Uprise.Core.Einstellungen;

/// <summary>Welche Art von Spielstand eine Datei ist (fuer Liste und Symbol).</summary>
public enum Spielstandart { Eigener, Schnell, Automatisch, Fundament }

/// <summary>
/// Spielstaende mit Namen (Norman 11.12.2026, T-116): aus dem Namen wird ein sicherer Dateiname und umgekehrt.
/// Feste Namen fuer Schnellspeichern (F5, T-117), automatisches Speichern und den Fundament-Modus (T-118).
/// </summary>
public static class Spielstandname
{
    public const int MaxZeichen = 40;
    public const string Endung = ".json";
    public const string Schnell = "schnellspeicher";
    public const string Automatisch = "autospeicher";
    private const string FundamentVorsilbe = "fundament_";

    /// <summary>Dateiname (ohne Ordner) fuer einen eigenen Spielstand; leere Namen heissen „spielstand“.</summary>
    public static string Dateiname(string name) => Sicher(name) + Endung;

    /// <summary>Die eine Datei eines Spiels im Fundament-Modus, nach dem Namen des Hauses.</summary>
    public static string FundamentDatei(string hotelname) => FundamentVorsilbe + Sicher(hotelname) + Endung;

    /// <summary>Art und Anzeigename zu einem Dateinamen.</summary>
    public static (Spielstandart Art, string Name) Lesen(string dateiname)
    {
        string stamm = dateiname.EndsWith(Endung, StringComparison.OrdinalIgnoreCase) ? dateiname[..^Endung.Length] : dateiname;
        if (stamm == Schnell) return (Spielstandart.Schnell, Texte.Sprache.T("Schnellspeicher (F5)"));
        if (stamm == Automatisch) return (Spielstandart.Automatisch, Texte.Sprache.T("Automatisch gespeichert"));
        if (stamm.StartsWith(FundamentVorsilbe)) return (Spielstandart.Fundament, stamm[FundamentVorsilbe.Length..].Replace('_', ' '));
        return (Spielstandart.Eigener, stamm.Replace('_', ' '));
    }

    private static string Sicher(string name)
    {
        var sb = new StringBuilder();
        foreach (char c in (name ?? "").Trim())
        {
            if (char.IsLetterOrDigit(c) || c == '-') sb.Append(c);
            else if (c is ' ' or '_' && sb.Length > 0 && sb[^1] != '_') sb.Append('_');
            if (sb.Length >= MaxZeichen) break;
        }
        string stamm = sb.ToString().Trim('_');
        if (stamm.Length == 0) stamm = "spielstand";
        // Feste Namen nicht ueberschreiben.
        if (stamm == Schnell || stamm == Automatisch || stamm.StartsWith(FundamentVorsilbe)) stamm = "mein_" + stamm;
        return stamm;
    }
}
