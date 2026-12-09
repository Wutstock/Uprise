namespace Uprise.Core.Geld;

/// <summary>Ein Schwierigkeitsgrad (Zahlenpaket 12, Bauplan 0.4 Abschnitt 10). Werte aus <c>Daten/schwierigkeit.json</c>.</summary>
public sealed record Schwierigkeit(
    string Id,
    string Name,
    double Startgeld,
    double Kreditrahmen,
    double ZinsenJeJahreszeit,
    double Zahlungsbereitschaft,
    double Kosten,
    double Ansprueche,
    int PleiteTage,
    bool OhnePleite)
{
    /// <summary>Alle Grade und der vorgewaehlte („Normal“).</summary>
    public static (IReadOnlyList<Schwierigkeit> Grade, Schwierigkeit Standard) Katalog() => AusJson(Datenquelle.Text("schwierigkeit.json"));

    public static Schwierigkeit Normal() => Katalog().Standard;

    public static Schwierigkeit Finde(string id) => Katalog().Grade.FirstOrDefault(g => g.Id == id) ?? Normal();

    public static (IReadOnlyList<Schwierigkeit> Grade, Schwierigkeit Standard) AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        var grade = d.Grade.Select(g => new Schwierigkeit(g.Id, g.Name, g.Startgeld, g.Kreditrahmen, g.ZinsenJeJahreszeit,
            g.Zahlungsbereitschaft, g.Kosten, g.Ansprueche, g.PleiteTage, g.OhnePleite)).ToList();
        return (grade, grade.FirstOrDefault(g => g.Id == d.Standard) ?? grade[0]);
    }

    private sealed class DateiDto
    {
        public string Standard { get; set; } = "normal";
        public List<GradDto> Grade { get; set; } = new();
    }

    private sealed class GradDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public double Startgeld { get; set; }
        public double Kreditrahmen { get; set; }
        public double ZinsenJeJahreszeit { get; set; }
        public double Zahlungsbereitschaft { get; set; } = 1;
        public double Kosten { get; set; } = 1;
        public double Ansprueche { get; set; } = 1;
        public int PleiteTage { get; set; } = 7;
        public bool OhnePleite { get; set; }
    }
}
