using System.Text;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Einstellungen;

/// <summary>Welche Art von Spielstand eine Datei ist (fuer Liste und Symbol).</summary>
public enum Spielstandart { Eigener, Schnell, Automatisch, Fundament }

/// <summary>
/// Ordnung der Spielstaende (Norman 11.12.2026, T-116, zweiter Test T-129–T-131): je Spiel ein Ordner (Name des Hauses
/// und eine kurze Kennung), darin die eigenen Staende mit Namen, der Schnellspeicher (F5), drei automatische, die sich
/// reihum ueberschreiben, und im Fundament-Modus die eine Datei des Spiels.
/// </summary>
public static class Spielstandname
{
    public const int MaxZeichen = 40;
    public const string Endung = ".json";
    public const string Schnell = "schnellspeicher";
    public const string AutoVorsilbe = "autospeicher_";
    public const string Fundament = "fundament";

    /// <summary>So viele automatische Staende je Spiel; der aelteste wird ueberschrieben (T-130).</summary>
    public const int AutoAnzahl = 3;

    /// <summary>Dateiname (ohne Ordner) fuer einen eigenen Spielstand; leere Namen heissen „spielstand“.</summary>
    public static string Dateiname(string name) => Sicher(name, "spielstand") + Endung;

    public static string AutoDatei(int platz) => AutoVorsilbe + (platz + 1) + Endung;

    public static string FundamentDatei => Fundament + Endung;

    public static string SchnellDatei => Schnell + Endung;

    /// <summary>Ordner eines Spiels, z. B. „Hotel_zur_wilden_Heidi_3f9a2c“.</summary>
    public static string Ordner(string hotelname, string kennung) => Sicher(hotelname, "Spiel") + "_" + Sicher(kennung, "alt");

    /// <summary>Anzeigename eines Spiel-Ordners (ohne Kennung).</summary>
    public static string Spielname(string ordner)
    {
        int strich = ordner.LastIndexOf('_');
        return (strich > 0 ? ordner[..strich] : ordner).Replace('_', ' ');
    }

    /// <summary>Art und Anzeigename zu einem Dateinamen.</summary>
    public static (Spielstandart Art, string Name) Lesen(string dateiname)
    {
        string stamm = dateiname.EndsWith(Endung, StringComparison.OrdinalIgnoreCase) ? dateiname[..^Endung.Length] : dateiname;
        if (stamm == Schnell) return (Spielstandart.Schnell, T("Schnellspeicher (F5)"));
        if (stamm.StartsWith(AutoVorsilbe) || stamm == "autospeicher") return (Spielstandart.Automatisch, T("Autosave"));
        if (stamm == Fundament || stamm.StartsWith("fundament_")) return (Spielstandart.Fundament, T("Fundament-Modus"));
        return (Spielstandart.Eigener, stamm.Replace('_', ' '));
    }

    /// <summary>Welcher der drei automatischen Plaetze als naechster: ein freier, sonst der aelteste (T-130).</summary>
    public static int AutoPlatz(IReadOnlyList<DateTime?> zeiten)
    {
        for (int i = 0; i < AutoAnzahl; i++)
            if (i >= zeiten.Count || zeiten[i] is null) return i;
        int aeltester = 0;
        for (int i = 1; i < AutoAnzahl; i++)
            if (zeiten[i] < zeiten[aeltester]) aeltester = i;
        return aeltester;
    }

    private static string Sicher(string name, string ersatz)
    {
        var sb = new StringBuilder();
        foreach (char c in (name ?? "").Trim())
        {
            if (char.IsLetterOrDigit(c) || c == '-') sb.Append(c);
            else if (c is ' ' or '_' && sb.Length > 0 && sb[^1] != '_') sb.Append('_');
            if (sb.Length >= MaxZeichen) break;
        }
        string stamm = sb.ToString().Trim('_');
        if (stamm.Length == 0) stamm = ersatz;
        // Feste Namen nicht ueberschreiben.
        if (stamm == Schnell || stamm.StartsWith(AutoVorsilbe) || stamm == Fundament) stamm = "mein_" + stamm;
        return stamm;
    }
}
