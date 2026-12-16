using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Eine Bodenart (Designreferenz 6.1, Zahlenpaket 5).</summary>
/// <param name="TraegtKNm2">Tragfaehigkeit in kN je m².</param>
/// <param name="Streuung">Wie ungleich die Bodenart einsinkt: 0,3 heisst 70 % bis 130 % des Tabellenwerts.</param>
public sealed record Bodenart(string Id, string Name, double TraegtKNm2, string Farbe, double Streuung);

/// <summary>Ab diesem Anteil der Tragfaehigkeit sinkt der Boden so schnell ein.</summary>
public sealed record Einsinkstufe(double AbAnteil, double CmJeTag);

/// <summary>Stuetzpunkt der Haltezeit: bei dieser Auslastung haelt ein Teil so viele Spielstunden.</summary>
public sealed record Haltepunkt(double Auslastung, double Stunden);

/// <summary>
/// Regelwerte fuer Versagen, Boden, Schraeglage und Zeit aus Daten/statikregeln.json (Bauplan 0.3, Schritt 1).
/// Zahlen aendern sich ohne Code (Vorgabe Rollenakte Felix).
/// </summary>
public sealed class Regelwerk
{
    public double RissAb { get; init; } = 0.85;
    public double WarnungAb { get; init; } = 1.0;
    public double SofortAb { get; init; } = 1.5;
    public double RissZaehltAls { get; init; } = 1.0;
    public IReadOnlyList<Haltepunkt> Haltezeit { get; init; } = Array.Empty<Haltepunkt>();
    public IReadOnlyDictionary<string, double> MaterialFaktor { get; init; } = new Dictionary<string, double>();

    /// <summary>Von schlecht nach gut sortiert (aufsteigende Tragfaehigkeit).</summary>
    public IReadOnlyList<Bodenart> Bodenarten { get; init; } = Array.Empty<Bodenart>();
    public IReadOnlyList<Einsinkstufe> Einsinken { get; init; } = Array.Empty<Einsinkstufe>();
    public double BohrtiefeM { get; init; } = 10;
    public double BohrungPreis { get; init; } = 150;

    /// <summary>Fundament-Pflicht (Bauplan 0.8 Teil F): ab diesem Stockwerk oder auf diesen Böden sinkt ein freier Fuß schneller.</summary>
    public int FundamentAbStockwerk { get; init; } = 3;
    public IReadOnlyList<string> FundamentBoeden { get; init; } = new[] { "moor" };
    public double OhneFundamentFaktor { get; init; } = 3;

    /// <summary>Höchstens so viele cm sinkt eine Gründung je Spielstunde (Norman R23-2, 16.12.2026: Zeit zum Reagieren vor dem Bruch).</summary>
    public double SetzungHoechstensCmJeStunde { get; init; } = 0.1;

    public double SchraegSichtbarAbGrad { get; init; } = 0.5;
    public double SchraegWarnungAbGrad { get; init; } = 1.5;
    public double KippenAbGrad { get; init; } = 3;

    public double SpielminutenJeSekunde { get; init; } = 2;
    public double StartStunde { get; init; } = 8;

    public Bodenart Bodenart(string id) =>
        Bodenarten.FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException(T("Bodenart „{0}“ gibt es nicht.", id));

    public bool GibtBodenart(string id) => Bodenarten.Any(b => b.Id == id);

    /// <summary>Die naechstbessere Bodenart (traegt mehr); die beste bleibt sie selbst.</summary>
    public Bodenart Besser(Bodenart art)
    {
        int i = Bodenarten.ToList().FindIndex(b => b.Id == art.Id);
        return i >= 0 && i + 1 < Bodenarten.Count ? Bodenarten[i + 1] : art;
    }

    /// <summary>
    /// Spielstunden, die ein Teil bei dieser Auslastung noch haelt; unendlich unter der Warnschwelle.
    /// Zwischen den Stuetzpunkten gleitend, mal Materialfaktor (Stahl zaeh, Mauerwerk sproede).
    /// </summary>
    public double HaltezeitStunden(double auslastung, string materialId)
    {
        if (auslastung < WarnungAb || Haltezeit.Count == 0) return double.PositiveInfinity;
        double stunden = Haltezeit[^1].Stunden;
        if (auslastung <= Haltezeit[0].Auslastung) stunden = Haltezeit[0].Stunden;
        else
        {
            for (int i = 0; i + 1 < Haltezeit.Count; i++)
            {
                var a = Haltezeit[i];
                var b = Haltezeit[i + 1];
                if (auslastung > b.Auslastung) continue;
                double t = (auslastung - a.Auslastung) / (b.Auslastung - a.Auslastung);
                stunden = a.Stunden + t * (b.Stunden - a.Stunden);
                break;
            }
        }
        return stunden * MaterialFaktor.GetValueOrDefault(materialId, 1.0);
    }

