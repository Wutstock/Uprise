using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uprise.Core;

/// <summary>Ein Material mit seinen Anzeige-Werten (Zahlenpaket v0.2, 3.1 und 3.2). Leitplanke L9: Bauteile kennen nur die Material-ID.</summary>
public sealed class Material
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Farbe { get; init; }
    public required IReadOnlyDictionary<BauteilArt, double?> Preis { get; init; }
    public required IReadOnlyDictionary<BauteilArt, double?> Gewicht { get; init; }
    public double BauzeitStundenJeMeter { get; init; }
    public double AushaertenTage { get; init; }
    public string? Hinweis { get; init; }

    public bool Erlaubt(BauteilArt art) => Preis.TryGetValue(art, out var p) && p is not null;
}

/// <summary>Kennzahlen eines Bauteils oder einer Summe, nur zur Anzeige.</summary>
public readonly record struct Kennzahlen(double PreisEuro, double GewichtKg, double BauzeitStunden, double AushaertenTage)
{
    public static Kennzahlen operator +(Kennzahlen a, Kennzahlen b) => new(
        a.PreisEuro + b.PreisEuro,
        a.GewichtKg + b.GewichtKg,
        a.BauzeitStunden + b.BauzeitStunden,
        Math.Max(a.AushaertenTage, b.AushaertenTage));
}

/// <summary>Liest die Materialdatei und rechnet Preis, Gewicht und Bauzeit aus.</summary>
public sealed class Materialkatalog
{
    /// <summary>Feste, unsichtbare Gebaeudetiefe (Designreferenz 3.2, OF-044).</summary>
    public const double GebaeudetiefeMeter = 6.0;

    private readonly Dictionary<string, Material> _materialien;

    public IReadOnlyList<Material> Alle { get; }

    private Materialkatalog(List<Material> liste)
    {
        Alle = liste;
        _materialien = liste.ToDictionary(m => m.Id);
    }

    public Material this[string id] => _materialien[id];

    public bool Gibt(string id) => _materialien.ContainsKey(id);

    public bool Erlaubt(BauteilArt art, string materialId) =>
        _materialien.TryGetValue(materialId, out var m) && m.Erlaubt(art);

    /// <summary>Kennzahlen eines Bauteils der Art und Laenge.</summary>
    public Kennzahlen Berechne(BauteilArt art, string materialId, double laengeMeter)
    {
        var m = this[materialId];
        double preis = (m.Preis.GetValueOrDefault(art) ?? 0) * laengeMeter;
        double gewichtWert = m.Gewicht.GetValueOrDefault(art) ?? 0;
        // Stuetze/Traeger: kg je Meter. Decke/Wand: kg je m2, ueber die ganze Tiefe.
        double gewicht = art is BauteilArt.Decke or BauteilArt.Wand
            ? gewichtWert * laengeMeter * GebaeudetiefeMeter
            : gewichtWert * laengeMeter;
        return new Kennzahlen(preis, gewicht, m.BauzeitStundenJeMeter * laengeMeter, m.AushaertenTage);
    }

    public Kennzahlen Berechne(Bauteil b) => Berechne(b.Art, b.MaterialId, b.LaengeMeter);

    /// <summary>Der eingebaute Katalog aus Daten/materials.json.</summary>
    public static Materialkatalog Standard()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/materials.json")
            ?? throw new InvalidOperationException("materials.json fehlt im Kern.");
        using var leser = new StreamReader(strom);
        return AusJson(leser.ReadToEnd());
    }

    public static Materialkatalog AusJson(string json)
    {
        var datei = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException("Materialdatei ist leer.");
        var liste = datei.Materialien.Select(d => new Material
        {
            Id = d.Id,
            Name = d.Name,
            Farbe = d.Farbe,
            Preis = d.Preis.Zuordnung(),
            Gewicht = d.Gewicht.Zuordnung(),
            BauzeitStundenJeMeter = d.BauzeitStundenJeMeter,
            AushaertenTage = d.AushaertenTage,
            Hinweis = d.Hinweis,
        }).ToList();
        return new Materialkatalog(liste);
    }

    private sealed class DateiDto
    {
        public List<MaterialDto> Materialien { get; set; } = new();
    }

    private sealed class MaterialDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Farbe { get; set; } = "#808080";
        public WerteDto Preis { get; set; } = new();
        public WerteDto Gewicht { get; set; } = new();
        public double BauzeitStundenJeMeter { get; set; }
        public double AushaertenTage { get; set; }
        public string? Hinweis { get; set; }
    }

    private sealed class WerteDto
    {
        [JsonPropertyName("stuetze")] public double? Stuetze { get; set; }
        [JsonPropertyName("traeger")] public double? Traeger { get; set; }
        [JsonPropertyName("decke")] public double? Decke { get; set; }
        [JsonPropertyName("wand")] public double? Wand { get; set; }

        public IReadOnlyDictionary<BauteilArt, double?> Zuordnung() => new Dictionary<BauteilArt, double?>
        {
            [BauteilArt.Stuetze] = Stuetze,
            [BauteilArt.Traeger] = Traeger,
            [BauteilArt.Decke] = Decke,
            [BauteilArt.Wand] = Wand,
        };
    }
}
