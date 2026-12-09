using System.Globalization;

namespace Uprise.Core.Texte;

/// <summary>
/// Texte fuer Spieler (Code-Richtlinie 4.1, UI-Konzept F-UI-09). Wie bei gettext ist der deutsche Text selbst der Schluessel:
/// <c>T("Überlappt mit {0} Nr. {1}.", art, id)</c>. Eine Sprachdatei (CSV: deutsch;uebersetzt) ersetzt ihn spaeter,
/// z. B. fuer Englisch; fehlt eine Uebersetzung, bleibt der deutsche Text. Alle Schluessel stehen in
/// <c>godot/texte/texte.csv</c>; ein Test haelt die Datei vollstaendig.
/// Zahlen werden in der Schreibweise der gewaehlten Sprache formatiert (deutsch: Komma).
/// </summary>
public static class Sprache
{
    /// <summary>Die gewaehlte Sprache; anfangs Deutsch ohne Uebersetzung.</summary>
    public static Sprachpaket Aktuell { get; private set; } = Sprachpaket.Deutsch;

    /// <summary>Schreibweise fuer Zahlen und Daten.</summary>
    public static CultureInfo Kultur => Aktuell.Kultur;

    /// <summary>Text holen und Platzhalter {0}, {1} … fuellen.</summary>
    public static string T(string deutsch, params object?[] werte) => Aktuell.T(deutsch, werte);

    /// <summary>Sprache wechseln (Einstellungen, ab Stufe 0.4).</summary>
    public static void Waehlen(Sprachpaket paket) => Aktuell = paket;
}

/// <summary>Eine Sprache: Uebersetzungen aus der Sprachdatei und die Zahlenschreibweise.</summary>
public sealed class Sprachpaket
{
    private readonly IReadOnlyDictionary<string, string> _uebersetzung;

    public static readonly Sprachpaket Deutsch = new(new Dictionary<string, string>(), CultureInfo.GetCultureInfo("de-DE"));

    private Sprachpaket(IReadOnlyDictionary<string, string> uebersetzung, CultureInfo kultur)
    {
        _uebersetzung = uebersetzung;
        Kultur = kultur;
    }

    public CultureInfo Kultur { get; }

    /// <summary>Aus der Sprachdatei: je Zeile „deutscher Text;Uebersetzung“ (erste Zeile = Kopf). Leere Uebersetzung = deutsch.</summary>
    public static Sprachpaket AusCsv(string csv, CultureInfo kultur) =>
        new(Sprachdatei.Lesen(csv).Where(z => z.Uebersetzung.Length > 0).ToDictionary(z => z.Deutsch, z => z.Uebersetzung), kultur);

    public string T(string deutsch, params object?[] werte)
    {
        string text = _uebersetzung.TryGetValue(deutsch, out var u) ? u : deutsch;
        return werte.Length == 0 ? text : string.Format(Kultur, text, werte);
    }
}

/// <summary>Liest und schreibt die Sprachdatei (Semikolon getrennt, Felder mit Semikolon, Anfuehrungszeichen oder Umbruch in "…").</summary>
public static class Sprachdatei
{
    public const string Kopf = "deutsch;englisch";

    public static IEnumerable<(string Deutsch, string Uebersetzung)> Lesen(string csv)
    {
        foreach (var felder in Zeilen(csv).Skip(1))
            if (felder.Count >= 1 && felder[0].Length > 0)
                yield return (felder[0], felder.Count > 1 ? felder[1] : "");
    }

    public static string Schreiben(IEnumerable<(string Deutsch, string Uebersetzung)> eintraege) =>
        Kopf + "\n" + string.Concat(eintraege.Select(e => Feld(e.Deutsch) + ";" + Feld(e.Uebersetzung) + "\n"));

    private static string Feld(string s) =>
        s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0 ? s : "\"" + s.Replace("\"", "\"\"") + "\"";

    private static IEnumerable<List<string>> Zeilen(string csv)
    {
        var felder = new List<string>();
        var feld = new System.Text.StringBuilder();
        bool inAnfuehrung = false;
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inAnfuehrung)
            {
                if (c == '"' && i + 1 < csv.Length && csv[i + 1] == '"') { feld.Append('"'); i++; }
                else if (c == '"') inAnfuehrung = false;
                else feld.Append(c);
                continue;
            }
            switch (c)
            {
                case '"': inAnfuehrung = true; break;
                case ';': felder.Add(feld.ToString()); feld.Clear(); break;
                case '\r': break;
                case '\n':
                    felder.Add(feld.ToString()); feld.Clear();
                    yield return felder;
                    felder = new List<string>();
                    break;
                default: feld.Append(c); break;
            }
        }
        if (feld.Length > 0 || felder.Count > 0)
        {
            felder.Add(feld.ToString());
            yield return felder;
        }
    }
}
