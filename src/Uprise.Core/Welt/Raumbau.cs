using Uprise.Core.Statik;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>
/// Was ein neuer Raum kostet und welches Tragwerk dafuer neu gebaut wird (Bauplan 0.4, Abschnitt 7.3).
/// <see cref="Grund"/> ist null, wenn er gebaut werden kann.
/// </summary>
/// <summary>Ein Teil, das mit dem geplanten Raum ueberlastet waere: wo, was, wie stark.</summary>
public sealed record Engstelle(int TeilId, BauteilArt Art, double Auslastung, double XMeter, double YMeter);

public sealed record Raumangebot(
    string ArtId,
    int VonM,
    int BisM,
    int Stockwerk,
    string? Grund,
    IReadOnlyList<Bauteil> NeueTeile,
    IReadOnlyList<int> MitgenutzteTeile,
    double TragwerkEuro,
    double GespartEuro,
    double AusbauEuro,
    double BauzeitStunden,
    double AushaertenTage,
    double GewichtKg,
    bool Knapp,
    IReadOnlyList<Engstelle>? Engstellen = null,
    Stuetzenplan? Stuetzen = null,
    double AushubEuro = 0,
    IReadOnlyList<string>? Einbauten = null,
    double UeberstandM = 0,
    string? Hinweis = null)
{
    /// <summary>Einbauten, mit denen der Raum gebaut wird (Technikraum, Bauplan 0.8 Teil B).</summary>
    public IReadOnlyList<string> Einbauliste => Einbauten ?? Array.Empty<string>();

    /// <summary>Wo die Stuetzen stehen (Standard: an den Ecken).</summary>
    public Stuetzenplan Stuetzenplan => Stuetzen ?? Stuetzenplan.Standard(VonM, BisM);

    /// <summary>Teile, die mit dem fertigen Raum ueber 100 % kaemen, die schlimmsten zuerst (fuer die Warnzeichen nach
    /// „Statik-Grundlagen“, Bauplan 0.4 Abschnitt 7.3).</summary>
    public IReadOnlyList<Engstelle> Stellen => Engstellen ?? Array.Empty<Engstelle>();

    public bool Moeglich => Grund is null;

    public double GesamtEuro => TragwerkEuro + AusbauEuro;
}

/// <summary>
/// Standard-Tragwerk fuer einen Raum (Bauplan 0.4, 7.3): fehlende Decke darunter, Stuetzen an den Ecken und die Decke
/// darueber. Vorhandene Teile werden mitgenutzt; die Statik wird mit dem fertigen Raum einmal durchgerechnet.
/// Ragt der Raum ueber das Haus hinaus (Paket Bauformen, Teil B), kommen Kragtraeger dazu; was nicht haelt, ist gesperrt.
/// </summary>
public sealed class Raumbau
{
    /// <summary>Ab dem 3. Stockwerk (Index 3) dauert der Bau je Stockwerk 15 % laenger (Bauplan 0.4, Abschnitt 8).</summary>
    public const int HoehenaufschlagAbStockwerk = 3;
    public const double HoehenaufschlagJeStockwerk = 0.15;

    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;
    private readonly Baufirma _firma;
    private readonly Bauformregeln _bauformen;

    public Raumbau(Bauwerk bauwerk, Raumplan plan, Baufirma firma, Bauformregeln? bauformen = null)
    {
        _bauformen = bauformen ?? Bauformregeln.Standard();
        _bw = bauwerk;
        _plan = plan;
        _firma = firma;
    }

    private int Hoehe => _plan.Katalog.RaumhoeheM;

    /// <summary>Einbauten nachschlagen und setzen (Bauplan 0.8); setzt die Spielwelt.</summary>
    public Einbauplan? Einbauplan { get; set; }

