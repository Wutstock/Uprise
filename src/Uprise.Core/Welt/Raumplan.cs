using Uprise.Core.Statik;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>
/// Alle Raeume des Gebaeudes und ihre Regeln (Bauplan 0.4, Abschnitt 7.2): Mindestbreite, keine Ueberlappung,
/// tragende Decke darunter, Fenster fuer Komfortzimmer, Treppen fuer hoehere Stockwerke. Gibt die Nutzlast der Raeume
/// als Punktlasten an das <see cref="Bauwerk"/> weiter, damit die Statik sie traegt.
/// </summary>
public sealed class Raumplan
{
    private readonly Bauwerk _bw;
    private readonly SortedDictionary<int, Raum> _raeume = new();
    private bool _pauschal = true;

    public Raumplan(Bauwerk bauwerk, Raumkatalog katalog)
    {
        _bw = bauwerk;
        Katalog = katalog;
        _bw.Eingestuerzt += () => OhneDeckeEinstuerzen();
    }

    /// <summary>
    /// Nach einem Einsturz: Fertige Raeume, die auf keiner Decke mehr stehen, stuerzen mit ein (kaputt, Zustand 0); ihre Gaeste
    /// gehen. Baustellen bleiben, deren Decke kommt mit dem Auftrag. Norman 09.12.2026: vorerst mit grossem X zeigen (T-36).
    /// Gibt die eingestuerzten Raeume zurueck.
    /// </summary>
    public IReadOnlyList<Raum> OhneDeckeEinstuerzen()
    {
        var weg = _raeume.Values.Where(r => !r.ImBau && !r.Kaputt && !Getragen(r)).ToList();
        if (weg.Count == 0) return weg;
        foreach (var r in weg) _raeume[r.Id] = r with { Zustand = 0, Kaputt = true };
        _wege = null;
        LastenWeitergeben(); // eingestuerzte Raeume tragen nichts mehr bei (T-105)
        return weg;
    }

    /// <summary>Eingestuerzt = kaputt und ohne Decke darunter (wird mit grossem X gezeigt; reparieren geht erst mit neuer Decke).</summary>
    public bool Eingestuerzt(Raum raum) => raum.Kaputt && !Getragen(raum);

    public Raumkatalog Katalog { get; }

    public IEnumerable<Raum> Raeume => _raeume.Values;

    public int Anzahl => _raeume.Count;

    public int NaechsteId { get; private set; } = 1;

    public event Action? Geaendert;

    public Raum? Finde(int id) => _raeume.GetValueOrDefault(id);

    /// <summary>Raum an einem Punkt (Meter), wenn dort einer ist.</summary>
    public Raum? RaumAm(double xMeter, double yMeter)
    {
        int stockwerk = (int)Math.Floor(yMeter / Katalog.RaumhoeheM);
        return _raeume.Values.FirstOrDefault(r => r.Stockwerk == stockwerk && xMeter >= r.VonM && xMeter < r.BisM);
    }

    /// <summary>Sandkasten: pauschale Deckenlast wie in Stufe 0.3. Motel: die Raeume bringen ihre Last mit.</summary>
    public void PauschalSetzen(bool pauschal)
    {
        _pauschal = pauschal;
        LastenWeitergeben();
    }

    /// <param name="deckePruefen">Nein, wenn das Standard-Tragwerk die fehlende Decke darunter mitbaut (<see cref="Raumbau"/>).</param>
    /// <summary>Tiefstes Stockwerk: der Keller (Bauplan 0.7b Teil B).</summary>
    public const int KellerStockwerk = -1;

