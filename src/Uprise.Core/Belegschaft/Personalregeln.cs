using Uprise.Core.Welt;

namespace Uprise.Core.Belegschaft;

/// <summary>Eine Aufgabe im Motel (Zahlenpaket 10): Rezeption, Hausmeister, Imbiss, Forschung.</summary>
/// <param name="Forschung">Forschung, ohne die es keine Bewerber dieser Rolle gibt (z. B. Reinigung → Hauswirtschaft 1); null = immer.</param>
public sealed record Rolle(string Id, string Name, double Grundlohn, string Aufgabe, string? Forschung = null);

/// <summary>Eigenschaft einer Person (Zahlenpaket 10): wirkt auf Tempo, Qualitaet und Lohn (Anteile, 0,15 = +15 %);
/// Zufriedenheit = Aufschlag auf die Zufriedenheit aller Gäste, solange die Person an der Rezeption arbeitet (R10-1).</summary>
public sealed record Eigenschaft(string Id, string Name, double Tempo, double Qualitaet, double Lohn, double Zufriedenheit = 0);

/// <summary>Wie es einer Kraft gerade geht (Personalakte, T-77): aus ihrer Arbeit je Kraft.</summary>
public enum Stimmung { Entspannt, Ausgelastet, Ueberlastet }

/// <summary>Überlastet: Tempo und Qualität × Faktor; Warnung und Kündigung nach so vielen Tagen am Stück (Bauplan 0.6, 8).</summary>
public sealed class Stimmungsfolgenregeln
{
    public double UeberlastetFaktor { get; set; } = 0.8;
    public int WarnungAbTag { get; set; } = 4;
    public int KuendigungAbTag { get; set; } = 7;
}

/// <summary>Zusätzliche Bewerber je Jahreszeit im großen Haus: einer je <paramref name="JeZimmer"/> Zimmer über <paramref name="AbZimmer"/>,
/// reihum für die <paramref name="Rollen"/>, von denen ein großes Haus viele braucht.</summary>
public sealed record Zusatzbewerber(int AbZimmer, int JeZimmer, IReadOnlyList<string> Rollen)
{
    public static readonly Zusatzbewerber Keine = new(0, 0, Array.Empty<string>());

    public int Anzahl(int zimmer) => JeZimmer <= 0 || Rollen.Count == 0 ? 0 : Math.Max(0, (zimmer - AbZimmer) / JeZimmer);
}

/// <summary>Alle Personal-Zahlen aus <c>Daten/personal.json</c> (Bauplan 0.4, Abschnitt 12).</summary>
public sealed class Personalregeln
{
    public IReadOnlyList<Rolle> Rollen { get; init; } = Array.Empty<Rolle>();
    public IReadOnlyList<Eigenschaft> Eigenschaften { get; init; } = Array.Empty<Eigenschaft>();
    public double LohnJeStufe { get; init; } = 0.25;
    public double OhneEigenschaftAnteil { get; init; } = 0.4;
    public int BewerberJeJahreszeit { get; init; } = 3;

    /// <summary>Große Häuser ziehen mehr Bewerber an (Paket Hochbau, R45-1).</summary>
    public Zusatzbewerber Zusatz { get; init; } = Zusatzbewerber.Keine;
    public double Stufe2Anteil { get; init; } = 0.2;
    public double GrundforschungJeKopf { get; init; } = 0.5;
    public double ForscherFp { get; init; } = 3;
    public double ForscherFpJeStufe { get; init; } = 1.25;
    public int PlanungsbueroMeterJePlatz { get; init; } = 2;