    /// <summary>
    /// Angebote für das Fenster „Raum einrichten“: je Raumart eins, der Technikraum in mehreren Ausstattungen
    /// (Bauplan 0.8 Teil B, Norman 13.12.: „beim Erstellen wählen, was darin ist“). Was nicht passt, ist gesperrt mit Grund.
    /// </summary>
    public IReadOnlyList<Raumangebot> Angebote(IEnumerable<Raumart> arten, int vonM, int bisM, int stockwerk, string materialId = "holz",
        Stuetzenplan? stuetzen = null)
    {
        var liste = new List<Raumangebot>();
        foreach (var art in arten)
        {
            var a = Anbieten(art.Id, vonM, bisM, stockwerk, materialId, stuetzen);
            liste.Add(a);
            if (art.Id != Einbauplan.Technikraum || Einbauplan is null) continue;
            foreach (var v in Technikausstattungen)
            {
                string? grund = a.Grund ?? Einbauplan.PasstIn(bisM - vonM, v, stockwerk);
                liste.Add(a with { Grund = grund, Einbauten = v, AusbauEuro = a.AusbauEuro + Einbauplan.Preis(v) });
            }
        }
        return liste;
    }

    /// <summary>Feste Ausstattungen zur Wahl beim Bau (später nachrüsten geht einzeln über das Rechtsklick-Menü).</summary>
    public static readonly IReadOnlyList<IReadOnlyList<string>> Technikausstattungen = new[]
    {
        new[] { "generator" },
        new[] { "wassertank" },
        new[] { "wassertank", "pumpe" },
        new[] { "generator", "wassertank" },
        new[] { "generator", "wassertank", "pumpe" },
    };

    /// <param name="stuetzen">Eigene Stuetzen-Stellen (UI-Konzept 3.3); ohne: an beiden Ecken. Die Decke laeuft immer ueber die
    /// ganze Breite; ob sie an einer Ecke ohne Stuetze haelt, rechnet die Statik.</param>
    public Raumangebot Anbieten(string artId, int vonM, int bisM, int stockwerk, string materialId = "holz", Stuetzenplan? stuetzen = null,
        IReadOnlyList<string>? einbauten = null)
    {
        if (stuetzen is not null && (stuetzen.VonM != vonM || stuetzen.BisM != bisM)) stuetzen = null;
        var positionen = (stuetzen ?? Stuetzenplan.Standard(vonM, bisM)).Positionen;
        var pruefung = _plan.Pruefe(artId, vonM, bisM, stockwerk, deckePruefen: false);
        // Skylobby (Norman R32): erst den Aufzug bis hierher bauen. Nur beim Planen geprüft, nicht beim Laden.
        if (pruefung.Erlaubt && _plan.Katalog[artId].BrauchtAufzug
            && !_plan.Raeume.Any(r => r.Stockwerk == stockwerk && _plan.Katalog[r.ArtId].IstAufzug))
            pruefung = Pruefergebnis.Nein(T("{0} braucht einen Aufzug, der auf dieser Etage hält (erst den Aufzug bauen).", _plan.Katalog[artId].Name));
        bool nurBoden = _plan.Katalog[artId].IstTerrasse;
        var (neu, mit, grund, ueberstand) = Tragwerk(vonM, bisM, stockwerk, materialId, positionen, nurBoden);
        double ueberstandM = ueberstand / (double)Punkt.ViertelJeMeter;
        grund = pruefung.Grund ?? stuetzen?.Grund ?? grund;
        if (grund is null && einbauten is { Count: > 0 } && Einbauplan is not null)
            grund = artId != Einbauplan.Technikraum ? T("Einbauten gibt es nur im Technikraum.") : Einbauplan.PasstIn(bisM - vonM, einbauten, stockwerk);
        var art = _plan.Katalog[artId];
        var tragwerk = neu.Aggregate(new Kennzahlen(), (s, b) => s + _bw.Katalog.Berechne(b));
        double voll = VollesTragwerk(vonM, bisM, stockwerk, materialId, positionen, nurBoden).Sum(b => _bw.Katalog.Berechne(b).PreisEuro);
        double teilstunden = neu.Sum(b => _bw.Katalog.Berechne(b).BauzeitStunden * _firma.Bauzeit.Materialfaktor(b.MaterialId));
        double stunden = (teilstunden + art.AusbauStunden) * _firma.Bauzeit.Raumfaktor(stockwerk);
        double aushub = Aushub(vonM, bisM, stockwerk);
        einbauten = einbauten is { Count: > 0 } && Einbauplan is not null ? einbauten : null;
        double einbau = einbauten is null ? 0 : Einbauplan!.Preis(einbauten);
        double aushaerten = neu.Count == 0 ? 0 : neu.Max(b => _bw.Katalog.Berechne(b).AushaertenTage);
        List<Engstelle>? engstellen = null;
        string? hinweis = null;
        if (grund is null)
        {
            var mitRaum = MitRaum(neu, new Raum(_plan.NaechsteId, artId, vonM, bisM, stockwerk));
            engstellen = Engstellen(mitRaum.Teile, mitRaum.Statik);
            if (ueberstand > Tragpruefung.KragarmViertel)
            {
                bool obenOhneTraeger = !nurBoden && !mitRaum.Teile.Any(t => t.Art == BauteilArt.Traeger && t.Start.X < bisM * Punkt.ViertelJeMeter
                    && t.Ende.X > vonM * Punkt.ViertelJeMeter && t.Start.Y == (stockwerk + 1) * Hoehe * Punkt.ViertelJeMeter - Deckenanschluss.DickeViertel);
                grund = UeberstandGrund(ueberstandM, _bw.Katalog.DeckenmaterialZu(materialId), neu, engstellen, obenOhneTraeger);
                hinweis = grund is null ? Einsinkwarnung(mitRaum.Teile, mitRaum.Statik) ?? Knappwarnung(neu, mitRaum.Statik) : null;
            }
        }
        bool knapp = engstellen is not null && (engstellen.Count > 0 || _letzteRechnungFehlte);
        return new Raumangebot(artId, vonM, bisM, stockwerk, grund, neu, mit, tragwerk.PreisEuro,
            Math.Max(0, voll - tragwerk.PreisEuro), _plan.Kosten(artId, bisM - vonM) + _plan.OfenpreisFuer(artId) + aushub + einbau + _plan.Schachtfuss(artId, vonM, bisM, stockwerk), stunden, aushaerten, tragwerk.GewichtKg, knapp, engstellen,
            stuetzen is null || stuetzen.IstStandard ? null : stuetzen, aushub, einbauten, ueberstandM, hinweis);
    }