    public Pruefergebnis Pruefe(string artId, int vonM, int bisM, int stockwerk, bool deckePruefen = true)
    {
        if (!Katalog.Gibt(artId)) return Pruefergebnis.Nein(T("Diese Raumart gibt es nicht."));
        var art = Katalog[artId];
        if (bisM - vonM < art.MinBreiteM)
            return Pruefergebnis.Nein(T("{0} braucht mindestens {1} m Breite.", art.Name, art.MinBreiteM));
        if (bisM - vonM > art.MaxBreiteM)
            return Pruefergebnis.Nein(T("{0} darf höchstens {1} m breit sein.", art.Name, art.MaxBreiteM));
        if (vonM < 0 || bisM > _bw.Grundstueck.BreiteMeter || stockwerk < Math.Min(KellerStockwerk, Katalog.Keller.TiefstesStockwerk)
            || (stockwerk + 1) * Katalog.RaumhoeheM > Raster.BaugelaendeHoeheMeter)
            return Pruefergebnis.Nein(T("Außerhalb des Baugeländes."));
        if (art.Forschung is { } f && !Erforscht(f))
            return Pruefergebnis.Nein(T("{0} braucht zuerst die Forschung „{1}“.", art.Name, ForschungName(f)));
        if (stockwerk >= 0 && art.NurKeller)
            return Pruefergebnis.Nein(T("{0} geht nur unter der Erde (Keller).", art.Name));
        if (stockwerk > art.BisStockwerk)
            return Pruefergebnis.Nein(T("{0} geht nur im Keller oder im Erdgeschoss.", art.Name));
        if (stockwerk < art.AbStockwerk)
            return Pruefergebnis.Nein(T("{0} geht erst ab dem {1}. Stockwerk.", art.Name, art.AbStockwerk));
        if (art.Einmalig && _raeume.Values.Any(r => r.ArtId == artId))
            return Pruefergebnis.Nein(T("Es gibt schon eine {0} im Turm (nur eine je Turm).", art.Name));
        if (stockwerk < 0 && !art.KellerErlaubt)
            return Pruefergebnis.Nein(T("{0} darf nicht in den Keller (kein Tageslicht). Im Keller gehen Technikraum, Abstellraum, Treppe und Flur.", art.Name));
        if (stockwerk < KellerStockwerk && TiefKellerGrund(vonM, bisM, stockwerk) is { } tief) return Pruefergebnis.Nein(tief);
        var im = Ueberlappende(vonM, bisM, stockwerk);
        if (im.Count > 0)
            return Pruefergebnis.Nein(im.Count == 1
                ? T("Hier steht schon: {0}. Der Raum müsste dafür verkleinert oder abgerissen werden.", Beschreiben(im[0]))
                : T("Hier stehen schon: {0}. Diese Räume müssten dafür verkleinert oder abgerissen werden.",
                    string.Join(", ", im.Select(Beschreiben))));
        if (TerrassenGrund(art, vonM, bisM, stockwerk) is { } terrasse) return Pruefergebnis.Nein(terrasse);
        if (Schildgrund(vonM, bisM, stockwerk) is { } schild) return Pruefergebnis.Nein(schild);
        if (GefahrNebenan(art, vonM, bisM, stockwerk) is { } gefahr) return Pruefergebnis.Nein(gefahr);
        if (deckePruefen && stockwerk > 0 && !DeckeTraegt(vonM, bisM, stockwerk * Katalog.RaumhoeheM))
            return Pruefergebnis.Nein(T("Darunter fehlt eine Decke, auf der der Raum stehen kann."));
        if (art.BrauchtFenster && !Fensterplatz(vonM, bisM, stockwerk, ohne: null))
            return Pruefergebnis.Nein(T("{0} braucht ein Fenster: an die linke oder rechte Gebäudekante bauen.", art.Name));
        return Pruefergebnis.Ja;
    }

    /// <summary>Hängt dort, wo der Raum hin soll, ein Schild an der Hauswand? Grund oder null; setzt die Spielwelt (<see cref="Reklame"/>).</summary>
    public Func<int, int, int, string?> Schildgrund { get; set; } = (_, _, _) => null;

