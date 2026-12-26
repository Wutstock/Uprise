using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>Ein Heizkörper (Paket Heizarten): Preis, Wärmebedarf am Rohr oder Strombedarf, Verbrauch je Heiztag (nur elektrisch),
/// Komfort und Aufschlag auf den Zimmerpreis gegenüber dem Holzofen.</summary>
public sealed record Heizkoerperart(string Name, double Euro, string Forschung, double Kw, double EuroJeHeiztag = 0,
    double Komfort = 0, double Preis = 0);

/// <summary>Ein Kessel im Technikraum: Einbau-ID, Brennstoff je Zimmer und Heiztag, Raumart, ohne die er nicht läuft (Öltank).</summary>
public sealed record Kesselart(string Id, double EuroJeHeiztag, string? BrauchtRaum = null);

/// <summary>Gasexplosion (R42-1): ab welchem Zustand Gefahr besteht, Chance am Heiztag, Schaden der Räume daneben.</summary>
public sealed record Gasregeln(string Kessel, double GefahrUnter, double ChanceJeTag, double NachbarZustandMinus);

/// <summary>Werte aus <c>Daten/heizung.json</c> (Bauplan 0.5, Abschnitt 7).</summary>
public sealed class Heizregeln
{
    public IReadOnlyList<string> WaermePflicht { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ImmerAn { get; init; } = Array.Empty<string>();
    public double EinbauEuro { get; init; } = 80;
    public double EinbauStunden { get; init; } = 1;
    public double HolzJeBrenntag { get; init; } = 1.5;
    public double OhneHolzlagerAufschlag { get; init; } = 0.5;
    public string Holzlager { get; init; } = "abstellraum";
    public double NachlegenMinuten { get; init; } = 15;
    public double HausmeisterMinutenJeTag { get; init; } = 120;
    public double FeuerChance { get; init; } = 0.003;
    public double FeuerChanceAlt { get; init; } = 0.01;
    public double AltUnter { get; init; } = 0.4;
    public double NebenHolzlager { get; init; } = 0.002;
    public double FeuerZustandMinus { get; init; } = 0.2;

    /// <summary>Heizkörper am Rohr der Zentralheizung.</summary>
    public Heizkoerperart Rohr { get; init; } = new("Heizkörper", 30, "", 2);

    /// <summary>Elektroheizkörper: braucht kein Rohr, aber Strom.</summary>
    public Heizkoerperart Strom { get; init; } = new("Elektroheizkörper", 60, "", 1, 2);

    public IReadOnlyList<Kesselart> Kessel { get; init; } = Array.Empty<Kesselart>();

    public Gasregeln Gas { get; init; } = new("", 0, 0, 0);

    public Heizkoerperart Koerper(Heizkoerper art) => art == Heizkoerper.Strom ? Strom : Rohr;

    public static Heizregeln Standard() => AusJson(Datenquelle.Text("heizung.json"));

    public static Heizregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Heizregeln
        {
            WaermePflicht = d.WaermePflicht, ImmerAn = d.ImmerAn, EinbauEuro = d.EinbauEuro, EinbauStunden = d.EinbauStunden,
            HolzJeBrenntag = d.HolzJeBrenntag, OhneHolzlagerAufschlag = d.OhneHolzlagerAufschlag, Holzlager = d.Holzlager,
            NachlegenMinuten = d.NachlegenMinuten, HausmeisterMinutenJeTag = d.HausmeisterMinutenJeTag,
            FeuerChance = d.Feuer.Chance, FeuerChanceAlt = d.Feuer.ChanceAlt, AltUnter = d.Feuer.AltUnter,
            NebenHolzlager = d.Feuer.NebenHolzlager, FeuerZustandMinus = d.Feuer.ZustandMinus,
            Rohr = d.Heizkoerper.Rohr, Strom = d.Heizkoerper.Strom, Kessel = d.Kessel, Gas = d.Gas,
        };
    }