    /// <summary>Aushub für einen Kellerraum (Bauplan 0.7b Teil B): je Meter Aushub × Faktor der Bodenart in Raummitte;
    /// tiefer +50 % je Geschoss, Fels mit Felsbohrer billiger (Paket Welt und Untergrund, Teil C); sonst 0.</summary>
    public double Aushub(int vonM, int bisM, int stockwerk)
    {
        if (stockwerk >= 0) return 0;
        var k = _plan.Katalog.Keller;
        double tiefe = Kellerregeln.MitteM(stockwerk, _plan.Katalog.RaumhoeheM);
        bool bohrer = k.FelsbohrerForschung is { } f && _plan.Erforscht(f);
        double summe = 0;
        for (int m = vonM; m < bisM; m++)
        {
            string art = _bw.Boden.ArtBei(m + 0.5, tiefe, _bw.Regeln).Id;
            summe += k.AushubJeMeter * (bohrer && art == "fels" ? k.FelsbohrerFaktor : k.Bodenfaktor(art));
        }
        return summe * k.Geschossfaktor(stockwerk);
    }

    /// <summary>Gibt den Raum mit seinem Tragwerk der Baufirma (im Sandkasten steht er sofort).</summary>
    public Raum? Bauen(Raumangebot angebot, out string? grund)
    {
        var raum = _firma.Raum(angebot, out grund);
        if (raum is not null && angebot.Einbauliste.Count > 0)
            Einbauplan?.Setzen(raum.Id, angebot.Einbauliste.Select(a => new Einbau(a)));
        return raum;
    }

    public static double Hoehenfaktor(int stockwerk) =>
        1 + HoehenaufschlagJeStockwerk * Math.Max(0, stockwerk - HoehenaufschlagAbStockwerk + 1);

