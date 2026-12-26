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
public sealed partial class Gaestesystem : ISpielsystem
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

    /// <summary>Arbeitsfaktor einer Rolle: 1, überlastet 0,8 (Stufe 0.6, Teil E).</summary>
    public Func<string, double> Arbeitsfaktor { get; set; } = _ => 1;

    /// <summary>Pflicht je Raum (Stufe 0.5); siehe <see cref="Zimmermarkt.Versorgt"/>.</summary>
    public Func<Raum, bool> Versorgt { get => _markt.Versorgt; set => _markt.Versorgt = value; }

    /// <summary>Rezeption ohne Strom schafft nur die Haelfte (Bauplan 0.5, 6.1).</summary>
    public double OhneStromFaktor { get; set; } = 0.5;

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
        HoechstesStockwerk, Wetterfaktor(k.Tag), Busfaktor(), Klassenfaktor, Reklamegaeste(), FreieKlassen(), Ortsgaeste(k.Jahreszeit));

    /// <summary>Umgebungskarte (Norman R43-2): Gäste aus angebundenen Orten; setzt die Spielwelt.</summary>
    public Func<Jahreszeit, IReadOnlyList<Ortsgaeste>> Ortsgaeste { get; set; } = _ => Array.Empty<Ortsgaeste>();

    /// <summary>Neue Gästeklassen (R39-1): heute freigeschaltete anspruchsvolle Klassen; setzt die Spielwelt.</summary>
    public Func<IReadOnlyList<Gaesteklasse>> FreieKlassen { get; set; } = () => Array.Empty<Gaesteklasse>();

    /// <summary>Anreise-Faktor des Wetters für einen Tag (Paket Wetter, Teil E); setzt die Spielwelt, 1 = ohne Wetter.</summary>
    public Func<int, double> Wetterfaktor { get; set; } = _ => 1;

    /// <summary>Paket Fassade (Norman R38): zusätzliche Zufallsgäste je Tag durch Schilder am Haus.</summary>
    public Func<double> Reklamegaeste { get; set; } = () => 0;

    /// <summary>Spezialisierung (Norman R35): Faktor auf die Gäste je Bus (Herberge).</summary>
    public Func<double> Busfaktor { get; set; } = () => 1;

    /// <summary>Spezialisierung (R34-2): die andere Gästeklasse kommt etwas seltener.</summary>
    public Func<string, double> Klassenfaktor { get; set; } = _ => 1;

    /// <summary>Spezialisierung (Norman R35): Faktor auf die Zahlungsbereitschaft (Gasthaus).</summary>
    public Func<double> Bereitschaftsbonus { get; set; } = () => 1;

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

    /// <summary>Andrang an Bad und Imbiss gestern (Stufe 0.7, Teil C), für Raumfenster und Meldungen.</summary>
    public Andrangstag Gestern { get; private set; } = Andrangstag.Leer;

    /// <summary>Plätze eines Dienstes (Imbiss, Bad) nach seiner Breite.</summary>
    public int Plaetze(Raum dienst) => _andrang.Plaetze(dienst);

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
            var angebote = _markt.Angebote(klasse, BelegteZimmer, Zahlungsfaktor * Bereitschaftsbonus() * Forschungsfaktor("zimmerpreis") * (RufWirkt ? _regeln.Ruf.Bereitschaft(_bewertung.RufWirksam) : 1));
            if (angebote.Count == 0) grund = klasse.Anspruchsvoll ? T("kein passendes Zimmer frei") : T("kein Zimmer frei");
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
        var raum = _plan.Finde(g.ZimmerId);
        if (raum is null)
        {
            Merken(false, g.ZimmerId);
            return;
        }
        var klasse = _regeln.Klasse(g.KlasseId);
        // R28-1: Bezahlt wird laufend (Zwischenabrechnung); bei der Abreise nur noch der Rest.
        _kasse.Buchen(Buchungsgruppe.Zimmer, ZimmerText(klasse), g.Gesamtpreis - g.Bezahlt, raum.Id);
        double zufrieden = Zufriedenheit(g, raum);
        Merken(false, g.ZimmerId, g.KlasseId, g.Id, zufrieden); // mit Zufriedenheit für die Abschiedsgeste (R41-2)
        _bewertung.Eintragen(tag, zufrieden);
        // VIP und Presse (Bauplan Gästeklassen, Teil E): ein zufriedener VIP hebt den Ruf, ein unzufriedener senkt ihn.
        if (klasse.Presse is { } presse && presse.Wirkung(zufrieden) is var wirkung and not 0) _bewertung.RufAendern(wirkung);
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

    /// <summary>Stellplätze in Tiefgaragen (Paket Welt und Untergrund, Teil E); setzt die Spielwelt.</summary>
    public Func<int> TiefgaragePlaetze { get; set; } = () => 0;

    /// <summary>Alle Stellplätze: Parkplatz draußen und Tiefgarage.</summary>
    public int Stellplaetze => _aussen.Stellplaetze + TiefgaragePlaetze();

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