    private sealed class DateiDto
    {
        public List<string> WaermePflicht { get; set; } = new();
        public List<string> ImmerAn { get; set; } = new();
        public double EinbauEuro { get; set; } = 80;
        public double EinbauStunden { get; set; } = 1;
        public double HolzJeBrenntag { get; set; } = 1.5;
        public double OhneHolzlagerAufschlag { get; set; } = 0.5;
        public string Holzlager { get; set; } = "abstellraum";
        public double NachlegenMinuten { get; set; } = 15;
        public double HausmeisterMinutenJeTag { get; set; } = 120;
        public FeuerDto Feuer { get; set; } = new();
        public KoerperDto Heizkoerper { get; set; } = new();
        public List<Kesselart> Kessel { get; set; } = new();
        public Gasregeln Gas { get; set; } = new("", 0, 0, 0);
    }

    private sealed class KoerperDto
    {
        public Heizkoerperart Rohr { get; set; } = new("Heizkörper", 30, "", 2);
        public Heizkoerperart Strom { get; set; } = new("Elektroheizkörper", 60, "", 1, 2);
    }

    private sealed class FeuerDto
    {
        public double Chance { get; set; } = 0.003;
        public double ChanceAlt { get; set; } = 0.01;
        public double AltUnter { get; set; } = 0.4;
        public double NebenHolzlager { get; set; } = 0.002;
        public double ZustandMinus { get; set; } = 0.2;
    }
}

/// <summary>
/// Waerme mit Holzoefen (Bauplan 0.5, Abschnitt 7): jeder Raum hat seinen eigenen Ofen (kein Netz). Im Herbst und Winter ist
/// Waerme Pflicht; Zimmeroefen brennen nur, wenn das Zimmer belegt ist. Der Hausmeister legt nach (15 Minuten je Ofen und Tag);
/// reicht seine Zeit nicht, bleiben die Oefen in den schlechtesten Raeumen kalt. Kleines Ofenfeuer sperrt den Raum einen Tag.
/// Der Ofen altert mit dem Raum (sein Zustand ist der des Raums).
/// </summary>
public sealed class Heizung
{
    private readonly Raumplan _plan;
    private readonly HashSet<int> _kalt = new();

    public Heizung(Heizregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
    }

    public Heizregeln Regeln { get; }

    /// <summary>Wird im Herbst und Winter geheizt?</summary>
    public static bool Heizzeit(Jahreszeit j) => j is Jahreszeit.Herbst or Jahreszeit.Winter;

    /// <summary>Ist es heute so kalt, dass auch außerhalb von Herbst und Winter geheizt wird (Paket Wetter, Teil E)? Setzt die Spielwelt.</summary>
    public Func<bool> Kaelte { get; set; } = () => false;

    /// <summary>Wird heute geheizt: Herbst, Winter oder ein kalter Tag.</summary>
    public bool IstHeizzeit(Jahreszeit j) => Heizzeit(j) || Kaelte();

    /// <summary>Braucht diese Raumart Waerme (im Herbst und Winter)?</summary>
    public bool BrauchtWaerme(string artId) => Regeln.WaermePflicht.Contains(artId);

    /// <summary>Raeume, deren Ofen heute kalt bleibt (Hausmeister schafft es nicht).</summary>
    public IReadOnlySet<int> Kalt => _kalt;

    /// <summary>Ist der Raum warm genug (oder braucht er gerade keine Waerme)?</summary>
    public bool Warm(Raum r, Jahreszeit jetzt) =>
        !BrauchtWaerme(r.ArtId) || !IstHeizzeit(jetzt)
        || (r.Heizkoerper != Heizkoerper.Keiner ? HeizkoerperWarm(r) : r.Ofen && !_kalt.Contains(r.Id));

    /// <summary>Kommt beim Heizkörper Wärme (Rohr) oder Strom an? Setzt die Spielwelt.</summary>
    public Func<Raum, bool> HeizkoerperWarm { get; set; } = _ => false;

    /// <summary>Kein Ruß, kein Nachlegen im Zimmer: Ein Heizkörper, der läuft, bringt Komfort und einen höheren Zimmerpreis, das ganze Jahr.</summary>
    public (double Komfort, double Preis) Zimmerplus(Raum r) => r.Heizkoerper != Heizkoerper.Keiner && HeizkoerperWarm(r)
        ? (Regeln.Koerper(r.Heizkoerper).Komfort, Regeln.Koerper(r.Heizkoerper).Preis) : (0, 0);