    /// <summary>Serviceräume und ihr Personal (Normans Test 0.9, T-192): Raumart → Arbeitsplatz.</summary>
    public IReadOnlyDictionary<string, Arbeitsplatz> Arbeitsplaetze { get; init; } = new Dictionary<string, Arbeitsplatz>();
    public double HausmeisterJeTag { get; init; } = 0.02;
    public double HausmeisterWartungsrabatt { get; init; } = 0.3;
    /// <summary>Eigene Reinigungskraft: Räume am Tag (× Tempo), ohne Abstellraum × 0,5 (Bauplan 0.6, Abschnitt 5).</summary>
    public double ReinigungenJeTag { get; init; } = 8;
    /// <summary>Folgen der Überlastung (Stufe 0.6, Teil E).</summary>
    public Stimmungsfolgenregeln Folgen { get; init; } = new();
    public double ReinigungOhneAbstellraum { get; init; } = 0.5;
    public IReadOnlyDictionary<string, (string Name, string? Eigenschaft, int Alter)> Startteam { get; init; } =
        new Dictionary<string, (string, string?, int)>();
    /// <summary>Arbeit, die eine Kraft je Rolle gut schafft (Gäste bzw. Räume); fehlt die Rolle, gibt es keine Stimmung.</summary>
    public IReadOnlyDictionary<string, double> StimmungArbeit { get; init; } = new Dictionary<string, double>();
    public int AlterVon { get; init; } = 19;
    public int AlterBis { get; init; } = 64;
    public IReadOnlyList<string> Vornamen { get; init; } = new[] { "Kim" };
    public IReadOnlyList<string> Nachnamen { get; init; } = new[] { "Muster" };

    public Rolle Rolle(string id) => Rollen.First(r => r.Id == id);

    public Eigenschaft? Eigenschaft(string? id) => id is null ? null : Eigenschaften.FirstOrDefault(e => e.Id == id);

    /// <summary>Lohn am Tag: Grundlohn, je Stufe +25 % vom Grundlohn, Eigenschaft (langsam −10 %).</summary>
    public double Lohn(string rolle, int stufe, string? eigenschaft) =>
        Math.Round(Rolle(rolle).Grundlohn * (1 + LohnJeStufe * (stufe - 1)) * (1 + (Eigenschaft(eigenschaft)?.Lohn ?? 0)), 2);

    /// <summary>Tempo: je Stufe +10 %, Eigenschaft fleissig/langsam/gruendlich.</summary>
    public double Tempo(Mitarbeiter m) => (1 + 0.1 * (m.Stufe - 1)) * (1 + (Eigenschaft(m.Eigenschaft)?.Tempo ?? 0));

    /// <summary>Qualitaet: je Stufe +10 %, gruendlich +15 %.</summary>
    public double Qualitaet(Mitarbeiter m) => (1 + 0.1 * (m.Stufe - 1)) * (1 + (Eigenschaft(m.Eigenschaft)?.Qualitaet ?? 0));

    /// <summary>Forschungspunkte eines Forschers am Tag: Stufe 1 = 3, je Stufe +1,25, × Tempo der Eigenschaft.</summary>
    public double ForscherPunkte(Mitarbeiter m) =>
        (ForscherFp + ForscherFpJeStufe * (m.Stufe - 1)) * (1 + (Eigenschaft(m.Eigenschaft)?.Tempo ?? 0));

    /// <summary>Stimmung bei so viel Arbeit für so viele Kräfte dieser Rolle; null = Rolle ohne Stimmung (z. B. Forschung).</summary>
    public Stimmung? StimmungBei(string rolle, double arbeit, int kraefte)
    {
        if (!StimmungArbeit.TryGetValue(rolle, out double jeKraft) || jeKraft <= 0) return null;
        double last = arbeit / (Math.Max(1, kraefte) * jeKraft);
        return last <= 0.7 ? Stimmung.Entspannt : last <= 1.0 ? Stimmung.Ausgelastet : Stimmung.Ueberlastet;
    }

    public static Personalregeln Standard() => AusJson(Datenquelle.Text("personal.json"));