    /// <summary>Neue Teile in Bau-Reihenfolge (Boden, Stuetzen, Decke), mitgenutzte Teile und ggf. der Grund, warum es nicht geht;
    /// dazu, wie weit der Raum ueber das Haus hinausragt (Viertelmeter).</summary>
    /// <param name="nurBoden">Terrasse: ohne Stuetzen und Decke.</param>
    private (List<Bauteil> Neu, List<int> Mit, string? Grund, int Ueberstand) Tragwerk(int vonM, int bisM, int stockwerk, string materialId,
        IReadOnlyList<int> stuetzen, bool nurBoden)
    {
        // Geplante Teile der Baufirma zaehlen mit: Sie stehen, bevor dieser Auftrag drankommt.
        var liste = _bw.Bauteile.Concat(_firma.GeplanteTeile).ToList();
        var neu = new List<Bauteil>();
        var mit = new List<int>();
        if (stockwerk < 0) return (neu, mit, null, 0); // Keller: Wände im Erdreich zählen als Fundament (Bauplan 0.7b, 5)
        int boden = stockwerk * Hoehe, decke = (stockwerk + 1) * Hoehe;
        string deckenmaterial = _bw.Katalog.DeckenmaterialZu(materialId);
        int ueberstand = stockwerk > 0 ? BodenErgaenzen(vonM, bisM, boden, deckenmaterial, liste, neu, mit) : 0;
        if (!nurBoden)
        {
            foreach (int x in stuetzen)
                StuetzeErgaenzen(x, boden, decke, materialId, liste, neu, mit);
            if (ueberstand > Tragpruefung.KragarmViertel) KragtraegerErgaenzen(vonM, bisM, decke, deckenmaterial, liste, neu, mit);
            DeckeErgaenzen(vonM, bisM, decke, deckenmaterial, liste, neu, mit);
        }
        if (neu.Select(_plan.TerrasseUnter).FirstOrDefault(r => r is not null) is { } terrasse)
            return (neu, mit, T("Die Decke läge über der Terrasse ({0}–{1} m). Über ihr bleibt der Himmel frei.", terrasse.VonM, terrasse.BisM), ueberstand);

        var stehend = Tragpruefung.StehendeBauteile(liste);
        foreach (var t in neu)
            if (!Tragpruefung.Steht(t, liste, stehend, out _))
                return (neu, mit, t.Art == BauteilArt.Decke && t.Start.Y == boden * Punkt.ViertelJeMeter
                    ? T("Der Boden unter dem Raum hätte bei {0} bis {1} m keinen Halt. Tipp: erst eine Stütze darunter bauen oder den Rahmen bis über die nächste Stütze ziehen.",
                        t.Start.XMeter, t.Ende.XMeter)
                    : T("Das Tragwerk für diesen Raum hätte keinen Halt."), ueberstand);
        return (neu, mit.Distinct().ToList(), null, ueberstand);
    }

    /// <summary>
    /// Boden unter dem Raum. Hat er so keinen Halt oder ragt er mehr als 1 m ueber das Haus hinaus, kommen zuerst Kragtraeger
    /// darunter (Paket Bauformen, Teil B). Gibt den Ueberstand in Viertelmetern zurueck.
    /// </summary>
    private int BodenErgaenzen(int vonM, int bisM, int hoeheM, string materialId, List<Bauteil> liste, List<Bauteil> neu, List<int> mit)
    {
        var probe = new List<Bauteil>(liste);
        var probeNeu = new List<Bauteil>();
        DeckeErgaenzen(vonM, bisM, hoeheM, materialId, probe, probeNeu, new List<int>(), bruecke: true);
        var stehend = Tragpruefung.StehendeBauteile(probe);
        int weite = UeberstandBei(vonM, bisM, hoeheM, probe, stehend).Weite;
        bool haelt = probeNeu.All(t => stehend.Contains(t.Id));
        if (!haelt && weite > 0 || weite > Tragpruefung.KragarmViertel)
            KragtraegerErgaenzen(vonM, bisM, hoeheM, materialId, liste, neu, mit);
        DeckeErgaenzen(vonM, bisM, hoeheM, materialId, liste, neu, mit, bruecke: true);
        return weite;
    }

    private static Ueberstand UeberstandBei(int vonM, int bisM, int hoeheM, List<Bauteil> liste, IReadOnlySet<int> stehend) =>
        Ueberstand.Messen(vonM * Punkt.ViertelJeMeter, bisM * Punkt.ViertelJeMeter, hoeheM * Punkt.ViertelJeMeter, liste, stehend);

