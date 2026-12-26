using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Alle Raumarten aus <c>Daten/raumarten.json</c> (Code-Richtlinie 4.2: Zahlen in Dateien).</summary>
public sealed class Raumkatalog
{
    private readonly Dictionary<string, Raumart> _arten;

    private Raumkatalog(IEnumerable<Raumart> arten, int raumhoeheM, double abrissErstattung, double alterungJeJahr, double reparaturAnteil,
        double treppeWegmeter, Kellerregeln? keller = null, Aufzugregeln? aufzug = null)
    {
        Aufzug = aufzug ?? Aufzugregeln.Standard;
        Keller = keller ?? new Kellerregeln(150, 1.5, new Dictionary<string, double>());
        TreppeWegmeter = treppeWegmeter;
        _arten = arten.ToDictionary(a => a.Id);
        Alle = _arten.Values.ToList();
        RaumhoeheM = raumhoeheM;
        AbrissErstattung = abrissErstattung;
        AlterungJeJahr = alterungJeJahr;
        ReparaturAnteil = reparaturAnteil;
    }

    public IReadOnlyList<Raumart> Alle { get; }

    /// <summary>Raumhoehe fest 3 m = ein Stockwerk (Annahme A2).</summary>
    public int RaumhoeheM { get; }

    /// <summary>Anteil des Ausbaupreises, der beim Abriss zurueckkommt (Annahme A4).</summary>
    public double AbrissErstattung { get; }

    /// <summary>Verlust an Zustand je Spieljahr fuer den Ausbau eines Raums (Annahme: wie Holz, 8 %).</summary>
    public double AlterungJeJahr { get; }

    /// <summary>Reparatur: 1 % Zustand kostet diesen Anteil des Baupreises (Zahlenpaket 7.3: 0,5 %).</summary>
    public double ReparaturAnteil { get; }

    /// <summary>Wegmeter je Stockwerk auf der Treppe (Bauplan 0.7, Konzept L4: 6).</summary>
    public double TreppeWegmeter { get; }

    /// <summary>Aufzug: Grundpreis, Wartezeit, Fahrt (Bauplan 0.9 Teil A/B).</summary>
    public Aufzugregeln Aufzug { get; }

    /// <summary>Aushub und Bauzeit im Keller (Bauplan 0.7b Teil B).</summary>
    public Kellerregeln Keller { get; }

    /// <summary>Bauzeit-Aufschlag: im Keller ×1,5, ganz oben der Höhenaufschlag.</summary>
    public double Zeitfaktor(int stockwerk) => stockwerk < 0 ? Keller.BauzeitFaktor : Raumbau.Hoehenfaktor(stockwerk);

    public Raumart this[string id] => _arten.TryGetValue(id, out var a) ? a : throw new KeyNotFoundException(T("Raumart „{0}“ gibt es nicht.", id));

    public bool Gibt(string id) => _arten.ContainsKey(id);

    /// <summary>Auswahl „Gästezimmer“ in der Bauleiste: erst Rahmen ziehen, dann Einfach, Standard oder Komfort waehlen
    /// (Norman 09.12.2026, R5-1, T-38).</summary>
    public const string Gaestezimmer = "gaestezimmer";

    /// <summary>
    /// Welche Raumarten eine Auswahl aus der Bauleiste anbietet: null = alle ausser Wegen (Rechtsklick „Raum hier bauen“),
    /// <see cref="Gaestezimmer"/> = alle Zimmerstufen, sonst genau diese Art.
    /// </summary>
    public IReadOnlyList<Raumart> Auswahl(string? wahl) => wahl switch
    {
        null => Alle.Where(a => !a.IstWeg).ToList(),
        Gaestezimmer => Alle.Where(a => a.IstZimmer).ToList(),
        _ => new[] { this[wahl] },
    };

    /// <summary>Name einer Auswahl fuer Knoepfe und Hinweise („Gästezimmer“ oder der Name der Raumart).</summary>
    public string AuswahlName(string wahl) => wahl == Gaestezimmer ? T("Gästezimmer") : this[wahl].Name;

    /// <summary>Knoepfe der Gruppe „Räume“: die Zimmerstufen als ein Eintrag „Gästezimmer“ vorne, dann die uebrigen Raeume
    /// ohne Wege (Treppe und Flur stehen unter „Wege“).</summary>
    public IReadOnlyList<string> Bauleiste() =>
        new[] { Gaestezimmer }.Concat(Alle.Where(a => !a.IstWeg && !a.IstZimmer).Select(a => a.Id)).ToList();

    /// <summary>
    /// Baumenü in Gruppen (Bauplan 0.8 Teil E, Normans Test 0.7b): Wohnen (Gästezimmer), Betrieb, Technik.
    /// Wege stehen weiter als eigene Gruppe oben in der Leiste.
    /// </summary>
    public IReadOnlyList<(string Name, IReadOnlyList<string> Ids)> BauleisteGruppen()
    {
        var leiste = Bauleiste();
        string Gruppe(string id) => id == Gaestezimmer ? "zimmer" : this[id].Gruppe;
        return new[] { ("zimmer", T("Wohnen")), ("betrieb", T("Betrieb")), ("technik", T("Technik")) }
            .Select(g => (g.Item2, (IReadOnlyList<string>)leiste.Where(id => Gruppe(id) == g.Item1).ToList()))
            .Concat(new[] { (T("Sonstiges"), (IReadOnlyList<string>)leiste.Where(id => Gruppe(id) is not ("zimmer" or "betrieb" or "technik")).ToList()) })
            .Where(g => g.Item2.Count > 0).ToList();
    }

