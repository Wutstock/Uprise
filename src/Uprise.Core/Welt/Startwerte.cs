using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Ein Raum des Startmotels (Art wie in der Raumliste ab Teil C).</summary>
public sealed record Startraum(string Art, int BreiteM, bool Kaputt);

/// <summary>Ein Mitglied des Startteams (Zahlenpaket 10); Personal mit Bewerbern kommt mit Teil F.</summary>
public sealed record Startkraft(string Rolle, string Name, double LohnJeTag);

/// <summary>Moorlinse im Startgrundstueck: liegt zufaellig ab <see cref="AbM"/>, nie unter dem Motel.</summary>
public sealed record Moorlinse(int AbM, int BreiteMinM, int BreiteMaxM, int DickeMinM, int DickeMaxM);

/// <summary>Startgrundstueck und Startmotel aus <c>Daten/start.json</c> (Bauplan 0.4, Abschnitte 5 und 6).</summary>
public sealed class Startwerte
{
    public int GrundstueckBreiteM { get; init; } = 30;
    public string Bodenart { get; init; } = "lehm";
    public Moorlinse Moorlinse { get; init; } = new(17, 3, 5, 1, 3);
    public int MotelLinksM { get; init; } = 1;
    public string MotelMaterial { get; init; } = "holz";

    /// <summary>Zustand der Raeume des Startmotels (Zahlenpaket 7.1: 60 %).</summary>
    public double MotelZustand { get; init; } = 0.6;
    public IReadOnlyList<Startraum> Raeume { get; init; } = Array.Empty<Startraum>();

    /// <summary>Startteam: Rezeptionskraft und Hausmeister (Zahlenpaket 10).</summary>
    public IReadOnlyList<Startkraft> Startteam { get; init; } = Array.Empty<Startkraft>();

    /// <summary>Bausteine fuer den Namensvorschlag beim neuen Spiel (<see cref="Hotelname"/>).</summary>
    public IReadOnlyList<string> HotelArten { get; init; } = new[] { "Motel" };
    public IReadOnlyList<string> HotelNamen { get; init; } = new[] { "Abendrot" };

    /// <summary>Breite des Motels = Summe der Raeume.</summary>
    public int MotelBreiteM => Raeume.Sum(r => r.BreiteM);

    public static Startwerte Standard()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/start.json")
            ?? throw new InvalidOperationException(T("start.json fehlt im Kern."));
        using var leser = new StreamReader(strom);
        return AusJson(leser.ReadToEnd());
    }

    public static Startwerte AusJson(string json)
    {
        var d = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException(T("Startdatei ist leer."));
        var g = d.Grundstueck ?? new();
        var m = d.Motel ?? new();
        var l = g.Moorlinse ?? new();
        return new Startwerte
        {
            GrundstueckBreiteM = g.BreiteM,
            Bodenart = g.Bodenart,
            Moorlinse = new Moorlinse(l.AbM, l.BreiteMinM, l.BreiteMaxM, l.DickeMinM, l.DickeMaxM),
            MotelLinksM = m.LinksM,
            MotelMaterial = m.Material,
            MotelZustand = m.Zustand,
            Raeume = (m.Raeume ?? new()).Select(r => new Startraum(r.Art, r.BreiteM, r.Kaputt)).ToList(),
            Startteam = (d.Startteam ?? new()).Select(k => new Startkraft(k.Rolle, k.Name, k.LohnJeTag)).ToList(),
            HotelArten = d.Hotelnamen?.Arten is { Count: > 0 } a ? a : new List<string> { "Motel" },
            HotelNamen = d.Hotelnamen?.Namen is { Count: > 0 } n ? n : new List<string> { "Abendrot" },
        };
    }

    private sealed class DateiDto
    {
        public GrundstueckDto? Grundstueck { get; set; }
        public MotelDto? Motel { get; set; }
        public List<KraftDto>? Startteam { get; set; }
        public HotelnamenDto? Hotelnamen { get; set; }
    }

    private sealed class HotelnamenDto
    {
        public List<string>? Arten { get; set; }
        public List<string>? Namen { get; set; }
    }

    private sealed class KraftDto
    {
        public string Rolle { get; set; } = "";
        public string Name { get; set; } = "";
        public double LohnJeTag { get; set; }
    }

    private sealed class GrundstueckDto
    {
        public int BreiteM { get; set; } = 30;
        public string Bodenart { get; set; } = "lehm";
        public MoorDto? Moorlinse { get; set; }
    }

    private sealed class MoorDto
    {
        public int AbM { get; set; } = 17;
        public int BreiteMinM { get; set; } = 3;
        public int BreiteMaxM { get; set; } = 5;
        public int DickeMinM { get; set; } = 1;
        public int DickeMaxM { get; set; } = 3;
    }

    private sealed class MotelDto
    {
        public int LinksM { get; set; } = 1;
        public string Material { get; set; } = "holz";
        public double Zustand { get; set; } = 0.6;
        public List<RaumDto>? Raeume { get; set; }
    }

    private sealed class RaumDto
    {
        public string Art { get; set; } = "";
        public int BreiteM { get; set; }
        public bool Kaputt { get; set; }
    }
}