    /// <summary>Traeger 0,5 m unter der Deckenlinie: vom Ende des Ueberstands zurueck bis zur zweiten festen Stuetze. Liegt dort
    /// schon einer, wird nur das fehlende Stueck angeschraubt.</summary>
    private void KragtraegerErgaenzen(int vonM, int bisM, int hoeheM, string materialId, List<Bauteil> liste, List<Bauteil> neu, List<int> mit)
    {
        if (!_bw.Katalog.Erlaubt(BauteilArt.Traeger, materialId)) return;
        int y = hoeheM * Punkt.ViertelJeMeter - Deckenanschluss.DickeViertel;
        foreach (var strecke in UeberstandBei(vonM, bisM, hoeheM, liste, Tragpruefung.StehendeBauteile(liste)).Traegerstrecken)
        {
            mit.AddRange(liste.Where(t => t.Id > 0 && t.Art == BauteilArt.Traeger && t.Start.Y == y && t.Ende.X > strecke.Von && t.Start.X < strecke.Bis
                && !neu.Contains(t)).Select(t => t.Id));
            foreach (var (von, bis) in Ueberstand.Luecken(strecke, y, liste).ToList())
            {
                var teil = new Bauteil(NaechsteId(liste), BauteilArt.Traeger, materialId, new Punkt(von, y), new Punkt(bis, y));
                neu.Add(teil);
                liste.Add(teil);
            }
        }
    }

    /// <summary>Warum der Ueberstand nicht haelt (Auslastung ueber 100 %, Bauplan Bauformen Teil B), oder null. Was schon vorher
    /// ueberlastet war, zaehlt nicht.</summary>
    /// <param name="obenOhneTraeger">Neben dem Ueberstand steht auf diesem Stockwerk noch nichts, also traegt die Decke oben nicht mit.</param>
    private string? UeberstandGrund(double weiteM, string materialId, List<Bauteil> neu, List<Engstelle> engstellen, bool obenOhneTraeger)
    {
        if (engstellen.Count == 0) return null;
        var neueIds = neu.Select(t => t.Id).ToHashSet();
        var vorher = _bw.PlanstatikMit(_bw.Bauteile.Concat(_firma.GeplanteTeile).ToList());
        var schuld = engstellen.FirstOrDefault(e => neueIds.Contains(e.TeilId) || vorher.Fuer(e.TeilId) is not { Auslastung: > 1 });
        if (schuld is null) return null;
        int richtwert = _bauformen.UeberstandRichtwertM.GetValueOrDefault(materialId);
        string tipp = richtwert > 0 && weiteM > richtwert
            ? T("Tipp: kürzer bauen. {0} schafft etwa {1} m.", _bw.Katalog[materialId].Name, richtwert)
            : obenOhneTraeger ? T("Tipp: erst im Haus daneben ein Zimmer bauen, dann hält die Decke oben mit. Oder kürzer bauen.")
            : T("Tipp: kürzer bauen oder das Haus darunter mit stärkerem Material verstärken.");
        return T("Der Überstand von {0:0.##} m hält nicht (Auslastung {1:0} %). {2}", weiteM, schuld.Auslastung * 100, tipp);
    }

    /// <summary>Der Ueberstand haelt, aber mit wenig Reserve: Schnee und Alterung kommen spaeter noch dazu.</summary>
    private string? Knappwarnung(List<Bauteil> neu, Statikergebnis statik)
    {
        double hoechste = neu.Select(t => statik.Fuer(t.Id)?.Auslastung ?? 0).DefaultIfEmpty(0).Max();
        return hoechste < _bauformen.KnappAb ? null
            : T("Knapp: Der Überstand ist zu {0:0} % ausgelastet. Schnee und Alter kommen noch dazu.", hoechste * 100);
    }

    /// <summary>Ein Ueberstand drueckt einseitig auf den Boden (Prueffall 257): warnen, wenn der Bau dort dadurch schneller einsinkt.</summary>
    private string? Einsinkwarnung(List<Bauteil> mitRaum, Statikergebnis statik)
    {
        if (!statik.Berechnet) return null;
        var ohne = _bw.Bauteile.Concat(_firma.GeplanteTeile).ToList();
        var vorher = _bw.GruendungenMit(ohne, _bw.PlanstatikMit(ohne)).GroupBy(g => g.XVon).ToDictionary(g => g.Key, g => g.Max(x => x.CmJeTag));
        var schlimmste = _bw.GruendungenMit(mitRaum, statik)
            .Where(g => g.CmJeTag - vorher.GetValueOrDefault(g.XVon) >= _bauformen.EinsinkenWarnungAbCmJeTag)
            .MaxBy(g => g.CmJeTag);
        return schlimmste is null ? null
            : T("Achtung: Der Überstand drückt einseitig. Bei {0:0.#} m sinkt das Haus dann etwa {1:0.0} cm am Tag ein und wird schief. Ein größeres Fundament hilft.",
                (schlimmste.XVon + schlimmste.XBis) / 2.0 / Punkt.ViertelJeMeter, schlimmste.CmJeTag);
    }

