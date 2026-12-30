using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;

namespace Uprise.Core.Wissen;

/// <summary>
/// Forschung (Bauplan 0.4, Abschnitt 12; Zahlenpaket 11; UI-Konzept 9): eine Warteschlange, die erste laeuft.
/// Geld wird beim Einreihen bezahlt. Punkte kommen stündlich (Forschungstakt) (Grundforschung und Planungsbuero, von der Spielwelt
/// gerechnet) und durch Uebung: je 100 m verbautes Holz +5 Punkte auf Mauerwerk, hoechstens die Haelfte der Kosten.
/// </summary>
public sealed class Forschungsabteilung
{
    private const double Genauigkeit = 1e-9;

    private readonly Kasse _kasse;
    private readonly HashSet<string> _fertig = new();
    private readonly Dictionary<string, double> _punkte = new();
    private readonly Dictionary<string, double> _boost = new();
    private readonly List<string> _schlange = new();

    public Forschungsabteilung(Forschungsregeln regeln, Kasse kasse)
    {
        Regeln = regeln;
        _kasse = kasse;
    }

    public Forschungsregeln Regeln { get; }

    /// <summary>Im Sandkasten ist alles erforscht.</summary>
    public bool AllesFrei { get; set; }

    public IReadOnlySet<string> Fertig => _fertig;

    /// <summary>Warteschlange; der erste Eintrag wird gerade erforscht.</summary>
    public IReadOnlyList<string> Schlange => _schlange;

    /// <summary>Spezialisierung (Norman R35): Tempofaktor je Forschungsthema (1 = normal).</summary>
    public Func<string, double> Themenfaktor { get; set; } = _ => 1;

    public IReadOnlyDictionary<string, double> Punkte => _punkte;

    public IReadOnlyDictionary<string, double> Boost => _boost;

    /// <summary>Forschungspunkte am letzten Tag (fuer die Anzeige).</summary>
    public double LetzteRate { get; private set; }

    public event Action? Geaendert;

    /// <summary>Eine Forschung ist fertig (Id).</summary>
    public event Action<string>? Abgeschlossen;

    public bool Erforscht(string id) => AllesFrei || _fertig.Contains(id);

    /// <summary>
    /// Faktor aus fertigen Mini-Techs für eine Wirkung (R17-1): „forschung“, „bau“, „zimmerpreis“, „imbiss“, „anreise“,
    /// „strom“, „wasser“. Mehrere multiplizieren sich; ohne passende Forschung 1.
    /// </summary>
    public double Faktor(string wirkung) => _fertig.Select(id => Regeln.Finde(id)?.Wirkung)
        .Aggregate(1.0, (f, w) => w is not null && w.TryGetValue(wirkung, out var x) ? f * x : f);

    public double PunkteVon(string id) => _punkte.GetValueOrDefault(id);

    /// <summary>Darf dieses Material gebaut werden? Materialien ohne Forschung (Holz) immer.</summary>
    public bool MaterialFrei(string materialId) =>
        AllesFrei || Regeln.Projekte.Where(p => p.Material == materialId).All(p => _fertig.Contains(p.Id));

    /// <summary>Welche Forschung ein Material freischaltet (fuer Hinweise).</summary>
    public Forschungsprojekt? FuerMaterial(string materialId) => Regeln.Projekte.FirstOrDefault(p => p.Material == materialId);

    /// <summary>Warum diese Forschung (noch) nicht eingereiht werden kann; null = geht.</summary>
    public string? Grund(string id)
    {
        var p = Regeln.Finde(id);
        if (p is null) return T("Diese Forschung gibt es nicht.");
        if (Erforscht(id)) return T("Schon erforscht.");
        if (_schlange.Contains(id)) return T("Steht schon in der Warteschlange.");
        if (_schlange.Count >= Regeln.Warteschlange) return T("Die Warteschlange ist voll ({0} Plätze).", Regeln.Warteschlange);
        var fehlt = p.Voraussetzungen.Where(v => !Erforscht(v) && !_schlange.Contains(v)).Select(v => Regeln.Finde(v)?.Name ?? v).ToList();
        if (fehlt.Count > 0) return T("Braucht zuerst: {0}.", string.Join(", ", fehlt));
        return _kasse.Grund(p.Euro);
    }