    /// <summary>Terrassen (Paket Bauformen, Teil D): nur neben einem Zimmer und unter freiem Himmel; auch andere Räume dürfen nicht
    /// auf eine Terrasse. Null = erlaubt.</summary>
    private string? TerrassenGrund(Raumart art, int vonM, int bisM, int stockwerk)
    {
        if (_raeume.Values.FirstOrDefault(r => IstTerrasse(r) && r.Ueberlappt(vonM, bisM, stockwerk - 1)) is { } unten)
            return T("Darunter liegt eine Terrasse ({0}–{1} m). Über ihr bleibt der Himmel frei: erst die Terrasse abreißen.", unten.VonM, unten.BisM);
        if (!art.IstTerrasse) return null;
        if (!_raeume.Values.Any(r => Katalog[r.ArtId].IstZimmer && r.Stockwerk == stockwerk && (r.BisM == vonM || r.VonM == bisM)))
            return T("Eine Terrasse gehört direkt neben ein Gästezimmer auf demselben Stockwerk.");
        return FreiNachOben(vonM, bisM, stockwerk) ? null : T("Über der Terrasse muss es frei sein: Dort ist schon eine Decke oder ein Raum.");
    }

    private bool IstTerrasse(Raum r) => Katalog[r.ArtId].IstTerrasse;

    /// <summary>Terrassen direkt links oder rechts an dieser Strecke.</summary>
    public IEnumerable<Raum> TerrassenNeben(int vonM, int bisM, int stockwerk) =>
        _raeume.Values.Where(r => r.Stockwerk == stockwerk && (r.BisM == vonM || r.VonM == bisM) && IstTerrasse(r));

    /// <summary>Liegt über dieser Fläche weder Raum noch Decke?</summary>
    public bool FreiNachOben(Raum r) => FreiNachOben(r.VonM, r.BisM, r.Stockwerk);

    private bool FreiNachOben(int vonM, int bisM, int stockwerk)
    {
        int y = (stockwerk + 1) * Katalog.RaumhoeheM * Punkt.ViertelJeMeter, von = vonM * Punkt.ViertelJeMeter, bis = bisM * Punkt.ViertelJeMeter;
        return Ueberlappende(vonM, bisM, stockwerk + 1).Count == 0
            && !_bw.Bauteile.Any(b => b.Art == BauteilArt.Decke && b.Start.Y == y && b.Start.X < bis && b.Ende.X > von);
    }

    /// <summary>Kein Raum auf dieser Strecke (Terrassen zählen als frei).</summary>
    public bool FreierRaum(int vonM, int bisM, int stockwerk) => Ueberlappende(vonM, bisM, stockwerk).All(IstTerrasse);

    /// <summary>Terrasse, über der ein neues Deckenstück läge (z. B. eine Brücke zur nächsten Stütze), oder null.</summary>
    public Raum? TerrasseUnter(Bauteil decke) => decke.Art != BauteilArt.Decke ? null
        : _raeume.Values.FirstOrDefault(r => IstTerrasse(r) && (r.Stockwerk + 1) * Katalog.RaumhoeheM * Punkt.ViertelJeMeter == decke.Start.Y
            && r.VonM * Punkt.ViertelJeMeter < decke.Ende.X && r.BisM * Punkt.ViertelJeMeter > decke.Start.X);

    /// <summary>Öltank und Gästezimmer dürfen sich nicht berühren (Designreferenz 3.4, echte Gefahr = verboten). Null = erlaubt.</summary>
    private string? GefahrNebenan(Raumart art, int vonM, int bisM, int stockwerk)
    {
        if (!art.Gefahr && !art.IstZimmer) return null;
        var nachbar = _raeume.Values.FirstOrDefault(r => r.Beruehrt(vonM, bisM, stockwerk)
            && (art.Gefahr ? Katalog[r.ArtId].IstZimmer : Katalog[r.ArtId].Gefahr));
        return nachbar is null ? null
            : T("Brandgefahr: {0} darf nicht direkt neben, über oder unter {1} liegen.", art.Name, Beschreiben(nachbar));
    }

