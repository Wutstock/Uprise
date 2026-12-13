namespace Uprise.Core.Versorgung;

/// <summary>Eine Ausbaustufe des Hausanschlusses (Bauplan 0.5, 5.1): Kapazitaet, Preis, noetige Forschung.</summary>
public sealed record Anschlussstufe(double Kapazitaet, double Preis, string? Forschung);

/// <summary>Ein Technikraum, der Leistung dazu erzeugt (Bauplan 0.7b Teil A): Medium, Leistung, Betriebskosten am Tag.</summary>
public sealed record Erzeuger(string ArtId, Medium Medium, double Leistung, double KostenJeTag);

/// <summary>Werte aus <c>Daten/versorgung.json</c>: Verbrauch je Raumart, Hausanschluss, Kosten, Pflicht-Folgen.</summary>
public sealed class Versorgungsregeln
{
    /// <summary>Raumarten, die Strom oder Wasser dazu erzeugen (Bauplan 0.7b Teil A, Technikraum).</summary>
    public IReadOnlyDictionary<string, Erzeuger> Erzeuger { get; init; } = new Dictionary<string, Erzeuger>();

    public IReadOnlyDictionary<string, (double Strom, double Wasser)> Verbrauch { get; init; } =
        new Dictionary<string, (double, double)>();

    public IReadOnlyList<Anschlussstufe> StufenStrom { get; init; } = new[] { new Anschlussstufe(10, 0, null) };
    public IReadOnlyList<Anschlussstufe> StufenWasser { get; init; } = new[] { new Anschlussstufe(60, 0, null) };
    public double GrundgebuehrStrom { get; init; } = 1.5;
    public double GrundgebuehrWasser { get; init; } = 1.0;
    public double BereitschaftJeRaum { get; init; } = 0.3;
    public double StromJeNacht { get; init; } = 1;
    public double WasserJeNacht { get; init; } = 1;
    public double Betriebstag { get; init; } = 1.5;
    public IReadOnlyList<string> BetriebstagRaeume { get; init; } = Array.Empty<string>();
    public double UnterhaltLeitungenJeTag { get; init; } = 0.0005;
    public double WasserMindestens { get; init; } = 0.5;
    public double RezeptionOhneStrom { get; init; } = 0.5;
    public double BueroOhneStrom { get; init; } = 0.5;

    public IReadOnlyList<Anschlussstufe> Stufen(Medium m) => m == Medium.Strom ? StufenStrom : StufenWasser;

    /// <summary>Bedarf einer Raumart (0 = braucht dieses Medium nicht).</summary>
    public double Bedarf(string artId, Medium m) =>
        Verbrauch.TryGetValue(artId, out var v) ? (m == Medium.Strom ? v.Strom : v.Wasser) : 0;

    public static Versorgungsregeln Standard() => AusJson(Datenquelle.Text("versorgung.json"));

    public static Versorgungsregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Versorgungsregeln
        {
            Verbrauch = d.Verbrauch.ToDictionary(x => x.Key, x => (x.Value.Strom, x.Value.Wasser)),
            Erzeuger = d.Erzeuger.ToDictionary(x => x.Key, x => new Erzeuger(x.Key,
                x.Value.Medium == "wasser" ? Medium.Wasser : Medium.Strom, x.Value.Leistung, x.Value.KostenJeTag)),
            StufenStrom = d.Hausanschluss.Strom.Select(s => new Anschlussstufe(s.Kapazitaet, s.Preis, s.Forschung)).ToList(),
            StufenWasser = d.Hausanschluss.Wasser.Select(s => new Anschlussstufe(s.Kapazitaet, s.Preis, s.Forschung)).ToList(),
            GrundgebuehrStrom = d.Hausanschluss.GrundgebuehrStrom,
            GrundgebuehrWasser = d.Hausanschluss.GrundgebuehrWasser,
            BereitschaftJeRaum = d.Kosten.BereitschaftJeRaum,
            StromJeNacht = d.Kosten.StromJeNacht,
            WasserJeNacht = d.Kosten.WasserJeNacht,
            Betriebstag = d.Kosten.Betriebstag,
            BetriebstagRaeume = d.Kosten.BetriebstagRaeume,
            UnterhaltLeitungenJeTag = d.Kosten.UnterhaltLeitungenJeTag,
            WasserMindestens = d.Pflicht.WasserMindestens,
            RezeptionOhneStrom = d.Pflicht.RezeptionOhneStrom,
            BueroOhneStrom = d.Pflicht.BueroOhneStrom,
        };
    }

    private sealed class DateiDto
    {
        public Dictionary<string, VerbrauchDto> Verbrauch { get; set; } = new();
        public Dictionary<string, ErzeugerDto> Erzeuger { get; set; } = new();
        public HausDto Hausanschluss { get; set; } = new();
        public KostenDto Kosten { get; set; } = new();
        public PflichtDto Pflicht { get; set; } = new();
    }

    private sealed class ErzeugerDto
    {
        public string Medium { get; set; } = "strom";
        public double Leistung { get; set; }
        public double KostenJeTag { get; set; }
    }

    private sealed class VerbrauchDto
    {
        public double Strom { get; set; }
        public double Wasser { get; set; }
    }

    private sealed class StufeDto
    {
        public double Kapazitaet { get; set; }
        public double Preis { get; set; }
        public string? Forschung { get; set; }
    }

    private sealed class HausDto
    {
        public List<StufeDto> Strom { get; set; } = new() { new StufeDto { Kapazitaet = 10 } };
        public List<StufeDto> Wasser { get; set; } = new() { new StufeDto { Kapazitaet = 60 } };
        public double GrundgebuehrStrom { get; set; } = 1.5;
        public double GrundgebuehrWasser { get; set; } = 1.0;
    }

    private sealed class KostenDto
    {
        public double BereitschaftJeRaum { get; set; } = 0.3;
        public double StromJeNacht { get; set; } = 1;
        public double WasserJeNacht { get; set; } = 1;
        public double Betriebstag { get; set; } = 1.5;
        public List<string> BetriebstagRaeume { get; set; } = new();
        public double UnterhaltLeitungenJeTag { get; set; } = 0.0005;
    }

    private sealed class PflichtDto
    {
        public double WasserMindestens { get; set; } = 0.5;
        public double RezeptionOhneStrom { get; set; } = 0.5;
        public double BueroOhneStrom { get; set; } = 0.5;
    }
}
