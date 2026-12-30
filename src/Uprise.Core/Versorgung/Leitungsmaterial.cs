using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>Ein Leitungsmaterial (Bauplan 0.5, Abschnitt 4.1): Kapazitaet in kW (Strom) bzw. l/min (Wasser).</summary>
public sealed record Leitungsmaterial(string Id, string Name, Medium Medium, double PreisJeMeter, double Kapazitaet, double Verlust,
    bool Dick, bool Kaufbar, string? Forschung);

/// <summary>Werte aus <c>Daten/leitungen.json</c>: Materialien, Platz je Bauteil, Bauzeit, Abriss.</summary>
public sealed class Leitungsregeln
{
    public IReadOnlyList<Leitungsmaterial> Materialien { get; init; } = Array.Empty<Leitungsmaterial>();
    public int PlatzDecke { get; init; } = 4;
    public int PlatzWand { get; init; } = 1;
    public int PlatzInstallationswand { get; init; } = 6;
    public int PlatzZwischendecke { get; init; } = 6;
    public double StundenJeMeter { get; init; } = 0.25;
    public double AbrissErstattung { get; init; } = 0.3;

    /// <summary>Zwischendecke (Bauplan 0.5, 4.2): Preis je Meter Raumbreite, Gewicht je m², Bauzeit je Meter.</summary>
    public double ZwischendeckeJeMeter { get; init; } = 25;

    public double ZwischendeckeKgM2 { get; init; } = 25;

    public double ZwischendeckeStundenJeMeter { get; init; } = 0.5;

    public Leitungsmaterial this[string id] => Materialien.FirstOrDefault(m => m.Id == id)
        ?? throw new KeyNotFoundException(T("Leitungsmaterial „{0}“ gibt es nicht.", id));

    public double Kapazitaet(Leitung l) => this[l.MaterialId].Kapazitaet;

    /// <summary>Stärke der Sorte: wie viele schwächere Sorten derselben Art es gibt (Bleirohr 0, verzinkt 1 …). So viele Ringe
    /// zeichnet die Versorgungsansicht auf die Leitung, damit man die Sorte erkennt (Norman 30.12.2026, T-220).</summary>
    public int Stufe(Leitungsmaterial material) => Materialien.Count(m => m.Medium == material.Medium && m.Kapazitaet < material.Kapazitaet);

    public static Leitungsregeln Standard() => AusJson(Datenquelle.Text("leitungen.json"));

    public static Leitungsregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Leitungsregeln
        {
            Materialien = d.Materialien.Select(m => new Leitungsmaterial(m.Id, m.Name, Enum.Parse<Medium>(m.Medium), m.PreisJeMeter,
                m.Kapazitaet, m.Verlust, m.Dick, m.Kaufbar, m.Forschung)).ToList(),
            PlatzDecke = d.Platz.Decke,
            PlatzWand = d.Platz.Wand,
            PlatzInstallationswand = d.Platz.Installationswand,
            PlatzZwischendecke = d.Platz.Zwischendecke,
            StundenJeMeter = d.StundenJeMeter,
            AbrissErstattung = d.AbrissErstattung,
            ZwischendeckeJeMeter = d.Zwischendecke.PreisJeMeter,
            ZwischendeckeKgM2 = d.Zwischendecke.KgJeQm,
            ZwischendeckeStundenJeMeter = d.Zwischendecke.StundenJeMeter,
        };
    }

    private sealed class DateiDto
    {
        public List<MaterialDto> Materialien { get; set; } = new();
        public PlatzDto Platz { get; set; } = new();
        public double StundenJeMeter { get; set; } = 0.25;
        public double AbrissErstattung { get; set; } = 0.3;
        public ZwischendeckeDto Zwischendecke { get; set; } = new();
    }

    private sealed class ZwischendeckeDto
    {
        public double PreisJeMeter { get; set; } = 25;
        public double KgJeQm { get; set; } = 25;
        public double StundenJeMeter { get; set; } = 0.5;
    }

    private sealed class MaterialDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Medium { get; set; } = "Strom";
        public double PreisJeMeter { get; set; }
        public double Kapazitaet { get; set; }
        public double Verlust { get; set; }
        public bool Dick { get; set; }
        public bool Kaufbar { get; set; } = true;
        public string? Forschung { get; set; }
    }

    private sealed class PlatzDto
    {
        public int Decke { get; set; } = 4;
        public int Wand { get; set; } = 1;
        public int Installationswand { get; set; } = 6;
        public int Zwischendecke { get; set; } = 6;
    }
}