    /// <summary>
    /// Tiefe Keller (Paket Welt und Untergrund, Teil C): Forschung je Geschoss, darüber muss auf ganzer Breite ein fertiger
    /// Kellerraum liegen, Sand ab −2 nur mit Verbau. Null = erlaubt.
    /// </summary>
    private string? TiefKellerGrund(int vonM, int bisM, int stockwerk)
    {
        var k = Katalog.Keller;
        if (k.ForschungFuer(stockwerk) is { } f && !Erforscht(f))
            return T("Für das Geschoss {0} braucht es zuerst die Forschung „{1}“.", stockwerk, ForschungName(f));
        for (int m = vonM; m < bisM; m++)
            if (!_raeume.Values.Any(r => r.Stockwerk == stockwerk + 1 && !r.ImBau && r.VonM <= m && m < r.BisM))
                return T("Ein Geschoss tiefer geht nur unter einem fertigen Kellerraum darüber (bei {0} m fehlt er).", m);
        if (_bw.Boden.ImGrundwasser(-stockwerk * Katalog.RaumhoeheM) && k.WasserhaltungForschung is { } wh && !Erforscht(wh))
            return T("Hier steht Grundwasser: Die Grube läuft voll. Erst die Forschung „{0}“, dann hält eine Pumpe den Raum trocken.", ForschungName(wh));
        if (k.VerbauBoden is { } sand && stockwerk <= k.VerbauAbStockwerk && k.VerbauForschung is { } verbau && !Erforscht(verbau))
        {
            int h = Katalog.RaumhoeheM;
            for (int m = vonM; m < bisM; m++)
                for (int t = -stockwerk * h - h; t < -stockwerk * h; t++)
                    if (_bw.Boden.ArtBei(m + 0.5, t + 0.5, _bw.Regeln).Id == sand)
                        return T("Hier liegt {0}: Die Grube würde einstürzen. Erst die Forschung „{1}“.", _bw.Regeln.Bodenart(sand).Name, ForschungName(verbau));
        }
        return null;
    }

    /// <summary>Reicht der Raum ins Grundwasser (Teil G)? Dann braucht er eine Pumpe mit Strom.</summary>
    public bool ImGrundwasser(Raum r) => r.Stockwerk < 0 && _bw.Boden.ImGrundwasser(-r.BodenM(Katalog.RaumhoeheM));

    /// <summary>Raeume, die eine Strecke auf diesem Stockwerk schon belegen, von links nach rechts (Norman 09.12.2026: beim
    /// Platzieren, z. B. einer Treppe, zeigen, welche Raeume weichen muessten).</summary>
    public IReadOnlyList<Raum> Ueberlappende(int vonM, int bisM, int stockwerk) =>
        _raeume.Values.Where(r => r.Ueberlappt(vonM, bisM, stockwerk)).OrderBy(r => r.VonM).ToList();

    /// <summary>„Zimmer Einfach (4–7 m)“.</summary>
    private string Beschreiben(Raum r) => T("{0} ({1}–{2} m)", Katalog[r.ArtId].Name, r.VonM, r.BisM);

    /// <summary>Neuer Raum; null mit Grund, wenn er nicht passt.</summary>
    /// <param name="imBau">Als Baustelle der Baufirma anlegen: Die Decke darunter darf noch fehlen (sie kommt mit dem Auftrag).</param>
    public Raum? Einrichten(string artId, int vonM, int bisM, int stockwerk, out string? grund, bool imBau = false)
    {
        var p = Pruefe(artId, vonM, bisM, stockwerk, deckePruefen: !imBau);
        grund = p.Grund;
        if (!p.Erlaubt) return null;
        var raum = new Raum(NaechsteId++, artId, vonM, bisM, stockwerk, ImBau: imBau, Ofen: OfenpreisFuer(artId) > 0);
        _raeume.Add(raum.Id, raum);
        if (!imBau) Ausheben(raum);
        _wege = null;
        LastenWeitergeben();
        return raum;
    }

