using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uprise.Core;

/// <summary>Ein Spielstand passt nicht (kaputt, falsche Version). Fuehrt zu einer Meldung, nie zum Absturz (L8).</summary>
public sealed class SpielstandFehler : Exception
{
    public SpielstandFehler(string meldung, Exception? ursache = null) : base(meldung, ursache) { }
}

/// <summary>
/// Speichern und Laden des Sandkastens als JSON mit Formatnummer (Vorgabe allgemeine Akte).
/// Koordinaten in Viertelmetern. Spaetere Stufen erhoehen die Formatnummer und ergaenzen eine Migration.
/// </summary>
public static class Spielstand
{
    public const int AktuellesFormat = 1;

    private static readonly JsonSerializerOptions Optionen = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Speichern(Bauwerk bauwerk)
    {
        var dto = new DateiDto
        {
            Format = AktuellesFormat,
            Stufe = "0.2",
            NaechsteLastId = bauwerk.NaechsteLastId,
            Testlasten = bauwerk.Testlasten.Any()
                ? bauwerk.Testlasten.Select(t => new TestlastDto { Id = t.Id, X = t.Ort.X, Y = t.Ort.Y, Tonnen = t.Tonnen }).ToList()
                : null,
            NaechsteId = bauwerk.NaechsteId,
            Bauteile = bauwerk.Bauteile.Select(b => new BauteilDto
            {
                Id = b.Id,
                Art = b.Art,
                Material = b.MaterialId,
                X1 = b.Start.X,
                Y1 = b.Start.Y,
                X2 = b.Ende.X,
                Y2 = b.Ende.Y,
            }).ToList(),
        };
        return JsonSerializer.Serialize(dto, Optionen);
    }

    /// <summary>Ersetzt den Inhalt des Bauwerks durch den Spielstand. Bei einem Fehler bleibt das Bauwerk unveraendert.</summary>
    public static void Laden(Bauwerk bauwerk, string json)
    {
        DateiDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<DateiDto>(json, Optionen);
        }
        catch (JsonException ex)
        {
            throw new SpielstandFehler("Der Spielstand ist beschädigt und kann nicht gelesen werden.", ex);
        }
        if (dto is null)
            throw new SpielstandFehler("Der Spielstand ist leer.");
        if (dto.Format > AktuellesFormat)
            throw new SpielstandFehler($"Der Spielstand stammt aus einer neueren Fassung (Format {dto.Format}).");
        if (dto.Format < 1)
            throw new SpielstandFehler("Der Spielstand hat keine gültige Formatnummer.");

        // Erst in einem Probe-Bauwerk pruefen, dann uebernehmen: so bleibt der alte Bau bei Fehlern erhalten.
        var probe = new Bauwerk(bauwerk.Katalog);
        var teile = new List<Bauteil>();
        foreach (var t in dto.Bauteile ?? new())
        {
            var (start, ende) = Bauwerk.Ordnen(new Punkt(t.X1, t.Y1), new Punkt(t.X2, t.Y2));
            var teil = new Bauteil(t.Id, t.Art, t.Material ?? "", start, ende);
            try
            {
                probe.Einsetzen(teil);
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler($"Der Spielstand enthält ein ungültiges Bauteil: {ex.Message}", ex);
            }
            teile.Add(teil);
        }

        var lasten = new List<Uprise.Core.Statik.Testlast>();
        foreach (var t in dto.Testlasten ?? new())
        {
            var last = new Uprise.Core.Statik.Testlast(t.Id, new Punkt(t.X, t.Y), t.Tonnen);
            try
            {
                probe.TestlastEinsetzen(last);
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler($"Der Spielstand enthält eine ungültige Testlast: {ex.Message}", ex);
            }
            lasten.Add(last);
        }

        bauwerk.Leeren(Math.Max(dto.NaechsteId, probe.NaechsteId), Math.Max(dto.NaechsteLastId, probe.NaechsteLastId));
        foreach (var teil in teile) bauwerk.Einsetzen(teil);
        foreach (var last in lasten) bauwerk.TestlastEinsetzen(last);
    }

    private sealed class DateiDto
    {
        public int Format { get; set; }
        public string? Stufe { get; set; }
        public int NaechsteId { get; set; } = 1;
        public List<BauteilDto>? Bauteile { get; set; }
        public int NaechsteLastId { get; set; } = 1;

        /// <summary>Seit Stufe 0.2, optional: aeltere Spielstaende haben keine Testlasten.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TestlastDto>? Testlasten { get; set; }
    }

    private sealed class TestlastDto
    {
        public int Id { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public double Tonnen { get; set; }
    }

    private sealed class BauteilDto
    {
        public int Id { get; set; }
        public BauteilArt Art { get; set; }
        public string? Material { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }
    }
}