    /// <summary>Brennstoff je Zimmer und Heiztag der laufenden Kessel (nach Leistung gemischt); setzt die Spielwelt.</summary>
    public Func<double> BrennstoffJeZimmer { get; set; } = () => 0;

    /// <summary>Feste Kosten der laufenden Kessel am Tag (Wartung, Gasanschluss); setzt die Spielwelt.</summary>
    public Func<IEnumerable<(Raum Raum, double Euro)>> Kesselkosten { get; set; } = () => Array.Empty<(Raum, double)>();

    /// <summary>Wärmebedarf am Rohr in kW (0 ohne Heizkörper am Rohr).</summary>
    public double WaermebedarfKw(Raum r) => !r.ImBau && r.Heizkoerper == Heizkoerper.Rohr ? Regeln.Rohr.Kw : 0;

    /// <summary>Strom für den Elektroheizkörper in kW, nur wenn geheizt wird.</summary>
    public double StrombedarfKw(Raum r, Jahreszeit jetzt) => !r.ImBau && r.Heizkoerper == Heizkoerper.Strom && IstHeizzeit(jetzt) ? Regeln.Strom.Kw : 0;

    /// <summary>Belegte Zimmer, die heute ein Heizkörper warm hält.</summary>
    public IReadOnlyList<Raum> MitHeizkoerper(Jahreszeit j, IReadOnlySet<int> belegt) => !IstHeizzeit(j) ? Array.Empty<Raum>()
        : _plan.Raeume.Where(r => r.Heizkoerper != Heizkoerper.Keiner && r.Benutzbar && belegt.Contains(r.Id) && HeizkoerperWarm(r)).ToList();

    /// <summary>Oefen, die an einem Tag brennen: Zimmer nur belegt, die anderen Pflicht-Raeume immer.</summary>
    public IReadOnlyList<Raum> Brennend(Jahreszeit j, IReadOnlySet<int> belegt) => !IstHeizzeit(j)
        ? Array.Empty<Raum>()
        : _plan.Raeume.Where(r => r.Ofen && r.Benutzbar && BrauchtWaerme(r.ArtId)
            && (Regeln.ImmerAn.Contains(r.ArtId) || belegt.Contains(r.Id))).ToList();

    /// <summary>Wie viele Oefen das Personal am Tag schafft.</summary>
    public int Schafft(int hausmeister) => (int)(hausmeister * Regeln.HausmeisterMinutenJeTag / Regeln.NachlegenMinuten);

    private bool Holzlager => _plan.Raeume.Any(r => r.ArtId == Regeln.Holzlager && r.Benutzbar);

    /// <summary>Mehr oder weniger Holz je Ofen nach Lage (Stufe 0.6, Teil H: Außenwände +50 %, innen −25 %).</summary>
    public Func<Raum, double> Holzfaktor { get; set; } = _ => 1;

    /// <summary>Holz je Brenntag, mit Aufschlag ohne Holzlager.</summary>
    public double HolzpreisJeOfen => Regeln.HolzJeBrenntag * (Holzlager ? 1 : 1 + Regeln.OhneHolzlagerAufschlag);

    /// <summary>Holz fuer die Oefen, die gestern gebrannt haben (fuer die Betriebskosten).</summary>
    public IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Posten(Jahreszeit gestern,
        IReadOnlySet<int> belegt, double faktor)
    {
        foreach (var r in Brennend(gestern, belegt).Where(r => !_kalt.Contains(r.Id)))
            yield return (Buchungsgruppe.Betrieb, T("Heizung"), HolzpreisJeOfen * Holzfaktor(r) * faktor, r.Id);
        foreach (var r in MitHeizkoerper(gestern, belegt))
            yield return (Buchungsgruppe.Betrieb, T("Heizung"),
                (r.Heizkoerper == Heizkoerper.Strom ? Regeln.Strom.EuroJeHeiztag : BrennstoffJeZimmer()) * Holzfaktor(r) * faktor, r.Id);
        foreach (var (raum, euro) in Kesselkosten())
            yield return (Buchungsgruppe.Betrieb, T("Heizkessel"), euro * faktor, raum.Id);
    }

