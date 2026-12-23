using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Belegung eines Tages fuer die Berichte: belegte Zimmer in der Nacht und vorhandene Zimmer.</summary>
public sealed record Belegungstag(int Tag, int Belegt, int Zimmer);

/// <summary>
/// Gaeste im Motel (Bauplan 0.4, Abschnitt 11): Ankunft nach Plan, Check-in an der Rezeption (6–22 Uhr, 12 je Kraft und Tag),
/// Zimmerwahl, Abreise um 10 Uhr mit Bezahlen und Bewertung. Wer nicht unterkommt, zieht weiter; das meldet der Tagesabschluss
/// gesammelt. Nur im Motel angemeldet.
/// </summary>
public sealed class Gaestesystem : ISpielsystem
{
    /// <summary>So lange steht ein neuer Gast sichtbar an der Rezeption (Spielminuten).</summary>
    public const double RezeptionMinuten = 30;

    private const double Genauigkeit = 1e-6;

    private readonly Gaesteregeln _regeln;
    private readonly Raumplan _plan;
    private readonly Kasse _kasse;
    private readonly Aussenanlagen _aussen;
    private readonly Bewertungssystem _bewertung;
    private readonly Zimmermarkt _markt;
    private readonly Zufriedenheit _zufriedenheit;
    private readonly Andrang _andrang;
    private readonly Anreise _anreise;
    private readonly Func<double> _minuten;
    private readonly Func<int> _startzahl;
    private readonly Func<IReadOnlyList<Belegschaft.Mitarbeiter>> _personal;
    private readonly List<Gast> _gaeste = new();
    private readonly List<Ankunft> _heute = new();
    private readonly Dictionary<string, int> _weitergezogen = new();
    private readonly List<Belegungstag> _belegung = new();

    public Gaestesystem(Gaesteregeln regeln, Raumplan plan, Kasse kasse, Aussenanlagen aussen, Bewertungssystem bewertung,
        Func<double> spielminuten, Func<int> startzahl, Func<IReadOnlyList<Belegschaft.Mitarbeiter>> personal)
    {
        _regeln = regeln;
        _plan = plan;
        _kasse = kasse;
        _aussen = aussen;
        _bewertung = bewertung;
        Naehe = new Naehe(plan, regeln.Naehe);
        _markt = new Zimmermarkt(plan, regeln, Naehe);
        _zufriedenheit = new Zufriedenheit(regeln);
        _andrang = new Andrang(regeln, plan);
        _anreise = new Anreise(regeln);
        _minuten = spielminuten;
        _startzahl = startzahl;
        _personal = personal;
        Imbisse = new Imbissreichweite(plan, Naehe, r => Versorgt(r), () => personal().Count(k => k.Rolle == "imbiss"),
            () => personal().Count(k => k.Rolle == "koch"), regeln.Restaurant.KraefteJeRaum);
    }

    public Gaesteregeln Regeln => _regeln;

    /// <summary>Fensterlicht, Seufzer und sichtbare Schlange (Bauplan 0.7, Teil E).</summary>
    public Lebenszeichen Leben => _leben ??= new Lebenszeichen(_regeln.Leben, _regeln.Warten);

    private Lebenszeichen? _leben;

    /// <summary>Ansicht „Nähe“: Zimmer nach Weglänge zu Imbiss oder Bad (Bauplan 0.7, Teil F).</summary>
    public Naehekarte Naehekarte => _naehekarte ??= new Naehekarte(_plan, Naehe, _regeln.Leben);

    private Naehekarte? _naehekarte;

    public Zimmermarkt Markt => _markt;

    public Anreise Anreise => _anreise;

    public Bewertungssystem Bewertung => _bewertung;

    /// <summary>Im Sandkasten aus: keine Gaeste.</summary>
    public bool Aktiv { get; set; }

    /// <summary>Zahlungsbereitschaft × Schwierigkeit (Zahlenpaket 12).</summary>
    public double Zahlungsfaktor { get; set; } = 1;

    /// <summary>Ansprueche × Schwierigkeit: wie stark Schlechtes abzieht (Zahlenpaket 12).</summary>
    public double Ansprueche { get; set; } = 1;

    public IReadOnlyList<Gast> Gaeste => _gaeste;

    /// <summary>Wer heute noch kommt.</summary>
    public IReadOnlyList<Ankunft> Ankuenfte => _heute;

    public IReadOnlyDictionary<string, int> Weitergezogen => _weitergezogen;

    public IReadOnlyList<Belegungstag> Belegung => _belegung;

    public int NaechsteId { get; private set; } = 1;

    public int CheckinsHeute { get; private set; }

    public int Stellplaetzebelegt => _gaeste.Count(g => g.Art == Anreiseart.Auto);

    public IReadOnlySet<int> BelegteZimmer => _gaeste.Select(g => g.ZimmerId).ToHashSet();

    /// <summary>Vermietbare Zimmer (benutzbar und erreichbar).</summary>
    public int ZimmerAnzahl => _markt.Zimmer.Count();

    public event Action? Geaendert;

