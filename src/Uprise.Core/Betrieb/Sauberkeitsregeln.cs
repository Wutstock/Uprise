namespace Uprise.Core.Betrieb;

/// <summary>Werte der Sauberkeit aus <c>betrieb.json</c> (Bauplan 0.6, Abschnitt 4). Anteile 0–1, Abzüge in Komfortpunkten.</summary>
public sealed class Sauberkeitsregeln
{
    public double ZimmerJeNacht { get; init; } = 0.2;
    public double GemeinschaftJeTag { get; init; } = 0.1;
    public double GemeinschaftJeGast { get; init; } = 0.02;
    public double SonstigeJeTag { get; init; } = 0.05;
    public IReadOnlyList<string> Gemeinschaftsraeume { get; init; } = new[] { "gemeinschaftsbad", "imbiss" };
    public IReadOnlyList<string> Sonstige { get; init; } = new[] { "rezeption", "flur", "treppe" };
    public double MaessigUnter { get; init; } = 0.6;
    public double MaessigAbzug { get; init; } = 15;
    public double SchmutzigUnter { get; init; } = 0.3;
    public double SchmutzigAbzug { get; init; } = 30;

    public static Sauberkeitsregeln Standard() => AusJson(Datenquelle.Text("betrieb.json"));

    public static Sauberkeitsregeln AusJson(string json)
    {
        var s = Datenquelle.Json<DateiDto>(json).Sauberkeit ?? new SauberkeitDto();
        return new Sauberkeitsregeln
        {
            ZimmerJeNacht = s.ZimmerJeNacht, GemeinschaftJeTag = s.GemeinschaftJeTag, GemeinschaftJeGast = s.GemeinschaftJeGast,
            SonstigeJeTag = s.SonstigeJeTag, Gemeinschaftsraeume = s.Gemeinschaftsraeume, Sonstige = s.Sonstige,
            MaessigUnter = s.MaessigUnter, MaessigAbzug = s.MaessigAbzug, SchmutzigUnter = s.SchmutzigUnter, SchmutzigAbzug = s.SchmutzigAbzug,
        };
    }

    private sealed class DateiDto
    {
        public SauberkeitDto? Sauberkeit { get; set; }
    }

    private sealed class SauberkeitDto
    {
        public double ZimmerJeNacht { get; set; } = 0.2;
        public double GemeinschaftJeTag { get; set; } = 0.1;
        public double GemeinschaftJeGast { get; set; } = 0.02;
        public double SonstigeJeTag { get; set; } = 0.05;
        public List<string> Gemeinschaftsraeume { get; set; } = new() { "gemeinschaftsbad", "imbiss" };
        public List<string> Sonstige { get; set; } = new() { "rezeption", "flur", "treppe" };
        public double MaessigUnter { get; set; } = 0.6;
        public double MaessigAbzug { get; set; } = 15;
        public double SchmutzigUnter { get; set; } = 0.3;
        public double SchmutzigAbzug { get; set; } = 30;
    }
}