    /// <summary>Setzt einen Raum mit seiner ID wieder ein (Laden, Startmotel), ohne die Regeln zu pruefen.</summary>
    public void Einsetzen(Raum raum)
    {
        if (!Katalog.Gibt(raum.ArtId)) throw new InvalidOperationException(T("Raumart „{0}“ gibt es nicht.", raum.ArtId));
        if (_raeume.ContainsKey(raum.Id)) throw new InvalidOperationException(T("Raum Nr. {0} gibt es schon.", raum.Id));
        _raeume.Add(raum.Id, raum);
        _wege = null;
        NaechsteId = Math.Max(NaechsteId, raum.Id + 1);
        LastenWeitergeben();
    }

    /// <summary>Art des leeren Raums, der nach einem Abriss zwischen zwei Raeumen stehen bleibt (Norman 10.12.2026, T-56).</summary>
    public const string LueckenArt = "flur";

    /// <summary>Liegt der Raum auf seinem Stockwerk links und rechts an anderen Raeumen? Dann bleibt beim Abriss ein Flur (T-56).</summary>
    public bool Eingebettet(Raum r) =>
        r.ArtId != LueckenArt && Katalog.Gibt(LueckenArt) && !IstTerrasse(r) && Nachbarn(r) is { Links: not null, Rechts: not null };

    /// <summary>Räume, die direkt an der linken und rechten Wand liegen. Eine Terrasse ist draußen und zählt nicht.</summary>
    public (Raum? Links, Raum? Rechts) Nachbarn(Raum r) => Nachbarn(r.VonM, r.BisM, r.Stockwerk, r.Id);

    private (Raum? Links, Raum? Rechts) Nachbarn(int vonM, int bisM, int stockwerk, int? ohne) => (
        _raeume.Values.FirstOrDefault(n => n.Id != ohne && n.Stockwerk == stockwerk && n.BisM == vonM && !IstTerrasse(n)),
        _raeume.Values.FirstOrDefault(n => n.Id != ohne && n.Stockwerk == stockwerk && n.VonM == bisM && !IstTerrasse(n)));

    /// <summary>Reisst einen Raum ab; das Tragwerk bleibt. Gibt die Erstattung in Euro zurueck (Annahme A4), -1 = gibt es nicht.</summary>
    public double Abreissen(int id)
    {
        if (!_raeume.Remove(id, out var raum)) return -1;
        _wege = null;
        LastenWeitergeben();
        return Kosten(raum) * Katalog.AbrissErstattung;
    }

    /// <summary>Zustand oder „kaputt“ aendern (Alterung, Reparatur).</summary>
    public void Aendern(Raum raum)
    {
        if (!_raeume.ContainsKey(raum.Id)) return;
        _raeume[raum.Id] = raum;
        _wege = null;
        Geaendert?.Invoke();
    }

    /// <summary>Aendert alle Raeume auf einmal (Alterung), mit einem einzigen Geaendert.</summary>
    public void AlleAendern(Func<Raum, Raum> aendern)
    {
        if (_raeume.Count == 0) return;
        foreach (var id in _raeume.Keys.ToList()) _raeume[id] = aendern(_raeume[id]) with { Id = id };
        _wege = null;
        Geaendert?.Invoke();
    }

    public void Leeren(int naechsteId = 1)
    {
        _raeume.Clear();
        _wege = null;
        NaechsteId = naechsteId;
        LastenWeitergeben();
    }

    /// <summary>Ausbaupreis eines Raums dieser Art (ohne Tragwerk).</summary>
    public double Kosten(string artId) => Katalog[artId].AusbauEuro + Katalog[artId].FensterEuro;

    /// <summary>Ausbaupreis für eine bestimmte Breite: fester Preis plus Aufschlag je Meter über der Mindestbreite.</summary>
    public double Kosten(string artId, int breiteM) =>
        Kosten(artId) + Math.Max(0, breiteM - Katalog[artId].MinBreiteM) * Katalog[artId].EuroJeMeterMehr;

    public double Kosten(Raum raum) => Kosten(raum.ArtId, raum.BreiteM);

