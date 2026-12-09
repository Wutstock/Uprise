using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Liest die eingebauten Datendateien (<c>Daten/*.json</c>, Code-Richtlinie 4.2: Werte in Dateien).</summary>
public static class Datenquelle
{
    public static readonly JsonSerializerOptions Optionen = new() { PropertyNameCaseInsensitive = true };

    public static string Text(string name)
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/" + name)
            ?? throw new InvalidOperationException(T("{0} fehlt im Kern.", name));
        using var leser = new StreamReader(strom);
        return leser.ReadToEnd();
    }

    public static TDaten Json<TDaten>(string json) =>
        JsonSerializer.Deserialize<TDaten>(json, Optionen) ?? throw new FormatException(T("Datendatei ist leer."));
}
