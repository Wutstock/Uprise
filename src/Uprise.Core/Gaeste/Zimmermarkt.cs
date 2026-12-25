using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Ein freies Zimmer, wie es ein Gast sieht: Preis, Zahlungsbereitschaft, ob ein Bad erreichbar ist.</summary>
public sealed record Zimmerangebot(Raum Raum, double Preis, double Bereitschaft, bool Mangelhaft)
{
    /// <summary>Wie gern er bucht: Bereitschaft geteilt durch Preis (ueber 1 = guenstig).</summary>
    public double Verhaeltnis => Preis <= 0 ? 0 : Bereitschaft / Preis;
}

/// <summary>
/// Preise, Bad-Versorgung und Zimmerwahl (Bauplan 0.4, Abschnitt 11.2; Zahlenpaket 6, 8.1, 9.1): Grundpreis × Groesse;
/// ein Bad versorgt je nach Breite 4 bis 8 Zimmer (R14-1) in seiner Reichweite über Gang und Treppe (Stufe 0.7, Teil B);
/// ohne Bad nur Tiefstpreis.
/// </summary>
public sealed class Zimmermarkt
{
    /// <summary>Eigener Preis: zwischen der Haelfte und dem Doppelten des Grundpreises, in 5-€-Schritten (Annahme H-A3).</summary>
    public const double PreisMin = 0.5, PreisMax = 2.0, PreisSchritt = 5;

    private readonly Raumplan _plan;
    private readonly Gaesteregeln _regeln;
    private readonly Naehe _naehe;
    private readonly Dictionary<string, double> _preise = new();

    public Zimmermarkt(Raumplan plan, Gaesteregeln regeln, Naehe naehe)
    {
        _plan = plan;
        _regeln = regeln;
        _naehe = naehe;
    }

    /// <summary>Pflicht erfuellt (Stufe 0.5: Strom und Wasser)? Ohne: Tiefstpreis, Zufriedenheit hoechstens 30; ein Bad ohne
    /// Wasser ist zu (Bauplan 0.5, 6.1). Setzt die Spielwelt; ohne Angabe ist alles versorgt.</summary>
    public Func<Raum, bool> Versorgt { get; set; } = _ => true;

    /// <summary>Benutzbare, erreichbare Zimmer.</summary>
    public IEnumerable<Raum> Zimmer => _plan.Raeume
        .Where(r => r.Benutzbar && _plan.Katalog[r.ArtId].IstZimmer && _regeln.ZimmerVon(r.ArtId) is not null && _plan.Erreichbar(r));

    /// <summary>+5 % je Meter ueber der Mindestbreite, hoechstens +25 % (Zahlenpaket 6).</summary>
    public double Groessenfaktor(Raum r) =>
        1 + Math.Min(_regeln.GroesserHoechstens, _regeln.GroesserJeMeter * Math.Max(0, r.BreiteM - _plan.Katalog[r.ArtId].MinBreiteM));

    /// <summary>Welche Zimmer ein Bad haben: Baeder der Reihe nach, jedes an die naechsten Zimmer, hoechstens 4.</summary>
    public IReadOnlySet<int> MitBad() => BadZuteilung().Keys.ToHashSet();

    /// <summary>Welches Bad welches Zimmer versorgt: Zimmer-Id → Bad-Id (auch für den Wirkbereich, T-75).</summary>
    public IReadOnlyDictionary<int, int> BadZuteilung()
    {
        var zimmer = Zimmer.OrderBy(r => r.Stockwerk).ThenBy(r => r.VonM).ToList();
        var baeder = _plan.Raeume.Where(r => r.Benutzbar && r.ArtId == "gemeinschaftsbad" && _plan.Erreichbar(r) && Versorgt(r)).OrderBy(r => r.Id).ToList();
        var frei = baeder.ToDictionary(b => b.Id, b => _regeln.ZimmerFuerBad(b.BreiteM));
        var mit = new Dictionary<int, int>();
        foreach (var z in zimmer)
        {
            var bad = baeder.Where(b => frei[b.Id] > 0 && _naehe.Wert(b, z) is not null)
                .OrderBy(b => _naehe.Wegmeter(b, z)).ThenBy(b => b.Id).FirstOrDefault();
            if (bad is null) continue;
            frei[bad.Id]--;
            mit[z.Id] = bad.Id;
        }
        return mit;
    }

    /// <summary>Preis je Nacht (fester Grundpreis bis „Buchhaltung 1“); ohne Bad der Tiefstpreis.</summary>
    public double Preis(Raum r, bool mangelhaft)
    {
        double grund = _regeln.ZimmerVon(r.ArtId)!.Grundpreis;
        return Math.Round(mangelhaft ? grund * _regeln.TiefstpreisAnteil : PreisVon(r.ArtId) * Groessenfaktor(r) + Aufpreis(r), 2);
    }