    /// <summary>Einsinken in cm je Spieltag bei diesem Anteil der Tragfaehigkeit (ohne Streuung).</summary>
    public double CmJeTag(double anteil)
    {
        double cm = 0;
        foreach (var stufe in Einsinken)
            if (anteil >= stufe.AbAnteil) cm = stufe.CmJeTag;
        return cm;
    }

    /// <summary>Das eingebaute Regelwerk aus Daten/statikregeln.json.</summary>
    public static Regelwerk Standard() => _standard ??= AusJson(StandardJson());

    private static Regelwerk? _standard;

    public static string StandardJson()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/statikregeln.json")
            ?? throw new InvalidOperationException("statikregeln.json fehlt im Kern.");
        using var leser = new StreamReader(strom);
        return leser.ReadToEnd();
    }

    public static Regelwerk AusJson(string json)
    {
        var d = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException("Regeldatei ist leer.");
        return new Regelwerk
        {
            RissAb = d.Vorwarnung.RissAb,
            WarnungAb = d.Vorwarnung.WarnungAb,
            SofortAb = d.Vorwarnung.SofortAb,
            RissZaehltAls = d.Vorwarnung.RissZaehltAls,
            Haltezeit = d.Vorwarnung.Haltezeit.OrderBy(h => h.Auslastung).ToList(),
            MaterialFaktor = d.Vorwarnung.MaterialFaktor,
            Bodenarten = d.Boden.Arten.OrderBy(a => a.TraegtKNm2).ToList(),
            Einsinken = d.Boden.Einsinken.OrderBy(e => e.AbAnteil).ToList(),
            BohrtiefeM = d.Boden.BohrtiefeM,
            BohrungPreis = d.Boden.BohrungPreis,
            FundamentAbStockwerk = d.Boden.FundamentPflicht.AbStockwerk,
            FundamentBoeden = d.Boden.FundamentPflicht.Boeden,
            OhneFundamentFaktor = d.Boden.FundamentPflicht.Faktor,
            SetzungHoechstensCmJeStunde = d.Boden.HoechstensCmJeStunde,
            SchraegSichtbarAbGrad = d.Schraeglage.SichtbarAbGrad,
            SchraegWarnungAbGrad = d.Schraeglage.WarnungAbGrad,
            KippenAbGrad = d.Schraeglage.KippenAbGrad,
            SpielminutenJeSekunde = d.Zeit.SpielminutenJeSekunde,
            StartStunde = d.Zeit.StartStunde,
        };
    }

    private sealed class DateiDto
    {
        public VorwarnungDto Vorwarnung { get; set; } = new();
        public BodenDto Boden { get; set; } = new();
        public SchraegDto Schraeglage { get; set; } = new();
        public ZeitDto Zeit { get; set; } = new();
    }

    private sealed class VorwarnungDto
    {
        public double RissAb { get; set; } = 0.85;
        public double WarnungAb { get; set; } = 1.0;
        public double SofortAb { get; set; } = 1.5;
        public double RissZaehltAls { get; set; } = 1.0;
        public List<Haltepunkt> Haltezeit { get; set; } = new();
        public Dictionary<string, double> MaterialFaktor { get; set; } = new();
    }

    private sealed class BodenDto
    {
        public List<Bodenart> Arten { get; set; } = new();
        public List<Einsinkstufe> Einsinken { get; set; } = new();
        public double BohrtiefeM { get; set; } = 10;
        public double BohrungPreis { get; set; } = 150;
        public PflichtDto FundamentPflicht { get; set; } = new();
        public double HoechstensCmJeStunde { get; set; } = 0.1;
    }

    private sealed class PflichtDto
    {
        public int AbStockwerk { get; set; } = 3;
        public List<string> Boeden { get; set; } = new() { "moor" };
        public double Faktor { get; set; } = 3;
    }

    private sealed class SchraegDto
    {
        public double SichtbarAbGrad { get; set; } = 0.5;
        public double WarnungAbGrad { get; set; } = 1.5;
        public double KippenAbGrad { get; set; } = 3;
    }

    private sealed class ZeitDto
    {
        public double SpielminutenJeSekunde { get; set; } = 2;
        public double StartStunde { get; set; } = 8;
    }
}
