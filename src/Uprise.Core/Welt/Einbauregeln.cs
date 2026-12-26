using Uprise.Core.Versorgung;

namespace Uprise.Core.Welt;

/// <summary>Eine Aufrüst-Stufe (ab Stufe 2): Name, Preis, nötige Forschung, neue Betriebskosten (Technik).</summary>
public sealed record Einbaustufe(string Name, double Euro, string? Forschung, double? KostenJeTag, double Komfort, double Preis);

/// <summary>
/// Eine Einbau-Art (Bauplan 0.8 Teil A): Technik-Einbau im Technikraum (Plätze, Leistung, Kosten) oder Zimmerteil
/// (Bett, Bad …, ohne Plätze, nur Stufen). Stufe 1 = Grundausstattung; <see cref="Stufen"/>[0] = Stufe 2.
/// </summary>
/// <param name="Forschung">Erst nach dieser Forschung einbaubar (Router: „Internet 1“, R39-2).</param>
/// <param name="VerbrauchKw">Strom, den das Gerät selbst braucht (Router 0,2 kW).</param>
/// <param name="Bringt">Eigener Wirkungstext statt „+ kW Strom“, z. B. „Internet im ganzen Haus“.</param>
public sealed record Einbauart(string Id, string Name, bool IstZimmerteil, int Plaetze, double Euro, Medium? Medium, double Leistung,
    double KostenJeTag, string? Braucht, IReadOnlyList<Einbaustufe> Stufen, string? Forschung = null, double VerbrauchKw = 0, string? Bringt = null)
{
    public int HoechsteStufe => Stufen.Count + 1;

    public Einbaustufe? Stufe(int stufe) => stufe >= 2 && stufe - 2 < Stufen.Count ? Stufen[stufe - 2] : null;

    public string NameIn(int stufe) => Stufe(stufe)?.Name ?? Name;

    /// <summary>
    /// Was der Teil in dieser Stufe bringt (+) und kostet (−), für Tipps und Karten (T-166, Normans Test 0.8).
    /// </summary>
    public string Wirkungstext(int stufe)
    {
        if (IstZimmerteil)
        {
            var st = Stufe(stufe);
            return st is null ? "" : Texte.Sprache.T("+ Komfort +{0:0} · + Zimmerpreis +{1:0} € je Nacht\n− einmalig {2:0} €", st.Komfort, st.Preis, st.Euro);
        }
        string bringt = Bringt is { } b ? Texte.Sprache.T(b) + (VerbrauchKw > 0 ? Texte.Sprache.T("\n− braucht {0:0.#} kW Strom", VerbrauchKw) : "")
            : Medium == Versorgung.Medium.Strom ? Texte.Sprache.T("+ {0:0} kW Strom fürs Haus", Leistung)
            : Medium == Versorgung.Medium.Waerme ? Texte.Sprache.T("+ {0:0} kW Wärme für die Heizkörper", Leistung)
            : Texte.Sprache.T("+ {0:0} l/min Wasser fürs Haus", Leistung);
        return bringt + Texte.Sprache.T("\n− {0:0.#} € am Tag Betrieb · {1} Platz", KostenIn(stufe), Plaetze);
    }

    /// <summary>Betriebskosten am Tag in dieser Stufe (die letzte Stufe mit eigenem Wert gilt).</summary>
    public double KostenIn(int stufe) =>
        Enumerable.Range(2, Math.Max(0, stufe - 1)).Select(Stufe).LastOrDefault(s => s?.KostenJeTag is not null)?.KostenJeTag ?? KostenJeTag;
}

/// <summary>Werte aus <c>Daten/einbauten.json</c> (Bauplan 0.8, Konzept „Technik und Aufrüsten“).</summary>
public sealed class Einbauregeln
{
    private readonly Dictionary<string, Einbauart> _arten;

    private Einbauregeln(IEnumerable<Einbauart> arten, double platzJeMeter)
    {
        _arten = arten.ToDictionary(a => a.Id);
        PlatzJeMeter = platzJeMeter;
    }

    /// <summary>R19-1 (Norman 13.12.2026): 1 Platz je Meter Breite.</summary>
    public double PlatzJeMeter { get; }

    /// <summary>Facility-Bereich (Paket Welt und Untergrund, Teil F): Technikraum unter der Erde hat 2 Plätze je Meter.</summary>
    public double FacilityPlatzJeMeter { get; private init; } = 2;

    /// <summary>Plätze je Meter auf diesem Stockwerk.</summary>
    public double PlaetzeJeMeter(int stockwerk) => stockwerk < 0 ? FacilityPlatzJeMeter : PlatzJeMeter;

    public IEnumerable<Einbauart> Technik => _arten.Values.Where(a => !a.IstZimmerteil);

    public IEnumerable<Einbauart> Zimmerteile => _arten.Values.Where(a => a.IstZimmerteil);

    public Einbauart? Finde(string id) => _arten.GetValueOrDefault(id);

    public Einbauart this[string id] => _arten[id];

    public static Einbauregeln Standard() => AusJson(Datenquelle.Text("einbauten.json"));

    public static Einbauregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        var technik = d.Technik.Select(t => new Einbauart(t.Id, t.Name, false, t.Plaetze, t.Euro,
            t.Medium switch { "wasser" => Versorgung.Medium.Wasser, "waerme" => Versorgung.Medium.Waerme, _ => Versorgung.Medium.Strom }, t.Leistung, t.KostenJeTag, t.Braucht,
            t.Stufen.Select(s => new Einbaustufe(s.Name, s.Euro, s.Forschung, s.KostenJeTag, 0, 0)).ToList(), t.Forschung, t.VerbrauchKw, t.Bringt));
        var teile = d.Zimmerteile.Select(t => new Einbauart(t.Id, t.Name, true, 0, 0, null, 0, 0, null,
            t.Stufen.Select((s, i) =>
            {
                var z = i < d.ZimmerStufen.Count ? d.ZimmerStufen[i] : new ZimmerstufeDto();
                return new Einbaustufe(s.Name, z.Euro, s.Forschung, null, z.Komfort, z.Preis);
            }).ToList()));
        return new Einbauregeln(technik.Concat(teile), d.PlatzJeMeter) { FacilityPlatzJeMeter = d.FacilityPlatzJeMeter };
    }

    private sealed class DateiDto
    {
        public double PlatzJeMeter { get; set; } = 1;
        public double FacilityPlatzJeMeter { get; set; } = 2;
        public List<ArtDto> Technik { get; set; } = new();
        public List<ArtDto> Zimmerteile { get; set; } = new();
        public List<ZimmerstufeDto> ZimmerStufen { get; set; } = new();
    }

    private sealed class ArtDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int Plaetze { get; set; } = 1;
        public double Euro { get; set; }
        public string Medium { get; set; } = "strom";
        public double Leistung { get; set; }
        public double KostenJeTag { get; set; }
        public string? Braucht { get; set; }
        public List<StufeDto> Stufen { get; set; } = new();
        public string? Forschung { get; set; }
        public double VerbrauchKw { get; set; }
        public string? Bringt { get; set; }
    }

    private sealed class StufeDto
    {
        public string Name { get; set; } = "";
        public double Euro { get; set; }
        public string? Forschung { get; set; }
        public double? KostenJeTag { get; set; }
    }

    private sealed class ZimmerstufeDto
    {
        public double Euro { get; set; }
        public double Komfort { get; set; }
        public double Preis { get; set; }
    }
}