    private void StuetzeErgaenzen(int xM, int untenM, int obenM, string materialId, List<Bauteil> liste, List<Bauteil> neu, List<int> mit)
    {
        var teil = Teil(BauteilArt.Stuetze, materialId, xM, untenM, xM, obenM, liste);
        var vorhanden = liste.Where(b => b.IstSenkrecht && !b.IstFundament && Bauwerk.Ueberlappt(b, teil)).ToList();
        if (vorhanden.Count > 0)
        {
            mit.AddRange(vorhanden.Where(b => b.Id > 0).Select(b => b.Id));
            return;
        }
        foreach (var stueck in AnTraegernGeteilt(teil, liste).ToList())
        {
            neu.Add(stueck);
            liste.Add(stueck);
        }
    }

    /// <summary>Liegt unter der Decke schon ein Traeger (Ueberstand darueber, Paket Bauformen), endet die Stuetze an ihm und ein
    /// kurzes Stueck fuellt den Rest bis zur Decke. Durch einen Traeger hindurch darf keine Stuetze (<see cref="Bauwerk.Pruefe"/>).</summary>
    private static IEnumerable<Bauteil> AnTraegernGeteilt(Bauteil stuetze, List<Bauteil> liste)
    {
        int unten = stuetze.Start.Y, id = stuetze.Id;
        foreach (int y in liste.Where(t => t.Art == BauteilArt.Traeger && t.Start.Y > stuetze.Start.Y && t.Start.Y < stuetze.Ende.Y
                     && t.Start.X <= stuetze.Start.X && t.Ende.X >= stuetze.Start.X).Select(t => t.Start.Y).Distinct().OrderBy(y => y).ToList())
        {
            yield return stuetze with { Id = id++, Start = stuetze.Start with { Y = unten }, Ende = stuetze.Ende with { Y = y } };
            unten = y;
        }
        yield return stuetze with { Id = id, Start = stuetze.Start with { Y = unten } };
    }

    /// <summary>Fuellt Luecken in der Deckenlinie zwischen den vorhandenen Decken. Mit <paramref name="bruecke"/> (Boden des
    /// Raums, Norman 09.12.2026, T-16) reicht ein Lueckenstueck ohne zwei Auflager seitlich bis zur naechsten Stuetze darunter,
    /// solange dort noch keine Decke liegt: So spannt der Boden wie eine Bruecke ueber eine Luecke, z. B. ueber eine Treppe.</summary>
    private void DeckeErgaenzen(int vonM, int bisM, int hoeheM, string materialId, List<Bauteil> liste, List<Bauteil> neu, List<int> mit,
        bool bruecke = false)
    {
        int y = hoeheM * Punkt.ViertelJeMeter, pos = vonM * Punkt.ViertelJeMeter, ziel = bisM * Punkt.ViertelJeMeter;
        var decken = liste.Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y && b.Ende.X > pos && b.Start.X < ziel)
            .OrderBy(b => b.Start.X).ToList();
        foreach (var d in decken)
        {
            if (d.Start.X > pos) Luecke(pos, d.Start.X);
            if (d.Id > 0) mit.Add(d.Id);
            pos = Math.Max(pos, d.Ende.X);
        }
        if (pos < ziel) Luecke(pos, ziel);