    /// <summary>Aufpreis aufgerüsteter Zimmerteile (Bauplan 0.8 Teil C); setzt die Spielwelt.</summary>
    public Func<Raum, double> Aufpreis { get; set; } = _ => 0;

    /// <summary>Preis je Nacht fuer ein Zimmer dieser Art in Mindestbreite: eigener Preis oder Grundpreis.</summary>
    public double PreisVon(string art) => _preise.TryGetValue(art, out var p) ? p : _regeln.ZimmerVon(art)?.Grundpreis ?? 0;

    /// <summary>Eigene Preise (nur abweichende).</summary>
    public IReadOnlyDictionary<string, double> Preise => _preise;

    /// <summary>Preis setzen (nach „Buchhaltung 1“, das prueft die Spielwelt); wird auf erlaubte Grenzen und 5 € gerundet.</summary>
    public double PreisSetzen(string art, double euro)
    {
        double grund = _regeln.ZimmerVon(art)?.Grundpreis ?? throw new ArgumentException(art);
        double p = Math.Clamp(Math.Round(euro / PreisSchritt) * PreisSchritt, Math.Ceiling(grund * PreisMin / PreisSchritt) * PreisSchritt,
            Math.Floor(grund * PreisMax / PreisSchritt) * PreisSchritt);
        if (Math.Abs(p - grund) < 1e-9) _preise.Remove(art);
        else _preise[art] = p;
        return p;
    }

    public void PreiseSetzen(IEnumerable<KeyValuePair<string, double>> preise)
    {
        _preise.Clear();
        foreach (var p in preise.Where(p => _regeln.ZimmerVon(p.Key) is not null)) PreisSetzen(p.Key, p.Value);
    }

    public double Bereitschaft(Raum r, Gaesteklasse klasse, double zahlungsfaktor) =>
        (_regeln.ZimmerVon(r.ArtId)!.Grundpreis * Groessenfaktor(r) + Aufpreis(r)) * klasse.Faktor(r.ArtId) * zahlungsfaktor;

    /// <summary>Alle freien Zimmer aus Sicht dieses Gasts.</summary>
    public IReadOnlyList<Zimmerangebot> Angebote(Gaesteklasse klasse, IReadOnlySet<int> belegt, double zahlungsfaktor)
    {
        var mitBad = MitBad();
        return Zimmer.Where(r => !belegt.Contains(r.Id) && klasse.Nimmt(r.ArtId, r.Stockwerk))
            .Select(r => (Raum: r, Mangel: !mitBad.Contains(r.Id) || !Versorgt(r)))
            .Select(x => new Zimmerangebot(x.Raum, Preis(x.Raum, x.Mangel), Bereitschaft(x.Raum, klasse, zahlungsfaktor), x.Mangel))
            .ToList();
    }

    /// <summary>
    /// Der Gast nimmt das Zimmer mit dem besten Verhaeltnis aus Bereitschaft und Preis. Liegt der Preis darueber, bucht er
    /// mit sinkender Wahrscheinlichkeit: 10 % zu teuer = 70 %, ab 33 % zu teuer gar nicht (Annahme E-A3).
    /// </summary>
    public static Zimmerangebot? Waehlen(IReadOnlyList<Zimmerangebot> angebote, Random zufall)
    {
        var bestes = Wunsch(angebote);
        if (bestes is null) return null;
        double zuTeuer = 1 / bestes.Verhaeltnis - 1;
        double chance = zuTeuer <= 0 ? 1 : Math.Max(0, 1 - 3 * zuTeuer);
        return zufall.NextDouble() < chance ? bestes : null;
    }

    /// <summary>Das Zimmer, das der Gast am liebsten nähme (bestes Verhältnis aus Bereitschaft und Preis), auch wenn es ihm zu
    /// teuer ist; für die Meldung „zieht weiter: zu teuer“ (Normans Test 0.6, T-114). Bei gleichem Verhältnis nimmt er das
    /// höhere Zimmer (Aussicht, Bauplan 0.9 Teil D, Annahme Q7).</summary>
    public static Zimmerangebot? Wunsch(IReadOnlyList<Zimmerangebot> angebote) =>
        angebote.OrderByDescending(a => Math.Round(a.Verhaeltnis, 6)).ThenByDescending(a => a.Raum.Stockwerk).ThenBy(a => a.Raum.Id).FirstOrDefault();
}