    /// <summary>Einreihen und bezahlen.</summary>
    public bool Einreihen(string id, out string? grund)
    {
        grund = Grund(id);
        if (grund is not null) return false;
        var p = Regeln.Finde(id)!;
        if (!_kasse.Bezahlen(Buchungsgruppe.Forschung, T("Forschung: {0}", p.Name), p.Euro, out grund)) return false;
        _schlange.Add(id);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Was für diese Forschung noch einzureihen ist, in der richtigen Reihenfolge: fehlende Voraussetzungen, dann sie selbst.</summary>
    public IReadOnlyList<Forschungsprojekt> FehlenderPfad(string id) =>
        Forschungsbaum.Pfad(Regeln, id).Where(p => !Erforscht(p.Id) && !_schlange.Contains(p.Id)).ToList();

    /// <summary>Warum die Forschung samt fehlender Voraussetzungen nicht eingereiht werden kann; null = geht.</summary>
    public string? GrundMitPfad(string id)
    {
        var pfad = FehlenderPfad(id);
        if (pfad.Count <= 1) return Grund(id);
        int frei = Regeln.Warteschlange - _schlange.Count;
        if (pfad.Count > frei)
            return T("Zu wenig Platz in der Warteschlange: {0} Forschungen nötig, {1} Plätze frei.", pfad.Count, Math.Max(0, frei));
        return _kasse.Grund(pfad.Sum(p => p.Euro));
    }

    /// <summary>
    /// Einreihen samt allen fehlenden Voraussetzungen davor (Norman 30.12.2026). Ganz oder gar nicht: Reichen Geld oder Plätze
    /// nicht für alle, passiert nichts.
    /// </summary>
    public bool EinreihenMitPfad(string id, out string? grund)
    {
        grund = GrundMitPfad(id);
        if (grund is not null) return false;
        foreach (var p in FehlenderPfad(id))
            if (!Einreihen(p.Id, out grund)) return false;
        return true;
    }

    /// <summary>
    /// Reihenfolge der Warteschlange aendern (Norman 09.12.2026, T-46). Punkte und Uebung bleiben beim Projekt; was ein
    /// anderes Projekt der Schlange voraussetzt, bleibt davor.
    /// </summary>
    public bool Verschieben(string id, int platz, out string? grund)
    {
        grund = null;
        if (!_schlange.Contains(id)) return false;
        var neu = _schlange.Where(x => x != id).ToList();
        neu.Insert(Math.Clamp(platz, 0, neu.Count), id);
        for (int i = 0; i < neu.Count; i++)
        {
            var p = Regeln.Finde(neu[i])!;
            var spaeter = p.Voraussetzungen.FirstOrDefault(v => neu.IndexOf(v) > i);
            if (spaeter is null) continue;
            grund = T("Geht nicht: {0} braucht zuerst {1}.", p.Name, Regeln.Finde(spaeter)?.Name ?? spaeter);
            return false;
        }
        _schlange.Clear();
        _schlange.AddRange(neu);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Was beim Abbrechen aus der Warteschlange fliegt: die Forschung selbst und alles Eingereihte, das sie braucht.</summary>
    public IReadOnlyList<Forschungsprojekt> FliegtRaus(string id)
    {
        if (!_schlange.Contains(id)) return Array.Empty<Forschungsprojekt>();
        var weg = new List<string> { id };
        foreach (var andere in _schlange)
            if (Regeln.Finde(andere)!.Voraussetzungen.Any(weg.Contains)) weg.Add(andere);
        return weg.Select(w => Regeln.Finde(w)!).ToList();
    }

    /// <summary>Aus der Warteschlange nehmen. Das Geld kommt voll zurück, die Punkte bleiben erhalten (Annahme F-A4).
    /// Was eine noch eingereihte Forschung voraussetzt, fliegt mit raus.</summary>
    public bool Abbrechen(string id)
    {
        if (!_schlange.Contains(id)) return false;
        foreach (var p in FliegtRaus(id))
        {
            _schlange.Remove(p.Id);
            _kasse.Buchen(Buchungsgruppe.Forschung, T("Forschung abgebrochen: {0}", p.Name), p.Euro);
        }
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Um 0:00 fuer den vergangenen Tag. <paramref name="punkte"/>: Grundforschung plus Planungsbuero;
    /// <paramref name="meterJeMaterial"/>: was insgesamt aus welchem Material steht (fuer die Uebung).</summary>
    /// <param name="rate">Punkte je Tag für die Anzeige (Tage bis fertig); ohne Angabe = <paramref name="punkte"/>. Im Spiel kommen
    /// die Punkte laufend über <see cref="Forschen"/> (Normans Test 0.9, T-197); dann ist <paramref name="punkte"/> 0.</param>
    public void Tagesabschluss(double punkte, IReadOnlyDictionary<string, double> meterJeMaterial, List<Meldung> meldungen, double? rate = null)
    {
        if (AllesFrei) return;
        LetzteRate = rate ?? punkte;
        foreach (var p in Regeln.Projekte.Where(p => p.BoostAus is not null && !_fertig.Contains(p.Id)))
        {
            double ziel = Math.Min(Math.Floor(meterJeMaterial.GetValueOrDefault(p.BoostAus!) / Regeln.BoostMeter) * Regeln.BoostFp,
                p.Fp * Regeln.BoostHoechstensAnteil);
            double neu = ziel - _boost.GetValueOrDefault(p.Id);
            if (neu <= 0) continue;
            _boost[p.Id] = ziel;
            _punkte[p.Id] = Math.Min(p.Fp, PunkteVon(p.Id) + neu);
        }
        Forschen(punkte, meldungen);
    }

    /// <summary>Punkte auf die Schlange verteilen (vorne zuerst); was fertig wird, meldet sich. Im Spiel laufend über den Tag
    /// (Normans Test 0.9, T-197: der Balken soll mitlaufen, nicht erst um Mitternacht springen).</summary>
    public void Forschen(double punkte, List<Meldung> meldungen)
    {
        // Spezialisierung (Norman R35): im passenden Thema zählt jeder Punkt mehr.
        if (AllesFrei || _schlange.Count == 0) return;
        int vorher = Prozent(), fertigVorher = _fertig.Count;
        double gutschrift = Gutschrift, rest = punkte + gutschrift;
        Gutschrift = 0;
        while (_schlange.Count > 0)
        {
            var p = Regeln.Finde(_schlange[0])!;
            double fehlt = p.Fp - PunkteVon(p.Id);
            double faktor = Math.Max(Genauigkeit, Themenfaktor(p.Thema));
            double dazu = Math.Min(rest * faktor, Math.Max(0, fehlt));
            _punkte[p.Id] = PunkteVon(p.Id) + dazu;
            rest -= dazu / faktor;
            if (PunkteVon(p.Id) + Genauigkeit < p.Fp) break;
            _schlange.RemoveAt(0);
            _fertig.Add(p.Id);
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Forschung fertig: {0}. {1}", p.Name, p.Bringt)));
            Abgeschlossen?.Invoke(p.Id);
        }
        Gutschrift = Math.Min(Math.Max(0, rest), gutschrift); // Belohnungs-FP gehen nicht verloren, wenn die Schlange leer wird
        // Laufend aufgerufen: nur melden, wenn sich die Anzeige (ganzes Prozent) ändert oder etwas fertig ist.
        if (Prozent() != vorher || _fertig.Count != fertigVorher) Geaendert?.Invoke();
    }

    private int Prozent() => _schlange.Count == 0 ? -1
        : (int)(100 * PunkteVon(_schlange[0]) / Math.Max(Genauigkeit, Regeln.Finde(_schlange[0])!.Fp));

    /// <summary>Tage bis fertig bei der letzten Rate (null = steht still).</summary>
    public double? TageBisFertig(string id, double rate)
    {
        var p = Regeln.Finde(id);
        if (p is null || rate <= 0) return null;
        int platz = _schlange.IndexOf(id);
        if (platz < 0) return null;
        double vorher = _schlange.Take(platz).Sum(v => Regeln.Finde(v)!.Fp - PunkteVon(v));
        return Math.Ceiling((vorher + p.Fp - PunkteVon(id)) / rate);
    }

    /// <summary>Gutgeschriebene Forschungspunkte aus Belohnungen (R41-1), die in die nächste Forschung fließen.</summary>
    public double Gutschrift { get; set; }

    public void Leeren()
    {
        Gutschrift = 0;
        _fertig.Clear();
        _punkte.Clear();
        _boost.Clear();
        _schlange.Clear();
        LetzteRate = 0;
        Geaendert?.Invoke();
    }

    public void Setzen(IEnumerable<string> fertig, IEnumerable<KeyValuePair<string, double>> punkte,
        IEnumerable<KeyValuePair<string, double>> boost, IEnumerable<string> schlange, double letzteRate)
    {
        Leeren();
        foreach (var f in fertig.Where(f => Regeln.Finde(f) is not null)) _fertig.Add(f);
        foreach (var p in punkte) _punkte[p.Key] = p.Value;
        foreach (var b in boost) _boost[b.Key] = b.Value;
        _schlange.AddRange(schlange.Where(s => Regeln.Finde(s) is not null && !_fertig.Contains(s)));
        LetzteRate = letzteRate;
        Geaendert?.Invoke();
    }
}