    /// <summary>
    /// Neuer Tag (0:00): gestrige Sperren aufheben, Ofenfeuer fuer gestern wuerfeln, dann einteilen, welche Oefen heute kalt
    /// bleiben (schlechtester Zustand zuerst). Gibt die Raeume zurueck, in denen es gebrannt hat.
    /// </summary>
    public IReadOnlyList<Raum> NeuerTag(Jahreszeit gestern, Jahreszeit heute, IReadOnlySet<int> belegtGestern, IReadOnlySet<int> belegtHeute,
        int hausmeister, Random zufall, List<Meldung> meldungen)
    {
        foreach (var r in _plan.Raeume.Where(r => r.Gesperrt).ToList()) _plan.Aendern(r with { Gesperrt = false });

        var feuer = new List<Raum>();
        foreach (var r in Brennend(gestern, belegtGestern).Where(r => !_kalt.Contains(r.Id)))
        {
            if (zufall.NextDouble() >= Feuerchance(r)) continue;
            var neu = r with { Gesperrt = true, Zustand = Math.Max(0, r.Zustand - Regeln.FeuerZustandMinus) };
            _plan.Aendern(neu);
            feuer.Add(neu);
            string name = _plan.Katalog[r.ArtId].Name;
            meldungen.Add(new Meldung(Meldungsart.Warnung,
                T("Der Ofen in „{0}“ hat beschlossen, den Raum selbst zu heizen. Kleines Feuer, gelöscht – der Raum ist 1 Tag gesperrt.", name),
                (r.VonM + r.BisM) / 2.0, r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
        }

        _kalt.Clear();
        var heuteAn = Brennend(heute, belegtHeute);
        int schafft = Schafft(hausmeister);
        // Freie Zimmer bekommen nur, was das Personal danach noch schafft (falls sie im Laufe des Tages belegt werden, A18).
        var reserve = !IstHeizzeit(heute) ? new List<Raum>()
            : _plan.Raeume.Where(r => r.Ofen && BrauchtWaerme(r.ArtId) && !heuteAn.Contains(r)).OrderBy(r => r.Id).ToList();
        foreach (var r in reserve.Skip(Math.Max(0, schafft - heuteAn.Count))) _kalt.Add(r.Id);
        if (heuteAn.Count > schafft)
        {
            foreach (var r in heuteAn.OrderBy(r => r.Zustand).ThenBy(r => r.Id).Take(heuteAn.Count - schafft)) _kalt.Add(r.Id);
            var erster = heuteAn.OrderBy(r => r.Zustand).ThenBy(r => r.Id).First();
            meldungen.Add(new Meldung(Meldungsart.Hinweis, hausmeister == 0
                ? T("{0} Öfen bleiben kalt – niemand legt nach. Ein Hausmeister heizt bis zu {1} Öfen.", heuteAn.Count, Schafft(1))
                : T("Ofen in „{0}“ kalt – der Hausmeister schafft es nicht ({1} Öfen zu viel).", _plan.Katalog[erster.ArtId].Name, heuteAn.Count - schafft),
                (erster.VonM + erster.BisM) / 2.0, erster.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
        }
        return feuer;
    }

    /// <summary>0,3 % je Brenntag, unter 40 % Zustand 1 %, neben dem Holzlager +0,2 %.</summary>
    public double Feuerchance(Raum r) =>
        (r.Zustand < Regeln.AltUnter ? Regeln.FeuerChanceAlt : Regeln.FeuerChance)
        + (_plan.Raeume.Any(h => h.ArtId == Regeln.Holzlager && h.Id != r.Id && h.Stockwerk == r.Stockwerk && (h.BisM == r.VonM || h.VonM == r.BisM))
            ? Regeln.NebenHolzlager : 0);

    /// <summary>Altes Motel oder alter Spielstand: jeder Raum, der Waerme braucht, bekommt seinen Ofen.</summary>
    public void OefenEinbauen()
    {
        foreach (var r in _plan.Raeume.Where(r => !r.Ofen && r.Heizkoerper == Heizkoerper.Keiner && BrauchtWaerme(r.ArtId)).ToList()) _plan.Aendern(r with { Ofen = true });
    }

    public void KaltSetzen(IEnumerable<int> kalt)
    {
        _kalt.Clear();
        _kalt.UnionWith(kalt);
    }
}
