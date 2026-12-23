using Uprise.Core.Welt;

namespace Uprise.Core.Wetter;

public enum Wetterlage { Sonne, Regen, Schnee, Sturm }

/// <summary>Zahlen fürs Wetter aus Daten/wetter.json (Paket Wetter, Bauplan Teil A/B; Annahmen bis Norman bestätigt).</summary>
public sealed class Wetterregeln
{
    private readonly Dictionary<Jahreszeit, double[]> _anteile;
    private readonly Dictionary<Wetterlage, (int Von, int Bis)> _phasen;
    private readonly Dictionary<Jahreszeit, double> _grund;
    private readonly Dictionary<Wetterlage, double> _zuschlag;

    private Wetterregeln(Dto d)
    {
        _anteile = Enum.GetValues<Jahreszeit>().ToDictionary(j => j, j =>
        {
            var a = d.Anteile[Schluessel(j)];
            return Enum.GetValues<Wetterlage>().Select(l => a.GetValueOrDefault(Schluessel(l))).ToArray();
        });
        _phasen = Enum.GetValues<Wetterlage>().ToDictionary(l => l, l => (d.PhasenStunden[Schluessel(l)][0], d.PhasenStunden[Schluessel(l)][1]));
        _grund = Enum.GetValues<Jahreszeit>().ToDictionary(j => j, j => d.Temperatur.Grund[Schluessel(j)]);
        _zuschlag = Enum.GetValues<Wetterlage>().ToDictionary(l => l, l => d.Temperatur.Wetter.GetValueOrDefault(Schluessel(l)));
        TagesSchwankung = d.Temperatur.TagesSchwankung;
        KuehlsteStunde = d.Temperatur.KuehlsteStunde;
        WaermsteStunde = d.Temperatur.WaermsteStunde;
        SchneeHoechstens = d.Temperatur.SchneeHoechstens;
        var w = d.Wirkung ?? new WirkungDto();
        _anreise = Enum.GetValues<Wetterlage>().ToDictionary(l => l, l => w.Anreise.GetValueOrDefault(Schluessel(l), 1));
        _bauTempo = Enum.GetValues<Wetterlage>().ToDictionary(l => l, l => w.BauTempo.GetValueOrDefault(Schluessel(l), 1));
        HeizenUnter = w.HeizenUnter;
    }

    private readonly Dictionary<Wetterlage, double> _anreise;
    private readonly Dictionary<Wetterlage, double> _bauTempo;

    /// <summary>Anreise-Faktor je Wetterlage (Teil E).</summary>
    public double Anreise(Wetterlage l) => _anreise[l];

    /// <summary>Bautempo je Wetterlage (Teil E).</summary>
    public double BauTempo(Wetterlage l) => _bauTempo[l];

    /// <summary>Unter diesem Tagesmittel wird auch außerhalb der Heizzeit geheizt.</summary>
    public double HeizenUnter { get; }

    public static Wetterregeln Standard() => new(Datenquelle.Json<Dto>(Datenquelle.Text("wetter.json")));

    public double TagesSchwankung { get; }
    public double KuehlsteStunde { get; }
    public double WaermsteStunde { get; }

    /// <summary>Bis zu dieser Temperatur fällt Schnee, darüber Regen.</summary>
    public double SchneeHoechstens { get; }

    /// <summary>Anteile Sonne, Regen, Schnee, Sturm (Reihenfolge wie <see cref="Wetterlage"/>).</summary>
    public IReadOnlyList<double> Anteile(Jahreszeit j) => _anteile[j];

    public (int Von, int Bis) Phase(Wetterlage l) => _phasen[l];

    public double Grund(Jahreszeit j) => _grund[j];

    public double Zuschlag(Wetterlage l) => _zuschlag[l];

    private static string Schluessel(Jahreszeit j) => j switch
    {
        Jahreszeit.Fruehling => "fruehling", Jahreszeit.Sommer => "sommer", Jahreszeit.Herbst => "herbst", _ => "winter",
    };

    private static string Schluessel(Wetterlage l) => l.ToString().ToLowerInvariant();

    private sealed class Dto
    {
        public Dictionary<string, Dictionary<string, double>> Anteile { get; set; } = new();
        public Dictionary<string, int[]> PhasenStunden { get; set; } = new();
        public TemperaturDto Temperatur { get; set; } = new();
        public WirkungDto? Wirkung { get; set; }
    }

    private sealed class WirkungDto
    {
        public Dictionary<string, double> Anreise { get; set; } = new();
        public Dictionary<string, double> BauTempo { get; set; } = new();
        public double HeizenUnter { get; set; } = double.NegativeInfinity;
    }

    private sealed class TemperaturDto
    {
        public Dictionary<string, double> Grund { get; set; } = new();
        public double TagesSchwankung { get; set; }
        public double KuehlsteStunde { get; set; }
        public double WaermsteStunde { get; set; }
        public Dictionary<string, double> Wetter { get; set; } = new();
        public double SchneeHoechstens { get; set; }
    }
}