    /// <summary>Holzofen, der mit dem Raum gebaut wird (Norman 10.12.2026: „Ofen kommt mit“): Preis je Raumart, 0 = keiner.
    /// Setzt die Spielwelt aus den Heizregeln; der Raumplan selbst kennt die Heizung nicht.</summary>
    public Func<string, double> OfenpreisFuer { get; set; } = _ => 0;

    /// <summary>
    /// Ein Raum ist erreichbar, wenn ein Weg vom Gelände über Gänge und Treppen zu ihm führt (Bauplan 0.7, Teil A).
    /// Bis 0.6 reichte irgendeine Treppe auf jedem Stockwerk darunter (<see cref="ErreichbarNachAlterRegel"/>).
    /// </summary>
    public bool Erreichbar(Raum raum) => !Katalog[raum.ArtId].BrauchtZugang || Wege.Erreichbar(raum.Stockwerk, raum.VonM, raum.BisM);

    /// <summary>Regel bis 0.6: auf jedem Stockwerk darunter irgendeine fertige Treppe (für die Meldung „Kein Weg“, M3).</summary>
    public bool ErreichbarNachAlterRegel(Raum raum) =>
        Enumerable.Range(0, Math.Max(0, raum.Stockwerk)).All(k => _raeume.Values.Any(r => r.Stockwerk == k && !r.ImBau && Katalog[r.ArtId].IstTreppe));

    /// <summary>Warum kein Weg zum Raum führt, oder null, wenn er erreichbar ist (Bauplan 0.7, M3: Meldung „Kein Weg“).</summary>
    public string? Wegproblem(Raum raum) => Erreichbar(raum) ? null
        : ErreichbarNachAlterRegel(raum) ? T("Kein Weg: Der Gang hat eine Lücke, oder die Treppe endet oben im Leeren.")
        : T("Kein Weg: Es fehlt eine Treppe darunter.");

    private global::Uprise.Core.Wege.Wegenetz? _wege;

    /// <summary>Wege im Haus; wird nach jeder Änderung der Räume neu gebaut (nicht gespeichert).</summary>
    public global::Uprise.Core.Wege.Wegenetz Wege => _wege ??= new global::Uprise.Core.Wege.Wegenetz(_raeume.Values, r => !Eingestuerzt(r),
        r => !r.ImBau && Katalog[r.ArtId].IstTreppe, Katalog.TreppeWegmeter,
        r => !r.ImBau && Katalog[r.ArtId].IstAufzug && AufzugFaehrt(r), Katalog.Aufzug.WarteWegmeter, Katalog.Aufzug.JeStockwerkWegmeter);

    /// <summary>Fährt dieses Aufzugstück (Strom da)? Setzt die Spielwelt aus der Versorgung (Bauplan 0.9 Prüffall 101).</summary>
    public Func<Raum, bool> AufzugFaehrt { get; set; } = _ => true;

    /// <summary>Ist die Forschung fertig, die eine Raumart braucht (Bauplan 0.9: Aufzug, Restaurant)? Setzt die Spielwelt.</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    /// <summary>Name einer Forschung für Meldungen; setzt die Spielwelt.</summary>
    public Func<string, string> ForschungName { get; set; } = id => id;

    /// <summary>Wege neu bauen, wenn sich etwas außerhalb der Räume ändert (z. B. Strom für den Aufzug).</summary>
    public void WegeNeu() => _wege = null;

    /// <summary>
    /// Grundpreis für Antrieb und Kabine, wenn hier ein neuer Schacht beginnt (kein Aufzugstück direkt darunter, Annahme Q1).
    /// </summary>
    public double Schachtfuss(string artId, int vonM, int bisM, int stockwerk) =>
        Katalog.Gibt(artId) && Katalog[artId].IstAufzug
        && !_raeume.Values.Any(r => Katalog[r.ArtId].IstAufzug && r.Stockwerk == stockwerk - 1 && r.VonM < bisM && r.BisM > vonM)
        && !_raeume.Values.Any(r => Katalog[r.ArtId].IstAufzug && r.Stockwerk == stockwerk + 1 && r.VonM < bisM && r.BisM > vonM)
            ? Katalog.Aufzug.GrundEuro : 0;