    /// <summary>Gerundet: Die Uhr steht nach vielen Schritten oft bei 23:59,9999 statt 0:00; ohne Rundung kaemen die Gaeste
    /// des neuen Tages alle noch „gestern um Mitternacht“ an.</summary>
    private Kalender Jetzt => new(Math.Round(_minuten(), 4));

    /// <summary>Uhrzeit der Gäste (für die Figuren, Stufe 0.7 Teil D).</summary>
    public Kalender Uhrzeit => Jetzt;

    // ---------- Rezeption ----------

    public int Rezeptionskraefte => _personal().Count(k => k.Rolle == "rezeption");

    /// <summary>Gibt es eine benutzbare, erreichbare Rezeption?</summary>
    public bool RezeptionDa => _plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar && _plan.Erreichbar(r));

    /// <summary>Besetzt? Eine Kraft arbeitet 6–22 Uhr, ab zwei Kraeften rund um die Uhr.</summary>
    public bool RezeptionOffen(int stunde) =>
        Rezeptionskraefte >= 2 || Rezeptionskraefte == 1 && stunde >= _regeln.Rezeption.VonStunde && stunde < _regeln.Rezeption.BisStunde;

    /// <summary>Ist die Rezeption gerade besetzt (Uhrzeit jetzt)? Für die Figur am Tresen (T-98).</summary>
    public bool RezeptionJetztOffen => RezeptionOffen(Jetzt.Stunde);

    /// <summary>Grund „nachts zu“ mit den Dienstzeiten einer Kraft (T-98).</summary>
    public string RezeptionZuGrund => T("Rezeption nachts zu ({0}–{1} Uhr besetzt)", _regeln.Rezeption.VonStunde, _regeln.Rezeption.BisStunde);

    /// <summary>Schild am leeren Tresen: „geschlossen · 6–22 Uhr“ (T-98).</summary>
    public string RezeptionNachtsSchild => T("geschlossen · {0}–{1} Uhr", _regeln.Rezeption.VonStunde, _regeln.Rezeption.BisStunde);

    public int CheckinsMoeglich => (int)(Rezeptionskraefte * _regeln.Rezeption.CheckinsJeKraft * RezeptionsFaktor * Arbeitsfaktor("rezeption"));

    /// <summary>Arbeitsfaktor einer Rolle: 1, überlastet 0,8 (Stufe 0.6, Teil E).</summary>
    public Func<string, double> Arbeitsfaktor { get; set; } = _ => 1;

    /// <summary>Pflicht je Raum (Stufe 0.5); siehe <see cref="Zimmermarkt.Versorgt"/>.</summary>
    public Func<Raum, bool> Versorgt { get => _markt.Versorgt; set => _markt.Versorgt = value; }

    /// <summary>Rezeption ohne Strom schafft nur die Haelfte (Bauplan 0.5, 6.1).</summary>
    public double OhneStromFaktor { get; set; } = 0.5;

    private double RezeptionsFaktor =>
        _plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar) && !_plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar && Versorgt(r))
            ? OhneStromFaktor : 1;

    /// <summary>
    /// Warum ein Raum gerade geschlossen ist (Norman 10.12.2026, T-57: Absperrband): Imbiss ohne Strom/Wasser oder ohne
    /// Imbisskraft, Bad ohne Wasser. null = offen (oder ein Raum, der nicht schliesst, z. B. ein Zimmer zum Tiefstpreis).
    /// </summary>
    public string? GeschlossenWeil(Raum r)
    {
        if (!r.Benutzbar) return null;
        return r.ArtId switch
        {
            "imbiss" or Imbissreichweite.Restaurant when !Versorgt(r) => Texte.Sprache.T("kein Strom oder Wasser"),
            "imbiss" when r.Benutzbar && Imbisse.Offene().All(i => i.Id != r.Id) => Texte.Sprache.T("kein Personal"),
            Imbissreichweite.Restaurant when r.Benutzbar && Imbisse.Offene().All(i => i.Id != r.Id)
                => Texte.Sprache.T("zu wenig Küchenpersonal (2 je Restaurant)"),
            "gemeinschaftsbad" when !Versorgt(r) => Texte.Sprache.T("kein Wasser oder Strom"),
            _ => null,
        };
    }

    /// <summary>
    /// Wirkbereich (Norman 10.12.2026, Spieltest 0.5, T-75): welche Gästezimmer dieser Raum versorgt. Ein Bad versorgt
    /// bis zu 4 Zimmer auf seinem und den Nachbarstockwerken, ein offener Imbiss die Zimmer in seiner Reichweite (Stufe 0.6, Teil D). Andere Räume: leer.
    /// </summary>
    public IReadOnlyList<int> Wirkbereich(Raum raum) => raum.ArtId switch
    {
        "gemeinschaftsbad" => _markt.BadZuteilung().Where(z => z.Value == raum.Id).Select(z => z.Key).OrderBy(id => id).ToList(),
        "imbiss" or Imbissreichweite.Restaurant when Imbisse.Offene() is var offene && offene.Any(i => i.Id == raum.Id)
            => _markt.Zimmer.Where(z => Imbisse.Fuer(z, offene)?.Id == raum.Id).Select(z => z.Id).OrderBy(id => id).ToList(),
        _ => Array.Empty<int>(),
    };

    /// <summary>Laeuft irgendein Imbiss (Raum da und eine Imbisskraft)?</summary>
    public bool ImbissOffen => Imbisse.Offene().Count > 0;

    /// <summary>Nähe und Reichweite der Dienste in Wegmetern (Stufe 0.7, Teil B).</summary>
    public Naehe Naehe { get; }

    /// <summary>Reichweite der Imbisse (Stufe 0.6, Teil D; seit 0.7 nach Weglänge).</summary>
    public Imbissreichweite Imbisse { get; }

    /// <summary>Gäste, deren Zimmer ein offener Imbiss erreicht (nur sie kaufen dort).</summary>
    public int GaesteMitImbiss()
    {
        var offene = Imbisse.Offene();
        if (offene.Count == 0) return 0;
        return _gaeste.Count(g => _plan.Finde(g.ZimmerId) is { } z && Imbisse.Fuer(z, offene) is not null);
    }

    /// <summary>Gaeste, die gerade an der Rezeption stehen (fuer die Anzeige).</summary>
    public IEnumerable<Gast> AnDerRezeption
    {
        get
        {
            var k = Jetzt;
            double imTag = k.Spielminuten % Kalender.MinutenJeTag;
            return _gaeste.Where(g => g.AnkunftTag == k.Tag && imTag - g.AnkunftMinute < RezeptionMinuten && imTag >= g.AnkunftMinute);
        }
    }

    // ---------- Tag ----------

    /// <summary>Neues Spiel oder Laden mitten am Tag: Plan fuer heute, nur Ankuenfte nach jetzt.</summary>
    public void Beginnen()
    {
        if (!Aktiv) return;
        var k = Jetzt;
        double imTag = k.Spielminuten % Kalender.MinutenJeTag;
        _heute.Clear();
        _heute.AddRange(PlanFuer(k).Where(a => a.Minute >= imTag));
        GaengePlanen(k.Tag);
        Geaendert?.Invoke();
    }

    /// <summary>Um 0:00, nach den laufenden Kosten: Belegung und Imbiss von gestern, Meldung ueber Weitergezogene, Plan fuer heute.</summary>
    public void NeuerTag(Kalender heute, List<Meldung> meldungen)
    {
        if (!Aktiv) return;
        int gestern = heute.Tag - 1;
        _belegung.Add(new Belegungstag(gestern, _gaeste.Count, ZimmerAnzahl));
        _belegung.RemoveAll(b => b.Tag < gestern - Kasse.AufbewahrenTage);
        AndrangRechnen(gestern);
        foreach (var b in Gestern.Berichte.Where(b => b.Aufgegeben > 0))
            if (_plan.Finde(b.RaumId) is { } dienst)
                meldungen.Add(new Meldung(Meldungsart.Hinweis, T("{0}: Gestern haben {1} Gäste in der Schlange aufgegeben. Breiter bauen oder einen zweiten in der Nähe.",
                    _plan.Katalog[dienst.ArtId].Name, b.Aufgegeben), (dienst.VonM + dienst.BisM) / 2.0, dienst.BodenM(_plan.Katalog.RaumhoeheM) + 1));
        if (WeitergezogenText() is { } text) meldungen.Add(new Meldung(Meldungsart.Hinweis, text));
        _weitergezogen.Clear();
        CheckinsHeute = 0;
        _heute.Clear();
        _heute.AddRange(PlanFuer(heute));
        _rezeptionFrei.Clear();
        GaengePlanen(heute.Tag);
        Geaendert?.Invoke();
    }

    private List<Ankunft> PlanFuer(Kalender k) => _anreise.Plan(_startzahl(), k.Tag, k.Jahreszeit, _bewertung.Bewertung,
        _aussen.HaltestelleStufe, Math.Max(0, Stellplaetze - Stellplaetzebelegt), RufWirkt ? _bewertung.RufWirksam : null,
        HoechstesStockwerk, Wetterfaktor(k.Tag));

    /// <summary>Anreise-Faktor des Wetters für einen Tag (Paket Wetter, Teil E); setzt die Spielwelt, 1 = ohne Wetter.</summary>
    public Func<int, double> Wetterfaktor { get; set; } = _ => 1;

    /// <summary>Oberstes Stockwerk mit einem fertigen, stehenden Raum (Stufe 0.9b: „der Turm wird gesehen“).</summary>
    public int HoechstesStockwerk =>
        _plan.Raeume.Where(r => !r.ImBau && !_plan.Eingestuerzt(r)).Select(r => r.Stockwerk).DefaultIfEmpty(0).Max();

    /// <summary>Ruf wirkt auf Anreise und Zahlungsbereitschaft (Stufe 0.6, Teil J); die Spielwelt schaltet es im Motel ein.</summary>
    public bool RufWirkt { get; set; }

    /// <summary>
    /// Wirken Nähe-Bonus und Warteabzug der Stufe 0.7 auf die Zufriedenheit? Nur für den Vergleichslauf im Jahrestest
    /// (Prüffall 85, „wie 0.6“) abschaltbar; im Spiel immer an.
    /// </summary>
    public bool LebenWirkt { get; set; } = true;

    /// <summary>Faktoren aus Mini-Techs (R17-1): „zimmerpreis“, „imbiss“; setzt die Spielwelt.</summary>
    public Func<string, double> Forschungsfaktor { get; set; } = _ => 1;

    /// <summary>Was die Gäste im Haus je Nacht bringen: Zimmerpreis plus erwarteter Imbiss-Gewinn (Hochrechnung, T-95).</summary>
    public double EinnahmenJeNachtJetzt()
    {
        var offene = Imbisse.Offene();
        double essen = offene.Count == 0 ? 0 : _gaeste.Sum(g => _plan.Finde(g.ZimmerId) is { } z && Imbisse.Fuer(z, offene) is { } ort
            ? Essensgewinn(ort.ArtId) : 0);
        return _gaeste.Sum(g => g.PreisJeNacht) + essen;
    }

    /// <summary>Erwarteter Gewinn je Gast und Tag an diesem Ort zum Essen (Anteil × Arbeit × (Umsatz − Ware)).</summary>
    private double Essensgewinn(string art)
    {
        var r = Essensregeln(art);
        string rolle = art == Imbissreichweite.Restaurant ? "koch" : "imbiss";
        return r.Anteil * Arbeitsfaktor(rolle) * (r.Umsatz * Forschungsfaktor("imbiss") - r.Wareneinsatz);
    }

    private Gaesteregeln.ImbissDto Essensregeln(string art) => art == Imbissreichweite.Restaurant ? _regeln.Restaurant : _regeln.Imbiss;

    /// <summary>
    /// Stufe 0.7, Teil C: Andrang an Bad und Imbiss des vergangenen Tages. Wer beim Imbiss bedient wurde, kauft dort; wer
    /// lange warten musste oder aufgab, verliert etwas Zufriedenheit (bei der Abreise im Schnitt je Nacht).
    /// </summary>
    private void AndrangRechnen(int tag)
    {
        if (_geplantTag != tag) GaengePlanen(tag); // z. B. gleich nach dem Laden
        var ergebnis = _andrang.Ergebnis();
        Gestern = ergebnis;
        for (int i = 0; i < _gaeste.Count; i++)
            if (ergebnis.Abzug.TryGetValue(_gaeste[i].Id, out double minus))
                _gaeste[i] = _gaeste[i] with { Warteabzug = _gaeste[i].Warteabzug + minus };
        EssenBuchen(tag, double.PositiveInfinity);
    }

    /// <summary>R28-1: Was heute schon an Essen gebucht ist (Tag, Gäste im Imbiss, Gäste im Restaurant); für den Spielstand.</summary>
    public (int Tag, int Imbiss, int Restaurant) EssenGebucht { get; set; } = (-1, 0, 0);

    /// <summary>
    /// R28-1 (Norman 21.12.2026): Zwischenabrechnung alle paar Stunden. Jeder Gast zahlt seinen Anteil am Nachtpreis (höchstens
    /// den ganzen Aufenthalt, der Rest kommt bei der Abreise), Imbiss und Restaurant buchen, wer bis <paramref name="bisMinute"/>
    /// fertig gegessen hat.
    /// </summary>
    public void Zwischenabrechnung(int tag, double bisMinute, double anteil)
    {
        if (!Aktiv) return;
        for (int i = 0; i < _gaeste.Count; i++)
        {
            var g = _gaeste[i];
            double teil = Math.Round(Math.Min(g.PreisJeNacht * anteil, g.Gesamtpreis - g.Bezahlt), 2);
            if (teil < 0.005 || _plan.Finde(g.ZimmerId) is null) continue;
            _kasse.Buchen(Buchungsgruppe.Zimmer, ZimmerText(_regeln.Klasse(g.KlasseId)), teil, g.ZimmerId, tag);
            _gaeste[i] = g with { Bezahlt = g.Bezahlt + teil };
        }
        if (_geplantTag == tag) EssenBuchen(tag, bisMinute);
    }

    private static string ZimmerText(Gaesteklasse klasse) => T("Zimmer {0}", klasse.Name);

    /// <summary>Bucht die Essen bis zur Minute, die noch nicht gebucht sind.</summary>
    private void EssenBuchen(int tag, double bisMinute)
    {
        var ergebnis = _andrang.Ergebnis();
        var fertig = ergebnis.Gaenge.Where(g => !g.Aufgegeben && g.Fertig <= bisMinute && ergebnis.Gegessen.Contains(g.GastId)
                && _plan.Finde(g.DienstId) is { } r && Imbissreichweite.IstEssen(r.ArtId))
            .Select(g => g.GastId).Distinct().ToList();
        int restaurant = fertig.Count(ergebnis.ImRestaurant.Contains), imbiss = fertig.Count - restaurant;
        var schon = EssenGebucht.Tag == tag ? EssenGebucht : (Tag: tag, Imbiss: 0, Restaurant: 0);
        EssenGebucht = (tag, imbiss, restaurant);
        int neuImbiss = imbiss - schon.Imbiss, neuRestaurant = restaurant - schon.Restaurant;
        double faktor = Forschungsfaktor("imbiss");
        if (neuImbiss != 0)
        {
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Imbiss: {0} Gäste", neuImbiss), neuImbiss * _regeln.Imbiss.Umsatz * faktor, tag: tag);
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Imbiss: Wareneinsatz"), -neuImbiss * _regeln.Imbiss.Wareneinsatz, tag: tag);
        }
        if (neuRestaurant != 0)
        {
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Restaurant: {0} Gäste", neuRestaurant), neuRestaurant * _regeln.Restaurant.Umsatz * faktor, tag: tag);
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Restaurant: Wareneinsatz"), -neuRestaurant * _regeln.Restaurant.Wareneinsatz, tag: tag);
        }
    }

    /// <summary>Für welchen Tag die Gänge geplant sind (−1 = noch keiner).</summary>
    private int _geplantTag = -1;

    /// <summary>Wann die Rezeptionskräfte heute wieder frei sind (Minute im Tag), Stufe 0.7, Teil D.</summary>
    private readonly List<double> _rezeptionFrei = new();

    /// <summary>
    /// Stufe 0.7, Teil D: Gänge aller Gäste für diesen Tag planen. Jeder Gast hat seinen eigenen Zufall (Startzahl, Tag,
    /// Gast), darum ergibt ein geladener Stand dieselben Gänge. Wer heute abreist, geht nur noch vor der Abreise.
    /// </summary>
    private void GaengePlanen(int tag)
    {
        _andrang.Leeren();
        _geplantTag = tag;
        foreach (var g in _gaeste.OrderBy(g => g.Id)) GaengeEintragen(g, tag);
    }

    private void GaengeEintragen(Gast g, int tag)
    {
        if (_plan.Finde(g.ZimmerId) is not { } zimmer) return;
        var offene = Imbisse.Offene();
        var bad = _markt.BadZuteilung().TryGetValue(zimmer.Id, out int badId) ? _plan.Finde(badId) : null;
        var imbiss = offene.Count == 0 ? null : Imbisse.Fuer(zimmer, offene);
        double ab = g.AnkunftTag == tag ? g.AnkunftMinute + g.Checkinwarte + Checkinminuten : 0;
        double bis = g.AbreiseTag <= tag ? _regeln.AbreiseStunde * 60 : Kalender.MinutenJeTag;
        double anteil = imbiss is null ? 0 : Essensregeln(imbiss.ArtId).Anteil * Arbeitsfaktor(imbiss.ArtId == Imbissreichweite.Restaurant ? "koch" : "imbiss");
        _andrang.Eintragen(g, zimmer, bad, imbiss, anteil, Zufall.Fuer(_startzahl(), tag, 70_000 + g.Id), ab, bis);
    }

    /// <summary>Wie lange ein Check-in dauert (Spielminuten, Bauplan 0.7 Teil C/D: 5).</summary>
    public double Checkinminuten => _regeln.Dienste.TryGetValue("rezeption", out var d) ? d.BedienMinuten : 5;

    /// <summary>Gänge zu Bad und Imbiss heute (für die Figuren, Teil D).</summary>
    public IReadOnlyList<Gang> GaengeHeute
    {
        get
        {
            if (_geplantTag != Jetzt.Tag) GaengePlanen(Jetzt.Tag);
            return _andrang.Ergebnis().Gaenge;
        }
    }

    /// <summary>Wie lange ein Gast, der jetzt ankommt, an der Rezeption warten müsste (alle Kräfte beschäftigt).</summary>
    private double RezeptionWarten(double minute)
    {
        while (_rezeptionFrei.Count < Math.Max(1, Rezeptionskraefte)) _rezeptionFrei.Add(0);
        return Math.Max(0, _rezeptionFrei.Min() - minute);
    }

    private void RezeptionBelegen(double minute, double warte)
    {
        int i = _rezeptionFrei.IndexOf(_rezeptionFrei.Min());
        _rezeptionFrei[i] = minute + warte + Checkinminuten;
    }

    /// <summary>Andrang an Bad und Imbiss gestern (Stufe 0.7, Teil C), für Raumfenster und Meldungen.</summary>
    public Andrangstag Gestern { get; private set; } = Andrangstag.Leer;

    /// <summary>Plätze eines Dienstes (Imbiss, Bad) nach seiner Breite.</summary>
    public int Plaetze(Raum dienst) => _andrang.Plaetze(dienst);

    /// <summary>„Gestern sind 3 Gäste weitergezogen: 2× kein Zimmer frei, 1× Rezeption nachts zu.“</summary>
    public string? WeitergezogenText()
    {
        int n = _weitergezogen.Values.Sum();
        if (n == 0) return null;
        string gruende = string.Join(", ", _weitergezogen.OrderByDescending(w => w.Value).Select(w => T("{0}× {1}", w.Value, w.Key)));
        return n == 1 ? T("Gestern ist 1 Gast weitergezogen: {0}.", gruende) : T("Gestern sind {0} Gäste weitergezogen: {1}.", n, gruende);
    }

    // ---------- Uhr ----------

    public double StundenBisZumNaechstenTermin
    {
        get
        {
            if (!Aktiv) return double.PositiveInfinity;
            var k = Jetzt;
            double imTag = k.Spielminuten % Kalender.MinutenJeTag;
            double naechste = double.PositiveInfinity;
            if (_heute.Count > 0) naechste = _heute[0].Minute;
            double abreise = _regeln.AbreiseStunde * 60;
            if (imTag < abreise && _gaeste.Any(g => g.AbreiseTag <= k.Tag)) naechste = Math.Min(naechste, abreise);
            return double.IsPositiveInfinity(naechste) ? naechste : Math.Max(0, (naechste - imTag) / 60);
        }
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        if (!Aktiv) return;
        var k = Jetzt;
        double imTag = k.Spielminuten % Kalender.MinutenJeTag;
        bool geaendert = Rauswerfen(k.Tag, meldungen);
        if (imTag + Genauigkeit >= _regeln.AbreiseStunde * 60)
            foreach (var g in _gaeste.Where(g => g.AbreiseTag <= k.Tag).ToList())
            {
                Abreisen(g, k.Tag);
                geaendert = true;
            }
        while (_heute.Count > 0 && _heute[0].Minute <= imTag + Genauigkeit)
        {
            var a = _heute[0];
            _heute.RemoveAt(0);
            Ankommen(a, k);
            geaendert = true;
        }
        if (geaendert) Geaendert?.Invoke();
    }

    public void Zuruecksetzen() { }

    /// <summary>Nach einer Preisaenderung: Anzeige auffrischen. Wer schon wohnt, zahlt seinen Preis vom Einchecken.</summary>
    public void PreiseGeaendert() => Geaendert?.Invoke();

    // ---------- Kommen und Gehen (T-72, T-78) ----------

    /// <summary>Ein Gast kam an (Ankunft = true) oder ging, mit Spielminute und Zimmer.</summary>
    public sealed record Bewegung(double Minute, bool Ankunft, int RaumId);

    private readonly List<Bewegung> _bewegungen = new();
    private readonly List<Weitergezogen> _weiterNeu = new();

    /// <summary>Wer seit dem letzten Abholen weitergezogen ist: kurze Meldung statt Dauerwarnung (T-94); bei „zu teuer“ mit
    /// dem Zimmer, das er wollte (T-114).</summary>
    public IReadOnlyList<Weitergezogen> WeitergezogenAbholen()
    {
        var neu = _weiterNeu.ToList();
        _weiterNeu.Clear();
        return neu;
    }
    private int _bewegungenAbgeholt;

    private void Merken(bool ankunft, int raumId)
    {
        double jetzt = Jetzt.Spielminuten;
        _bewegungen.Add(new Bewegung(jetzt, ankunft, raumId));
        // Nur die letzten zwei Tage behalten; die Anzeige braucht 24 Stunden.
        int alt = _bewegungen.FindIndex(b => b.Minute >= jetzt - 2 * Kalender.MinutenJeTag);
        if (alt > 0)
        {
            _bewegungen.RemoveRange(0, alt);
            _bewegungenAbgeholt = Math.Max(0, _bewegungenAbgeholt - alt);
        }
    }

    /// <summary>
    /// Wie viele Gaeste in den letzten <paramref name="stunden"/> Spielstunden angekommen und gegangen sind (Norman
    /// 10.12.2026, T-72: Pfeil an der Gästezahl). Zaehlt ab dem Laden des Spielstands.
    /// </summary>
    public (int Angekommen, int Gegangen) Veraenderung(double stunden = 24)
    {
        double ab = Jetzt.Spielminuten - stunden * 60;
        var neu = _bewegungen.Where(b => b.Minute > ab).ToList();
        return (neu.Count(b => b.Ankunft), neu.Count(b => !b.Ankunft));
    }

    /// <summary>Bewegungen seit dem letzten Abholen, fuer kurze Meldungen (T-78).</summary>
    public IReadOnlyList<Bewegung> BewegungenAbholen()
    {
        var neu = _bewegungen.Skip(_bewegungenAbgeholt).ToList();
        _bewegungenAbgeholt = _bewegungen.Count;
        return neu;
    }

    // ---------- Gaeste ----------

    private void Ankommen(Ankunft a, Kalender k)
    {
        var klasse = _regeln.Klasse(a.KlasseId);
        string? grund = !RezeptionDa ? T("keine Rezeption")
            : !RezeptionOffen(k.Stunde) ? RezeptionZuGrund
            : CheckinsHeute >= CheckinsMoeglich ? T("Rezeption überlastet")
            : null;
        // Stufe 0.7, Teil D: Sind alle Rezeptionskräfte beschäftigt, stellt sich der Gast an; zu lange wartet er nicht.
        double warte = grund is null ? RezeptionWarten(a.Minute) : 0;
        double geduld = _regeln.Warten.Geduld.GetValueOrDefault(klasse.Id, 1);
        if (grund is null && warte > _regeln.Warten.AufgebenMinuten * geduld + 1e-9) grund = T("zu lange Schlange an der Rezeption");
        Zimmerangebot? wahl = null, wunsch = null;
        if (grund is null)
        {
            var angebote = _markt.Angebote(klasse, BelegteZimmer, Zahlungsfaktor * Forschungsfaktor("zimmerpreis") * (RufWirkt ? _regeln.Ruf.Bereitschaft(_bewertung.RufWirksam) : 1));
            if (angebote.Count == 0) grund = T("kein Zimmer frei");
            else
            {
                wahl = Zimmermarkt.Waehlen(angebote, Zufall.Fuer(_startzahl(), k.Tag, NaechsteId * 7919 + (int)a.Minute));
                if (wahl is null)
                {
                    grund = T("zu teuer");
                    wunsch = Zimmermarkt.Wunsch(angebote);
                }
            }
        }
        if (grund is not null || wahl is null)
        {
            _weitergezogen[grund!] = _weitergezogen.GetValueOrDefault(grund!) + 1;
            _weiterNeu.Add(new Weitergezogen(klasse.Name, grund!, wunsch?.Raum, wunsch?.Preis, wunsch?.Bereitschaft));
            return;
        }
        var z = Zufall.Fuer(_startzahl(), k.Tag, NaechsteId);
        int naechte = z.Next(klasse.NaechteMin, klasse.NaechteMax + 1);
        var gast = new Gast(NaechsteId++, klasse.Id, wahl.Raum.Id, k.Tag, k.Tag + naechte, wahl.Preis, wahl.Bereitschaft, wahl.Mangelhaft, a.Art, a.Minute,
            _regeln.Warten.Abzug(warte / geduld), warte);
        _gaeste.Add(gast);
        RezeptionBelegen(a.Minute, warte);
        if (_geplantTag == k.Tag) GaengeEintragen(gast, k.Tag);
        CheckinsHeute++;
        Merken(true, wahl.Raum.Id);
    }

    private void Abreisen(Gast g, int tag)
    {
        _gaeste.Remove(g);
        Merken(false, g.ZimmerId);
        var raum = _plan.Finde(g.ZimmerId);
        if (raum is null) return;
        var klasse = _regeln.Klasse(g.KlasseId);
        // R28-1: Bezahlt wird laufend (Zwischenabrechnung); bei der Abreise nur noch der Rest.
        _kasse.Buchen(Buchungsgruppe.Zimmer, ZimmerText(klasse), g.Gesamtpreis - g.Bezahlt, raum.Id);
        _bewertung.Eintragen(tag, Zufriedenheit(g, raum));
    }

    /// <summary>
    /// Ofenfeuer im Zimmer (Bauplan 0.5, 7): Der Gast reist heute ab (zahlt nur die Naechte bis heute) und bewertet das
    /// Zimmer als mangelhaft (hoechstens 30). Gibt die Zahl der betroffenen Gaeste.
    /// </summary>
    public int FeuerImZimmer(int raumId, int heute)
    {
        int n = 0;
        for (int i = 0; i < _gaeste.Count; i++)
        {
            var g = _gaeste[i];
            if (g.ZimmerId != raumId || g.AbreiseTag <= heute) continue;
            _gaeste[i] = g with { AbreiseTag = Math.Max(g.AnkunftTag + 1, heute), Mangelhaft = true };
            n++;
        }
        if (n > 0) Geaendert?.Invoke();
        return n;
    }

    /// <summary>Zufriedenheit dieses Gasts, wenn er jetzt abreisen wuerde (auch fuer das Infofenster).</summary>
    public double Zufriedenheit(Gast g, Raum raum) => Math.Max(0, Math.Min(100,
        _zufriedenheit.Wert(_regeln.Klasse(g.KlasseId), Erfuellung(raum, g.PreisJeNacht, g.Bereitschaft), g.Mangelhaft, Ansprueche)
        * (1 + Freundlichkeit())) - Zufriedenheitsabzug(raum) - (LebenWirkt ? g.WarteabzugJeNacht : 0));

    /// <summary>Punkte, die direkt von der Zufriedenheit abgehen (Stufe 0.6: Gestank einer vollen Sammelstelle, −10).</summary>
    public Func<Raum, double> Zufriedenheitsabzug { get; set; } = _ => 0;

    /// <summary>Aufschlag auf die Zufriedenheit durch freundliches Rezeptionspersonal (R10-1, z. B. 0,05 = +5 %).</summary>
    public Func<double> Freundlichkeit { get; set; } = () => 0;

    /// <summary>Beduerfnisse einzeln (T-47): mit Gast nach seinen Gewichten, ohne Gast was das Zimmer bietet (ohne Preis-Leistung).</summary>
    public IReadOnlyList<Beduerfnisstand> Beduerfnisse(Raum raum, Gast? g)
    {
        if (g is not null)
            return Uprise.Core.Gaeste.Zufriedenheit.Punkte(Erfuellung(raum, g.PreisJeNacht, g.Bereitschaft), _regeln.Klasse(g.KlasseId));
        return Uprise.Core.Gaeste.Zufriedenheit.Punkte(Erfuellung(raum, 0, 0), mitPreisLeistung: false);
    }

    /// <summary>Gesundheit aus Sauberkeit, Gestank und Raumklima (Stufe 0.6, Teil I); null = noch neutral.</summary>
    public Func<Raum, double?> Gesundheit { get; set; } = _ => null;

    /// <summary>Stellplätze in Tiefgaragen (Paket Welt und Untergrund, Teil E); setzt die Spielwelt.</summary>
    public Func<int> TiefgaragePlaetze { get; set; } = () => 0;

    /// <summary>Alle Stellplätze: Parkplatz draußen und Tiefgarage.</summary>
    public int Stellplaetze => _aussen.Stellplaetze + TiefgaragePlaetze();

    /// <summary>Freizeit-Zuschlag, z. B. eine Vitrine mit Fund in der Nähe (Paket Welt und Untergrund, W2).</summary>
    public Func<Raum, double> Freizeitbonus { get; set; } = _ => 0;

    /// <summary>Ruhe im Zimmer aus dem Lärm (Stufe 0.6, Teil G); null = noch neutral.</summary>
    public Func<Raum, double?> Ruhe { get; set; } = _ => null;

    /// <summary>Komfortpunkte, die einem Gast im Zimmer abgehen (Schmutz, kühl) oder dazukommen (negativ: Fenster), Stufe 0.6.</summary>
    public Func<Raum, double> Komfortabzug { get; set; } = _ => 0;

    private Erfuellung Erfuellung(Raum raum, double preis, double bereitschaft)
    {
        var e = _zufriedenheit.Erfuellung(raum, Math.Max(0, raum.BreiteM - _plan.Katalog[raum.ArtId].MinBreiteM), preis,
            bereitschaft, _aussen.HaltestelleStufe, Stellplaetze, Imbisse.Fuer(raum) is not null,
            Imbisse.Fuer(raum)?.ArtId == Imbissreichweite.Restaurant, TiefgaragePlaetze() > 0);
        // Stufe 0.7 (M5): Nähe zu Imbiss und Bad gibt einen kleinen Bonus, nie einen Abzug.
        if (LebenWirkt && Imbisse.Fuer(raum) is { } essen && Imbisse.NaeheFuer(raum, Imbisse.Offene()) is double imbissNah)
            e = e with { Soziales = Math.Min(100, e.Soziales + Naehe.Bonus(essen.ArtId) * imbissNah) };
        if (LebenWirkt && _markt.BadZuteilung().TryGetValue(raum.Id, out int badId) && _plan.Finde(badId) is { } bad && Naehe.Wert(bad, raum) is double badNah)
            e = e with { Komfort = Math.Min(100, e.Komfort + Naehe.Bonus(bad.ArtId) * badNah) };
        double abzug = Komfortabzug(raum);
        if (abzug != 0) e = e with { Komfort = Math.Clamp(e.Komfort - abzug, 0, 100) };
        if (Freizeitbonus(raum) is > 0 and var freizeit) e = e with { Freizeit = Math.Min(100, e.Freizeit + freizeit) };
        if (Ruhe(raum) is double ruhe) e = e with { Ruhe = ruhe, RuheBerechnet = true };
        if (Gesundheit(raum) is double gesund) e = e with { Gesundheit = gesund, GesundheitBerechnet = true };
        return e;
    }

    /// <summary>Zimmer abgerissen oder kaputt: der Gast geht sofort, ohne zu zahlen, und ist sehr unzufrieden.</summary>
    private bool Rauswerfen(int tag, List<Meldung> meldungen)
    {
        var weg = _gaeste.Where(g => _plan.Finde(g.ZimmerId) is not { Benutzbar: true }).ToList();
        foreach (var g in weg)
        {
            _gaeste.Remove(g);
            Merken(false, g.ZimmerId);
            _bewertung.Eintragen(tag, 0);
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Ein Gast ist ohne zu zahlen gegangen: Sein Zimmer gibt es nicht mehr.")));
        }
        return weg.Count > 0;
    }

    // ---------- Laden ----------

    public void Leeren()
    {
        _gaeste.Clear();
        _heute.Clear();
        _bewegungen.Clear();
        _bewegungenAbgeholt = 0;
        _weitergezogen.Clear();
        _belegung.Clear();
        NaechsteId = 1;
        CheckinsHeute = 0;
        _andrang.Leeren();
        _geplantTag = -1;
        EssenGebucht = (-1, 0, 0);
        _rezeptionFrei.Clear();
        Geaendert?.Invoke();
    }

    public void Setzen(IEnumerable<Gast> gaeste, IEnumerable<Ankunft> heute, int naechsteId, int checkinsHeute,
        IEnumerable<KeyValuePair<string, int>> weitergezogen, IEnumerable<Belegungstag> belegung)
    {
        Leeren();
        _gaeste.AddRange(gaeste);
        _heute.AddRange(heute.OrderBy(a => a.Minute));
        NaechsteId = naechsteId;
        CheckinsHeute = checkinsHeute;
        foreach (var w in weitergezogen) _weitergezogen[w.Key] = w.Value;
        _belegung.AddRange(belegung);
        Geaendert?.Invoke();
    }
}

/// <summary>Ein Gast ist weitergezogen. Bei „zu teuer“: welches Zimmer er wollte, was es kostet und was er höchstens zahlt.</summary>
public sealed record Weitergezogen(string Klasse, string Grund, Raum? Zimmer = null, double? Preis = null, double? Hoechstens = null);
