namespace Uprise.Core.Betrieb;

/// <summary>Werte für Müll und Müllabfuhr aus <c>betrieb.json</c> (Bauplan 0.6, Abschnitt 6).</summary>
public sealed class Muellregeln
{
    public string Sammelstelle { get; init; } = "abstellraum";
    /// <summary>Säcke je Reinigung nach Raumart; „zimmer“ gilt für alle Gästezimmer.</summary>
    public IReadOnlyDictionary<string, double> JeReinigung { get; init; } = new Dictionary<string, double>();
    public double SaeckeJeMeter { get; init; } = 8;
    public double KalteJahreszeitAnteil { get; init; } = 0.5;
    public int AbfuhrAlleTage { get; init; } = 2;
    public IReadOnlyList<int> Rhythmen { get; init; } = new[] { 1, 2, 3 };
    public double AbfuhrEuro { get; init; } = 5;
    public double JeSackEuro { get; init; } = 0.5;
    public double GestankAbzug { get; init; } = 10;
    public int GestankStockwerke { get; init; } = 1;
    public double GestankMeter { get; init; } = 6;
    public double OhneSammelstelleHoechstens { get; init; } = 0.7;

    public static Muellregeln Standard() => AusJson(Datenquelle.Text("betrieb.json"));

    public static Muellregeln AusJson(string json)
    {
        var m = Datenquelle.Json<DateiDto>(json).Muell ?? new MuellDto();
        return new Muellregeln
        {
            Sammelstelle = m.Sammelstelle, JeReinigung = m.JeReinigung, SaeckeJeMeter = m.SaeckeJeMeter,
            KalteJahreszeitAnteil = m.KalteJahreszeitAnteil, AbfuhrAlleTage = m.AbfuhrAlleTage, Rhythmen = m.Rhythmen,
            AbfuhrEuro = m.AbfuhrEuro, JeSackEuro = m.JeSackEuro, GestankAbzug = m.GestankAbzug, GestankStockwerke = m.GestankStockwerke,
            GestankMeter = m.GestankMeter, OhneSammelstelleHoechstens = m.OhneSammelstelleHoechstens,
        };
    }

    private sealed class DateiDto
    {
        public MuellDto? Muell { get; set; }
    }

    private sealed class MuellDto
    {
        public string Sammelstelle { get; set; } = "abstellraum";
        public Dictionary<string, double> JeReinigung { get; set; } = new() { ["zimmer"] = 1, ["imbiss"] = 2, ["gemeinschaftsbad"] = 0.5 };
        public double SaeckeJeMeter { get; set; } = 8;
        public double KalteJahreszeitAnteil { get; set; } = 0.5;
        public int AbfuhrAlleTage { get; set; } = 2;
        public List<int> Rhythmen { get; set; } = new() { 1, 2, 3 };
        public double AbfuhrEuro { get; set; } = 5;
        public double JeSackEuro { get; set; } = 0.5;
        public double GestankAbzug { get; set; } = 10;
        public int GestankStockwerke { get; set; } = 1;
        public double GestankMeter { get; set; } = 6;
        public double OhneSammelstelleHoechstens { get; set; } = 0.7;
    }
}