    public static Raumkatalog Standard()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/raumarten.json")
            ?? throw new InvalidOperationException(T("raumarten.json fehlt im Kern."));
        using var leser = new StreamReader(strom);
        return AusJson(leser.ReadToEnd());
    }

    public static Raumkatalog AusJson(string json)
    {
        var d = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException(T("Raumdatei ist leer."));
        return new Raumkatalog((d.Raumarten ?? new()).Select(a => new Raumart(a.Id, a.Name, a.Gruppe, a.MinBreiteM, a.AusbauEuro,
            a.FensterEuro, a.AusbauStunden, a.NutzlastKgM2, a.BraucheFenster, a.Farbe, a.Keller, a.OhneZugang, a.Forschung) { NurKeller = a.NurKeller, AbStockwerk = a.AbStockwerk ?? int.MinValue, BisStockwerk = a.BisStockwerk ?? int.MaxValue, Einmalig = a.Einmalig, Gefahr = a.Gefahr, BrauchtAufzug = a.BrauchtAufzug, EuroJeMeterMehr = a.EuroJeMeterMehr }), d.RaumhoeheM, d.AbrissErstattung,
            d.AlterungJeJahr, d.ReparaturAnteil, d.TreppeWegmeter,
            d.Keller is { } k ? new Kellerregeln(k.AushubJeMeter, k.BauzeitFaktor, k.Boden)
            {
                TiefstesStockwerk = k.TiefstesStockwerk,
                Tiefen = (k.Tiefen ?? new()).ToDictionary(t => int.Parse(t.Key), t => t.Value),
                AufschlagJeGeschoss = k.AufschlagJeGeschoss,
                VerbauBoden = k.Verbau?.Boden,
                VerbauAbStockwerk = k.Verbau?.AbStockwerk ?? -2,
                VerbauForschung = k.Verbau?.Forschung,
                FelsbohrerForschung = k.Felsbohrer?.Forschung,
                FelsbohrerFaktor = k.Felsbohrer?.Faktor ?? 1,
                WasserhaltungForschung = k.Grundwasser?.Forschung,
                PumpeKw = k.Grundwasser?.PumpeKw ?? 1,
            } : null,
            d.Aufzug is { } z ? new Aufzugregeln(z.GrundEuro, z.WarteWegmeter, z.JeStockwerkWegmeter, z.PersonenJeFahrt, z.MinutenJeFahrt) : null);
    }

    private sealed class DateiDto
    {
        public int RaumhoeheM { get; set; } = 3;
        public double AbrissErstattung { get; set; } = 0.3;
        public double AlterungJeJahr { get; set; } = 0.08;
        public double ReparaturAnteil { get; set; } = 0.005;
        public double TreppeWegmeter { get; set; } = 6;
        public List<ArtDto>? Raumarten { get; set; }
        public KellerDto? Keller { get; set; }
        public Aufzugregeln? Aufzug { get; set; }
    }

    private sealed class KellerDto
    {
        public double AushubJeMeter { get; set; } = 150;
        public double BauzeitFaktor { get; set; } = 1.5;
        public Dictionary<string, double> Boden { get; set; } = new();
        public int TiefstesStockwerk { get; set; } = -1;
        public Dictionary<string, string>? Tiefen { get; set; }
        public double AufschlagJeGeschoss { get; set; } = 0.5;
        public VerbauDto? Verbau { get; set; }
        public FelsbohrerDto? Felsbohrer { get; set; }
        public GrundwasserDto? Grundwasser { get; set; }
    }

    private sealed class GrundwasserDto
    {
        public string Forschung { get; set; } = "";
        public double PumpeKw { get; set; } = 1;
    }

    private sealed class VerbauDto
    {
        public string Boden { get; set; } = "sand";
        public int AbStockwerk { get; set; } = -2;
        public string Forschung { get; set; } = "";
    }

    private sealed class FelsbohrerDto
    {
        public string Forschung { get; set; } = "";
        public double Faktor { get; set; } = 1;
    }

    private sealed class ArtDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Gruppe { get; set; } = "";
        public int MinBreiteM { get; set; }
        public double AusbauEuro { get; set; }
        public double FensterEuro { get; set; }
        public double AusbauStunden { get; set; }
        public double NutzlastKgM2 { get; set; }
        public bool BraucheFenster { get; set; }
        public string Farbe { get; set; } = "#C9A46B";
        public bool Keller { get; set; }
        public bool OhneZugang { get; set; }
        public bool NurKeller { get; set; }
        public int? AbStockwerk { get; set; }
        public int? BisStockwerk { get; set; }
        public bool Einmalig { get; set; }
        public bool Gefahr { get; set; }
        public bool BrauchtAufzug { get; set; }
        public double EuroJeMeterMehr { get; set; }
        public string? Forschung { get; set; }
    }
}