    /// <summary>Weglänge in Wegmetern zwischen zwei Räumen (Mitte zu Mitte), null wenn kein Weg.</summary>
    public double? Wegmeter(Raum von, Raum nach) =>
        Wege.Wegmeter(new(von.Stockwerk, (von.VonM + von.BisM) / 2.0), new(nach.Stockwerk, (nach.VonM + nach.BisM) / 2.0));

    /// <summary>Die Baufirma ist fertig: Der Raum bringt ab jetzt seine Last und ist benutzbar.</summary>
    public void Fertigstellen(int id)
    {
        if (_raeume.TryGetValue(id, out var r) && r.ImBau)
        {
            _raeume[id] = r with { ImBau = false };
            Ausheben(r);
            _wege = null;
            LastenWeitergeben();
        }
    }

    /// <summary>Ein fertiger Kellerraum ist ausgehoben: Die Grube deckt den Boden auf (Paket Welt und Untergrund, Teil B).</summary>
    private void Ausheben(Raum r)
    {
        if (r.Stockwerk >= 0) return;
        int h = Katalog.RaumhoeheM;
        _bw.Grundstueck.Graben(r.VonM, r.BisM, -r.DeckeM(h), -r.BodenM(h));
        Ausgehoben?.Invoke(r);
    }

    /// <summary>Ein Kellerraum ist fertig ausgehoben (für Funde, Teil D).</summary>
    public event Action<Raum>? Ausgehoben;

    /// <summary>Entfernt einen Raum ohne Erstattung (abgebrochene Baustelle).</summary>
    public bool Entfernen(int id)
    {
        if (!_raeume.Remove(id)) return false;
        _wege = null;
        LastenWeitergeben();
        return true;
    }

    /// <summary>Hat der Raum eine freie Seite fuer ein Fenster (kein Nachbarraum links oder rechts)?</summary>
    public bool HatFenster(Raum raum) => Fensterplatz(raum.VonM, raum.BisM, raum.Stockwerk, raum.Id);

    /// <summary>Steht der Raum noch auf einer Decke (oder im Erdgeschoss)?</summary>
    public bool Getragen(Raum raum) => raum.Stockwerk <= 0 || DeckeTraegt(raum.VonM, raum.BisM, raum.BodenM(Katalog.RaumhoeheM));

    private bool Fensterplatz(int vonM, int bisM, int stockwerk, int? ohne) =>
        Nachbarn(vonM, bisM, stockwerk, ohne) is not { Links: not null, Rechts: not null };

