using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Alle Raumarten aus <c>Daten/raumarten.json</c> (Code-Richtlinie 4.2: Zahlen in Dateien).</summary>
public sealed class Raumkatalog
{
    private readonly Dictionary<string, Raumart> _arten;

    private Raumkatalog(IEnumerable<Raumart> arten, int raumhoeheM, double abrissErstattung, double alterungJeJahr, double reparaturAnteil)
    {
        _arten = arten.ToDictionary(a => a.Id);
        Alle = _arten.Values.ToList();
        RaumhoeheM = raumhoeheM;
        AbrissErstattung = abrissErstattung;
        AlterungJeJahr = alterungJeJahr;
        ReparaturAnteil = reparaturAnteil;
    }

    public IReadOnlyList<Raumart> Alle { get; }

    /// <summary>Raumhoehe fest 3 m = ein Stockwerk (Annahme A2).</summary>
    public int RaumhoeheM { get; }

    /// <summary>Anteil des Ausbaupreises, der beim Abriss zurueckkommt (Annahme A4).</summary>
    public double AbrissErstattung { get; }

    /// <summary>Verlust an Zustand je Spieljahr fuer den Ausbau eines Raums (Annahme: wie Holz, 8 %).</summary>
    public double AlterungJeJahr { get; }

    /// <summary>Reparatur: 1 % Zustand kostet diesen Anteil des Baupreises (Zahlenpaket 7.3: 0,5 %).</summary>
    public double ReparaturAnteil { get; }

    public Raumart this[string id] => _arten.TryGetValue(id, out var a) ? a : throw new KeyNotFoundException(T("Raumart „{0}“ gibt es nicht.", id));

    public bool Gibt(string id) => _arten.ContainsKey(id);

    public static Raumkatalog Standard()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/raumarten.json")
            ?? throw new InvalidOperationException(T("raumarten.json fehlt im Kern."));
        using var leser = new StreamReader(strom);
        return AusJson(leser.ReadToEnd());
    }

    public static Raumkatalog AusJson(string json)
    {
        var d = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException(T("Raumdatei ist leer."));
        return new Raumkatalog((d.Raumarten ?? new()).Select(a => new Raumart(a.Id, a.Name, a.Gruppe, a.MinBreiteM, a.AusbauEuro,
            a.FensterEuro, a.AusbauStunden, a.NutzlastKgM2, a.BraucheFenster, a.Farbe)), d.RaumhoeheM, d.AbrissErstattung,
            d.AlterungJeJahr, d.ReparaturAnteil);
    }

    private sealed class DateiDto
    {
        public int RaumhoeheM { get; set; } = 3;
        public double AbrissErstattung { get; set; } = 0.3;
        public double AlterungJeJahr { get; set; } = 0.08;
        public double ReparaturAnteil { get; set; } = 0.005;
        public List<ArtDto>? Raumarten { get; set; }
    }

    private sealed class ArtDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Gruppe { get; set; } = "";
        public int MinBreiteM { get; set; }
        public double AusbauEuro { get; set; }
        public double FensterEuro { get; set; }
        public double AusbauStunden { get; set; }
        public double NutzlastKgM2 { get; set; }
        public bool BraucheFenster { get; set; }
        public string Farbe { get; set; } = "#C9A46B";
    }
}
