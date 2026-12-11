namespace Uprise.Core.Komfort;

/// <summary>Eine Lärmquelle mit Lautstärke (0–100) und Uhrzeit, in der sie laut ist (von–bis, volle Stunden; null = immer).</summary>
public sealed record Laermquelle(double Laut, int? Von = null, int? Bis = null)
{
    public bool LautUm(double stunde)
    {
        if (Von is not int von || Bis is not int bis) return true;
        double h = ((stunde % 24) + 24) % 24;
        return von <= bis ? h >= von && h < bis : h >= von || h < bis;
    }
}

/// <summary>Werte für den Lärm aus <c>komfort.json</c> (Bauplan 0.6, Abschnitt 8a).</summary>
public sealed class Laermregeln
{
    public IReadOnlyDictionary<string, Laermquelle> Quellen { get; init; } = new Dictionary<string, Laermquelle>();
    public double Baustelle { get; init; } = 70;
    public Laermquelle Strasse { get; init; } = new(30, 6, 22);
    public Laermquelle RucksackGast { get; init; } = new(15, 18, 24);
    public IReadOnlyDictionary<string, double> Daempfung { get; init; } = new Dictionary<string, double>();
    public double JeMeter { get; init; } = 5;
    public int NachtVon { get; init; } = 22;
    public int NachtBis { get; init; } = 6;
    public double NachtFaktor { get; init; } = 2;

    public bool Nacht(double stunde) => new Laermquelle(0, NachtVon, NachtBis).LautUm(stunde);

    public double DaempfungVon(string material) => Daempfung.GetValueOrDefault(material, Daempfung.Count > 0 ? Daempfung.Values.Min() : 15);

    public static Laermregeln Standard() => AusJson(Datenquelle.Text("komfort.json"));

    public static Laermregeln AusJson(string json)
    {
        var l = Datenquelle.Json<DateiDto>(json).Laerm ?? new LaermDto();
        return new Laermregeln
        {
            Quellen = l.Quellen.ToDictionary(q => q.Key, q => q.Value.Quelle()),
            Baustelle = l.Baustelle, Strasse = l.Strasse.Quelle(), RucksackGast = l.RucksackGast.Quelle(),
            Daempfung = l.Daempfung, JeMeter = l.JeMeter, NachtVon = l.NachtVon, NachtBis = l.NachtBis, NachtFaktor = l.NachtFaktor,
        };
    }

    private sealed class DateiDto
    {
        public LaermDto? Laerm { get; set; }
    }

    private sealed class QuelleDto
    {
        public double Laut { get; set; }
        public int? Von { get; set; }
        public int? Bis { get; set; }
        public Laermquelle Quelle() => new(Laut, Von, Bis);
    }

    private sealed class LaermDto
    {
        public Dictionary<string, QuelleDto> Quellen { get; set; } = new();
        public double Baustelle { get; set; } = 70;
        public QuelleDto Strasse { get; set; } = new() { Laut = 30, Von = 6, Bis = 22 };
        public QuelleDto RucksackGast { get; set; } = new() { Laut = 15, Von = 18, Bis = 24 };
        public Dictionary<string, double> Daempfung { get; set; } = new();
        public double JeMeter { get; set; } = 5;
        public int NachtVon { get; set; } = 22;
        public int NachtBis { get; set; } = 6;
        public double NachtFaktor { get; set; } = 2;
    }
}