    /// <summary>Decken auf dieser Hoehe decken die ganze Strecke ab.</summary>
    /// <summary>
    /// Wo auf dieser Höhe zwischen vonM und bisM keine Decke liegt (Viertelmeter), auch nicht als Baustelle (<paramref name="geplant"/>).
    /// Für „Reparieren baut die fehlende Decke mit“ (Normans Test 0.8, T-187).
    /// </summary>
    public IReadOnlyList<(int Von, int Bis)> DeckenLuecken(int vonM, int bisM, int hoeheM, IEnumerable<Bauteil> geplant)
    {
        int y = hoeheM * Punkt.ViertelJeMeter;
        int bis = vonM * Punkt.ViertelJeMeter, ziel = bisM * Punkt.ViertelJeMeter;
        var luecken = new List<(int, int)>();
        foreach (var d in _bw.Bauteile.Concat(geplant).Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y && b.Ende.Y == y)
                     .OrderBy(b => Math.Min(b.Start.X, b.Ende.X)))
        {
            int a = Math.Min(d.Start.X, d.Ende.X), e = Math.Max(d.Start.X, d.Ende.X);
            if (a >= ziel) break;
            if (a > bis) luecken.Add((bis, a));
            bis = Math.Max(bis, e);
        }
        if (bis < ziel) luecken.Add((bis, ziel));
        return luecken;
    }

    private bool DeckeTraegt(int vonM, int bisM, int hoeheM)
    {
        int y = hoeheM * Punkt.ViertelJeMeter;
        int bis = vonM * Punkt.ViertelJeMeter, ziel = bisM * Punkt.ViertelJeMeter;
        foreach (var d in _bw.Bauteile.Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y).OrderBy(b => Math.Min(b.Start.X, b.Ende.X)))
        {
            int a = Math.Min(d.Start.X, d.Ende.X), e = Math.Max(d.Start.X, d.Ende.X);
            if (a > bis) break;
            bis = Math.Max(bis, e);
        }
        return bis >= ziel;
    }

    /// <summary>
    /// Nutzlast eines Raums: je Meter eine Punktlast in der Mitte des Meters (Nutzlast × 6 m Gebaeudetiefe), negative IDs.
    /// Im Erdgeschoss traegt der Boden selbst, dort gibt es keine Last. Eingestuerzte Raeume liegen als Truemmer am Boden und
    /// druecken nicht mehr auf Reste der Decke (Normans Test 0.6, 11.12.2026, T-105).
    /// </summary>
    public IEnumerable<Testlast> LastenVon(Raum r)
    {
        if (r.ImBau || Eingestuerzt(r)) yield break;
        if (r.Zwischendecke)
        {
            // Haengt an der Decke ueber dem Raum (Bauplan 0.5, 4.2: 25 kg/m²).
            double haengend = ZwischendeckeKgM2 * Materialkatalog.GebaeudetiefeMeter / 1000;
            int oben = r.DeckeM(Katalog.RaumhoeheM) * Punkt.ViertelJeMeter;
            for (int m = r.VonM; m < r.BisM; m++)
                yield return new Testlast(-(r.Id * 1000 + 500 + m), new Punkt(m * Punkt.ViertelJeMeter + 2, oben), haengend);
        }
        if (r.Stockwerk <= 0) yield break; // Erdgeschoss und Keller trägt der Boden
        double tonnen = Katalog[r.ArtId].NutzlastKgM2 * Materialkatalog.GebaeudetiefeMeter / 1000;
        int y = r.BodenM(Katalog.RaumhoeheM) * Punkt.ViertelJeMeter;
        for (int m = r.VonM; m < r.BisM; m++)
            yield return new Testlast(-(r.Id * 1000 + m), new Punkt(m * Punkt.ViertelJeMeter + 2, y), tonnen);
    }

    /// <summary>Gewicht einer Zwischendecke je m² (aus <c>leitungen.json</c>, setzt die Spielwelt).</summary>
    public double ZwischendeckeKgM2 { get; set; } = 25;

    /// <summary>Die Baufirma hat eine Zwischendecke eingebaut (oder sie wird entfernt).</summary>
    public void ZwischendeckeSetzen(int id, bool vorhanden)
    {
        if (!_raeume.TryGetValue(id, out var r) || r.Zwischendecke == vorhanden) return;
        _raeume[id] = r with { Zwischendecke = vorhanden };
        _wege = null;
        LastenWeitergeben();
    }

    /// <summary>Gibt die Raumlasten an das Bauwerk in der Mitte des Meters (Gebaeudetiefe 6 m).</summary>
    private void LastenWeitergeben()
    {
        var lasten = new List<Testlast>();
        if (!_pauschal)
            foreach (var r in _raeume.Values)
                lasten.AddRange(LastenVon(r));
        var keller = _raeume.Values.Where(r => r.Stockwerk < 0 && !r.ImBau && !Eingestuerzt(r))
            .Select(r => (r.VonM * Punkt.ViertelJeMeter, r.BisM * Punkt.ViertelJeMeter, -r.BodenM(Katalog.RaumhoeheM))).ToList();
        _bw.NutzlastenSetzen(_pauschal, lasten, keller);
        Geaendert?.Invoke();
    }
}