        void Luecke(int a, int e)
        {
            if (bruecke) (a, e) = BisZumAuflager(a, e, y, liste);
            var teil = new Bauteil(NaechsteId(liste), BauteilArt.Decke, materialId, new Punkt(a, y), new Punkt(e, y));
            neu.Add(teil);
            liste.Add(teil);
        }
    }

    /// <summary>Lueckenstueck [a, e] (Viertelmeter) auf Hoehe y so verlaengern, dass es auf zwei Stuetzen liegt; nur in den
    /// freien Bereich hinein (bis zur naechsten Decke) und nur so weit wie noetig. Findet sich keine Stuetze, bleibt es.</summary>
    private static (int A, int E) BisZumAuflager(int a, int e, int y, List<Bauteil> liste)
    {
        var stuetzen = liste.Where(v => v.IstSenkrecht && !v.IstFundament && v.Start.Y < y && v.Ende.Y >= y).Select(v => v.Start.X).ToList();
        var decken = liste.Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y).ToList();
        int linksFrei = decken.Where(d => d.Ende.X <= a).Select(d => d.Ende.X).DefaultIfEmpty(int.MinValue).Max();
        int rechtsFrei = decken.Where(d => d.Start.X >= e).Select(d => d.Start.X).DefaultIfEmpty(int.MaxValue).Min();
        int innen = stuetzen.Count(x => x >= a && x <= e);
        int? links = stuetzen.Where(x => x < a && x >= linksFrei).Select(x => (int?)x).Max();
        int? rechts = stuetzen.Where(x => x > e && x <= rechtsFrei).Select(x => (int?)x).Min();
        if (innen >= 2) return (a, e);
        if (innen == 1)
        {
            // Die kuerzere Verlaengerung reicht.
            if (links is { } l && (rechts is not { } r0 || a - l <= r0 - e)) return (l, e);
            return rechts is { } r ? (a, r) : (a, e);
        }
        return links is { } l2 && rechts is { } r2 ? (l2, r2) : (a, e);
    }

    /// <summary>Das ganze Standard-Tragwerk, als gaebe es nichts (fuer „gespart“).</summary>
    private IEnumerable<Bauteil> VollesTragwerk(int vonM, int bisM, int stockwerk, string materialId, IReadOnlyList<int> stuetzen,
        bool nurBoden)
    {
        var leer = new List<Bauteil>();
        if (stockwerk < 0) yield break;
        int boden = stockwerk * Hoehe, decke = (stockwerk + 1) * Hoehe;
        string deckenmaterial = _bw.Katalog.DeckenmaterialZu(materialId);
        if (stockwerk > 0) yield return Teil(BauteilArt.Decke, deckenmaterial, vonM, boden, bisM, boden, leer);
        if (nurBoden) yield break;
        foreach (int x in stuetzen) yield return Teil(BauteilArt.Stuetze, materialId, x, boden, x, decke, leer);
        yield return Teil(BauteilArt.Decke, deckenmaterial, vonM, decke, bisM, decke, leer);
    }

    private bool _letzteRechnungFehlte;

    /// <summary>Alle Teile samt dem fertigen Raum und ihre Statik.</summary>
    private (List<Bauteil> Teile, Statikergebnis Statik) MitRaum(List<Bauteil> neu, Raum raum)
    {
        var liste = _bw.Bauteile.Concat(_firma.GeplanteTeile).Concat(neu).ToList();
        return (liste, _bw.PlanstatikMit(liste, _plan.LastenVon(raum)));
    }

    /// <summary>Welche Teile kaemen mit dem fertigen Raum ueber 100 %? Laesst sich die Statik nicht rechnen, gilt es als knapp.</summary>
    private List<Engstelle> Engstellen(List<Bauteil> liste, Statikergebnis ergebnis)
    {
        _letzteRechnungFehlte = !ergebnis.Berechnet;
        if (!ergebnis.Berechnet) return new List<Engstelle>();
        var nachId = liste.ToDictionary(b => b.Id);
        return ergebnis.Teile.Where(t => t.Value.Auslastung > 1.0 && nachId.ContainsKey(t.Key))
            .OrderByDescending(t => t.Value.Auslastung)
            .Select(t =>
            {
                var b = nachId[t.Key];
                return new Engstelle(b.Id, b.Art, t.Value.Auslastung, (b.Start.XMeter + b.Ende.XMeter) / 2, (b.Start.YMeter + b.Ende.YMeter) / 2);
            }).ToList();
    }

    private Bauteil Teil(BauteilArt art, string materialId, int x1, int y1, int x2, int y2, List<Bauteil> liste) =>
        new(NaechsteId(liste), art, materialId, Punkt.AusMetern(x1, y1), Punkt.AusMetern(x2, y2));

    /// <summary>Vorlaeufige IDs der Vorschau, hinter den echten.</summary>
    private int NaechsteId(List<Bauteil> liste) => Math.Max(_bw.NaechsteId, liste.Count == 0 ? 1 : liste.Max(b => b.Id) + 1);
}