    public static Personalregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Personalregeln
        {
            Rollen = d.Rollen.Select(r => new Rolle(r.Id, r.Name, r.Grundlohn, r.Aufgabe, r.Forschung)).ToList(),
            Eigenschaften = d.Eigenschaften.Select(e => new Eigenschaft(e.Id, e.Name, e.Tempo, e.Qualitaet, e.Lohn, e.Zufriedenheit)).ToList(),
            LohnJeStufe = d.LohnJeStufe,
            OhneEigenschaftAnteil = d.OhneEigenschaftAnteil,
            BewerberJeJahreszeit = d.BewerberJeJahreszeit,
            Zusatz = d.Zusatzbewerber ?? Belegschaft.Zusatzbewerber.Keine,
            Stufe2Anteil = d.Stufe2Anteil,
            GrundforschungJeKopf = d.GrundforschungJeKopf,
            ForscherFp = d.ForscherFp,
            ForscherFpJeStufe = d.ForscherFpJeStufe,
            PlanungsbueroMeterJePlatz = d.PlanungsbueroMeterJePlatz,
            Arbeitsplaetze = d.Arbeitsplaetze.ToDictionary(a => a.Key, a => new Arbeitsplatz(a.Value.Rolle, a.Value.Kraefte,
                a.Value.NachBreite ? d.PlanungsbueroMeterJePlatz : 0)),
            HausmeisterJeTag = d.HausmeisterJeTag,
            HausmeisterWartungsrabatt = d.HausmeisterWartungsrabatt,
            ReinigungenJeTag = d.ReinigungenJeTag,
            Folgen = d.Stimmungsfolgen,
            ReinigungOhneAbstellraum = d.ReinigungOhneAbstellraum,
            Startteam = d.Startteam.ToDictionary(s => s.Key, s => (s.Value.Name, s.Value.Eigenschaft, s.Value.Alter)),
            StimmungArbeit = d.Stimmung,
            AlterVon = d.Alter.Count == 2 ? d.Alter[0] : 19,
            AlterBis = d.Alter.Count == 2 ? d.Alter[1] : 64,
            Vornamen = d.Vornamen,
            Nachnamen = d.Nachnamen,
        };
    }

    private sealed class ArbeitsplatzDto
    {
        public string Rolle { get; set; } = "";
        public int Kraefte { get; set; } = 1;
        public bool NachBreite { get; set; }
    }

    private sealed class DateiDto
    {
        public List<RolleDto> Rollen { get; set; } = new();
        public List<EigenschaftDto> Eigenschaften { get; set; } = new();
        public double LohnJeStufe { get; set; } = 0.25;
        public double OhneEigenschaftAnteil { get; set; } = 0.4;
        public int BewerberJeJahreszeit { get; set; } = 3;
        public Zusatzbewerber? Zusatzbewerber { get; set; }
        public double Stufe2Anteil { get; set; } = 0.2;
        public double GrundforschungJeKopf { get; set; } = 0.5;
        public double ForscherFp { get; set; } = 3;
        public double ForscherFpJeStufe { get; set; } = 1.25;
        public int PlanungsbueroMeterJePlatz { get; set; } = 2;
        public Dictionary<string, ArbeitsplatzDto> Arbeitsplaetze { get; set; } = new();
        public double HausmeisterJeTag { get; set; } = 0.02;
        public double HausmeisterWartungsrabatt { get; set; } = 0.3;
        public double ReinigungenJeTag { get; set; } = 8;
        public Stimmungsfolgenregeln Stimmungsfolgen { get; set; } = new();
        public double ReinigungOhneAbstellraum { get; set; } = 0.5;
        public Dictionary<string, StartDto> Startteam { get; set; } = new();
        public Dictionary<string, double> Stimmung { get; set; } = new();
        public List<int> Alter { get; set; } = new();
        public List<string> Vornamen { get; set; } = new();
        public List<string> Nachnamen { get; set; } = new();
    }

    private sealed class RolleDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public double Grundlohn { get; set; }
        public string Aufgabe { get; set; } = "";
        public string? Forschung { get; set; }
    }

    private sealed class EigenschaftDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public double Tempo { get; set; }
        public double Qualitaet { get; set; }
        public double Lohn { get; set; }
        public double Zufriedenheit { get; set; }
    }

    private sealed class StartDto
    {
        public string Name { get; set; } = "";
        public string? Eigenschaft { get; set; }
        public int Alter { get; set; } = 40;
    }
}
