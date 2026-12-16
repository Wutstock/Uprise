namespace Uprise.Core.Wissen;

/// <summary>Eine Forschung (Zahlenpaket 11): Punkte, Geld beim Start, Voraussetzungen, was sie freischaltet.
/// <see cref="BoostAus"/>: Mit diesem Material bauen gibt Uebung auf diese Forschung (Boost durch Tun).</summary>
public sealed record Forschungsprojekt(string Id, string Name, double Fp, double Euro, string? Material, string? BoostAus,
    IReadOnlyList<string> Voraussetzungen, string Bringt, IReadOnlyDictionary<string, double>? Wirkung = null, string Thema = "")
{
    /// <summary>Mini-Tech (Norman R17-1, 12.12.2026): klein, schnell, günstig; bringt nur einen Faktor (z. B. +10 % Bautempo).</summary>
    public bool IstMini => Wirkung is { Count: > 0 } && Material is null;
}

/// <summary>Ein Themenschwerpunkt im Tech-Baum (T-163, Normans Test 0.8), z. B. „Bau und Statik“.</summary>
public sealed record Forschungsthema(string Id, string Name);

/// <summary>Die Forschungen aus <c>Daten/forschung.json</c> (Bauplan 0.4, Abschnitt 12).</summary>
public sealed class Forschungsregeln
{
    public IReadOnlyList<Forschungsprojekt> Projekte { get; init; } = Array.Empty<Forschungsprojekt>();
    public int Warteschlange { get; init; } = 3;

    /// <summary>Themen in fester Reihenfolge; Projekte ohne bekanntes Thema stehen unter „Sonstiges“ am Ende.</summary>
    public IReadOnlyList<Forschungsthema> Themen { get; init; } = Array.Empty<Forschungsthema>();

    public double BoostMeter { get; init; } = 100;
    public double BoostFp { get; init; } = 5;
    public double BoostHoechstensAnteil { get; init; } = 0.5;

    public Forschungsprojekt? Finde(string id) => Projekte.FirstOrDefault(p => p.Id == id);

    public static Forschungsregeln Standard() => AusJson(Datenquelle.Text("forschung.json"));

    public static Forschungsregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Forschungsregeln
        {
            Projekte = d.Projekte.Select(p => new Forschungsprojekt(p.Id, p.Name, p.Fp, p.Euro, p.Material, p.BoostAus,
                p.Voraussetzungen ?? new(), p.Bringt, p.Wirkung, p.Thema ?? "")).ToList(),
            Themen = (d.Themen ?? new()).Select(t => new Forschungsthema(t.Id, t.Name)).ToList(),
            Warteschlange = d.Warteschlange,
            BoostMeter = d.BoostMeter,
            BoostFp = d.BoostFp,
            BoostHoechstensAnteil = d.BoostHoechstensAnteil,
        };
    }

    private sealed class DateiDto
    {
        public int Warteschlange { get; set; } = 3;
        public double BoostMeter { get; set; } = 100;
        public double BoostFp { get; set; } = 5;
        public double BoostHoechstensAnteil { get; set; } = 0.5;
        public List<ProjektDto> Projekte { get; set; } = new();
        public List<ThemaDto>? Themen { get; set; }
    }

    private sealed class ThemaDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }

    private sealed class ProjektDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public double Fp { get; set; }
        public double Euro { get; set; }
        public string? Material { get; set; }
        public string? BoostAus { get; set; }
        public List<string>? Voraussetzungen { get; set; }
        public string Bringt { get; set; } = "";
        public Dictionary<string, double>? Wirkung { get; set; }
        public string? Thema { get; set; }
    }
}
