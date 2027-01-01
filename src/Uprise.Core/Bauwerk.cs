using Uprise.Core.Boden;
using Uprise.Core.Statik;
using Uprise.Core.Wetter;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Ergebnis einer Pruefung: erlaubt, oder mit Grund in Alltagssprache.</summary>
public readonly record struct Pruefergebnis(bool Erlaubt, string? Grund)
{
    public static readonly Pruefergebnis Ja = new(true, null);
    public static Pruefergebnis Nein(string grund) => new(false, grund);
}

/// <summary>Alle gesetzten Bauteile. Prueft Regeln des Sandkastens (Bauplan 0.1, Abschnitt 3).</summary>
public sealed class Bauwerk
{
    private readonly SortedDictionary<int, Bauteil> _bauteile = new();

    private readonly SortedDictionary<int, Testlast> _testlasten = new();
    private IReadOnlyList<Testlast> _nutzlasten = Array.Empty<Testlast>();
    private IReadOnlyList<Testlast> _wetterlasten = Array.Empty<Testlast>();
    private Statikergebnis? _statik;
    private Statikergebnis? _statikBeiSturm;

    private readonly Dictionary<int, double> _schaden = new();
    private readonly Dictionary<int, double> _zustand = new();

    /// <param name="regeln">Regelwerte fuer Versagen, Boden und Zeit; kommen von aussen (Code-Richtlinie 3.1).</param>
    /// <param name="boden">Ohne Angabe ueberall die beste Bodenart (Fels).</param>
    public Bauwerk(Materialkatalog katalog, Regelwerk regeln, Bodenkarte? boden = null)
    {
        Katalog = katalog;
        Regeln = regeln;
        Grundstueck = new Grundstueck(boden ?? Bodenkarte.Einheitlich(Regeln.Bodenarten[^1].Id));
        Spielminuten = Regeln.StartStunde * 60;
        Grundstueck.Geaendert += () => Geaendert?.Invoke();
        Geaendert += () => _statik = _statikBeiSturm = null;
    }

    public Materialkatalog Katalog { get; }

    /// <summary>Regelwerte fuer Versagen, Boden und Zeit (Stufe 0.3).</summary>
    public Regelwerk Regeln { get; }

    /// <summary>Boden, Einsinken und Truemmer unter dem Bau.</summary>
    public Grundstueck Grundstueck { get; }

    /// <summary>Kurzweg: der Boden des Grundstuecks (traegt die Statik).</summary>
    public Bodenkarte Boden => Grundstueck.Boden;

    /// <summary>Kurzweg: wie weit Fundamente und Fuesse eingesunken sind (geht in die Statik ein).</summary>
    public Setzungen Setzungen => Grundstueck.Setzungen;

    /// <summary>Spielzeit in Minuten seit Tag 1, 00:00 (Bauplan 0.3, Abschnitt 5). Zieht mit Teil B in die Spielwelt um.</summary>
    public double Spielminuten { get; set; }

    /// <summary>Verbrauchter Anteil der Haltezeit je Teil (0 bis 1, Bauplan 0.3, Abschnitt 3).</summary>
    public IReadOnlyDictionary<int, double> Schaden => _schaden;

    public double SchadenVon(int id) => _schaden.GetValueOrDefault(id);

    public void SetzeSchaden(int id, double anteil)
    {
        if (anteil <= 0) _schaden.Remove(id);
        else _schaden[id] = anteil;
    }

    /// <summary>Zustand je Teil, 0 bis 1 (Bauplan 0.4, Abschnitt 9). Fehlt ein Teil, ist es neu (100 %).</summary>
    public IReadOnlyDictionary<int, double> Zustaende => _zustand;

    public double ZustandVon(int id) => _zustand.GetValueOrDefault(id, 1.0);

    /// <summary>Tragkraft = Grundwert × (0,5 + 0,5 × Zustand); bei 60 % also 80 % (Zahlenpaket 3.3).</summary>
    public double Tragfaktor(int id) => 0.5 + 0.5 * ZustandVon(id);

    /// <summary>Setzt den Zustand mehrerer Teile auf einmal; die Statik rechnet danach einmal neu.</summary>
    public void ZustaendeSetzen(IEnumerable<(int Id, double Zustand)> werte)
    {
        bool geaendert = false;
        foreach (var (id, z) in werte)
        {
            if (!_bauteile.ContainsKey(id)) continue;
            double neu = Math.Clamp(z, 0, 1);
            if (Math.Abs(ZustandVon(id) - neu) < 1e-12) continue;
            if (neu >= 1) _zustand.Remove(id);
            else _zustand[id] = neu;
            geaendert = true;
        }
        if (geaendert) Geaendert?.Invoke();
    }

    public void ZustandSetzen(int id, double zustand) => ZustaendeSetzen(new[] { (id, zustand) });

    /// <summary>Gewicht eines Teils in Tonnen (fuer Truemmer).</summary>
    public double GewichtTonnen(Bauteil teil) => Katalog.Gibt(teil.MaterialId) ? Katalog.Berechne(teil).GewichtKg / 1000 : 0;

    /// <summary>Bodendruck und Einsinken je Fundament und freiem Fuss fuer den aktuellen Stand.</summary>
    public IReadOnlyList<Gruendung> Gruendungen() =>
        GruendungenMit(_bauteile.Values, Statik);

    /// <summary>Bodendruck und Einsinken mit anderen Bauteilen und ihrer Statik (Vorschau beim Bauen).</summary>
    public IReadOnlyList<Gruendung> GruendungenMit(IReadOnlyCollection<Bauteil> liste, Statikergebnis statik) =>
        Gruendungsrechnung.Ermitteln(liste, statik, Boden, Regeln, Katalog, KellerTiefe);

    public IEnumerable<Bauteil> Bauteile => _bauteile.Values;

    public int Anzahl => _bauteile.Count;

    /// <summary>Naechste freie ID; IDs werden nie wiederverwendet (Leitplanke L2).</summary>
    public int NaechsteId { get; private set; } = 1;

    /// <summary>Wird nach jeder Aenderung ausgeloest.</summary>
    public event Action? Geaendert;

    /// <summary>Wird ausgeloest, nachdem Teile eingestuerzt sind (Versagen oder Abriss mit Folgen), damit z. B. Raeume ohne Decke
    /// mit einstuerzen (Spieltest 09.12.2026, T-36).</summary>
    public event Action? Eingestuerzt;

    /// <summary>Meldet einen Einsturz an alle, die darauf reagieren (<see cref="Eingestuerzt"/>).</summary>
    public void EinsturzMelden() => Eingestuerzt?.Invoke();

    /// <summary>Sandsaecke zum Ausprobieren (Bauplan 0.2, Abschnitt 2, Punkt 7).</summary>
    public IEnumerable<Testlast> Testlasten => _testlasten.Values;

    public int NaechsteLastId { get; private set; } = 1;

    /// <summary>Ergebnis der Statik fuer den aktuellen Stand; wird nach jeder Aenderung neu gerechnet (Bauplan 0.2, Abschnitt 10).</summary>
    public Statikergebnis Statik => _statik ??= StatikMit(_bauteile.Values.ToList());

    /// <summary>true im Sandkasten: jede Decke traegt pauschal 200 kg/m². Im Motel bringen die Raeume ihre Last mit.</summary>
    public bool PauschaleNutzlast { get; private set; } = true;

    /// <summary>Lasten der Raeume (Punktlasten, Id negativ). Setzt der <see cref="Welt.Raumplan"/> nach jeder Aenderung.</summary>
    public IReadOnlyList<Testlast> Nutzlasten => _nutzlasten;

    /// <summary>Wo Kellerräume liegen (von/bis in Viertelmetern). Ein Kellerraum trägt wie ein Fundament
    /// (Normans Test 0.9, R26-1, 19.12.2026). Setzt der <see cref="Welt.Raumplan"/>.</summary>
    /// <remarks>TiefeM = Kellerboden in Metern unter der Bodenlinie (−1 → 3 m, −5 → 15 m).</remarks>
    public IReadOnlyList<(int VonX, int BisX, int TiefeM)> Kellerbereiche { get; private set; } = Array.Empty<(int, int, int)>();

    /// <summary>Steht diese Stelle der Bodenlinie auf einem Kellerraum (Ränder zählen mit, dort stehen die Kellerwände)?</summary>
    public bool UeberKeller(int xViertel) => KellerTiefe(xViertel) is not null;

    /// <summary>Boden des tiefsten Kellers an dieser Stelle (Meter unter der Bodenlinie) oder null (Paket Welt und Untergrund, Teil C).</summary>
    public int? KellerTiefe(int xViertel)
    {
        int? tiefe = null;
        foreach (var k in Kellerbereiche)
            if (k.VonX <= xViertel && xViertel <= k.BisX) tiefe = Math.Max(tiefe ?? 0, k.TiefeM);
        return tiefe;
    }

    public void NutzlastenSetzen(bool pauschal, IReadOnlyList<Testlast> lasten, IReadOnlyList<(int VonX, int BisX, int TiefeM)>? keller = null)
    {
        Kellerbereiche = keller ?? Array.Empty<(int, int, int)>();
        PauschaleNutzlast = pauschal;
        _nutzlasten = lasten;
        Geaendert?.Invoke();
    }

    // ---------- Wind (Paket Hochbau mit Stahl, R45-1) ----------

    public Windregeln Windregeln { get; init; } = Windregeln.Standard();

    /// <summary>Winddruck, der gerade auf dem Haus liegt (kN je m²); setzt die <see cref="Wetter.Windlage"/>.</summary>
    public double WindKNjeM2 { get; private set; }

    /// <summary>Kann es in diesem Spiel Wind geben? Dann planen die Bauvorschauen gleich für den Sturm.</summary>
    public bool WindMoeglich { get; private set; }

    public void WindSetzen(double kNjeM2, bool moeglich)
    {
        if (WindKNjeM2 == kNjeM2 && WindMoeglich == moeglich) return;
        bool rechnen = WindKNjeM2 != kNjeM2 && WindTrifft(_bauteile.Values);
        WindKNjeM2 = kNjeM2;
        WindMoeglich = moeglich;
        if (rechnen) Geaendert?.Invoke();
    }

    /// <summary>Höchste Decke oder höchster Träger in Metern.</summary>
    public double HoeheMeter => Hoehe(_bauteile.Values);

    private static double Hoehe(IEnumerable<Bauteil> liste) => liste.Where(b => b.IstWaagerecht).Select(b => b.Start.YMeter).DefaultIfEmpty(0).Max();

    private bool WindTrifft(IEnumerable<Bauteil> liste) => Hoehe(liste) > Windregeln.AbHoeheM;

    /// <summary>Reicht das Haus bis dort, wo der Wind drückt?</summary>
    public bool ImWind => WindTrifft(_bauteile.Values);

    /// <summary>Wie die Statik im Sturm aussähe (Schalter „Bei Sturm“, Sturmwarnung); niedrige Häuser wie jetzt.</summary>
    public Statikergebnis StatikBeiSturm => _statikBeiSturm ??= !ImWind ? Statik : StatikMit(_bauteile.Values.ToList(), null, Windregeln.SturmKNjeM2);

    /// <summary>Statik im Sturm mit einer anderen Bauteilliste (Vorschau des Windverbands).</summary>
    public Statikergebnis StatikBeiSturmMit(IReadOnlyList<Bauteil> liste) => StatikMit(liste, null, Windregeln.SturmKNjeM2);

    /// <summary>Statik, mit der geplant wird: im Motel mit möglichem Wind die im Sturm, sonst die jetzige.</summary>
    public Statikergebnis Planstatik => WindMoeglich ? StatikBeiSturm : Statik;

    /// <summary>Wie <see cref="Planstatik"/>, aber mit einer anderen Bauteilliste (Bauvorschau, Aufwerten).</summary>
    public Statikergebnis PlanstatikMit(IReadOnlyList<Bauteil> liste, IEnumerable<Testlast>? zusatz = null) =>
        StatikMit(liste, zusatz, WindMoeglich ? Windregeln.SturmKNjeM2 : WindKNjeM2);

    /// <summary>Statik mit einer anderen Bauteilliste und zusaetzlichen Lasten beim jetzigen Wind.</summary>
    public Statikergebnis StatikMit(IReadOnlyList<Bauteil> liste, IEnumerable<Testlast>? zusatz = null) => StatikMit(liste, zusatz, WindKNjeM2);

    private Statikergebnis StatikMit(IReadOnlyList<Bauteil> liste, IEnumerable<Testlast>? zusatz, double wind) =>
        Statikrechnung.Berechne(liste, zusatz is null ? AlleLasten() : AlleLasten().Concat(zusatz).ToList(), Katalog,
            Setzungen.Funktion(liste), PauschaleNutzlast, Tragfaktor,
            wind > 0 ? new Windlast(wind, Windregeln.AbHoeheM) : null);

    private List<Testlast> AlleLasten() => _testlasten.Values.Concat(_nutzlasten).Concat(_wetterlasten).ToList();

    /// <summary>
    /// Schnee und Regen auf den Dächern (Paket Wetter, Teil C/D). Nur wirklich andere Lasten lösen eine neue Statikrechnung
    /// aus: Die Schneedecke setzt nach jeder Änderung neu, sonst riefe eine Meldung endlos die nächste hervor.
    /// </summary>
    public IReadOnlyList<Testlast> Wetterlasten => _wetterlasten;

    public void WetterlastenSetzen(IReadOnlyList<Testlast> lasten)
    {
        if (_wetterlasten.SequenceEqual(lasten)) return;
        _wetterlasten = lasten;
        Geaendert?.Invoke();
    }

    public Bauteil? Finde(int id) => _bauteile.GetValueOrDefault(id);

    /// <summary>Bringt Start und Ende in die feste Reihenfolge (links/unten zuerst).</summary>
    public static (Punkt Start, Punkt Ende) Ordnen(Punkt a, Punkt b) =>
        (a.X < b.X || (a.X == b.X && a.Y <= b.Y)) ? (a, b) : (b, a);

    /// <summary>Darf ein Bauteil so gesetzt werden?</summary>
    /// <param name="auflagerPruefen">Auch pruefen, ob das Teil aufliegt (beim Bauen ja; beim Laden und Rueckgaengig nein).</param>
    /// <param name="tiefeMeter">Nur beim Fundament: 1 bis 3 m.</param>
    public Pruefergebnis Pruefe(BauteilArt art, string materialId, Punkt a, Punkt b, bool auflagerPruefen = true, int tiefeMeter = 0)
    {
        if (!Katalog.Gibt(materialId))
            return Pruefergebnis.Nein(T("Unbekanntes Material „{0}“.", materialId));
        if (art == BauteilArt.Fundament)
        {
            if (!Katalog.Erlaubt(art, materialId))
                return Pruefergebnis.Nein(T("Fundamente gibt es aus Mauerwerk (Stein) oder Stahlbeton."));
            if (a.Y != 0 || b.Y != 0)
                return Pruefergebnis.Nein(T("Ein Fundament kommt in den Boden: auf der Bodenlinie ziehen."));
            if (tiefeMeter is < MinFundamentTiefe or > MaxFundamentTiefe)
                return Pruefergebnis.Nein(T("Ein Fundament ist {0} bis {1} m tief.", MinFundamentTiefe, MaxFundamentTiefe));
            int von = Math.Min(a.X, b.X), bis = Math.Max(a.X, b.X);
            if (Kellerbereiche.Any(k => von < k.BisX && bis > k.VonX))
                return Pruefergebnis.Nein(T("Hier ist schon ein Keller. Der Keller trägt wie ein Fundament, darüber braucht es keins."));
        }
        else if (!Katalog.Erlaubt(art, materialId))
            return Pruefergebnis.Nein(Katalog[materialId].Hinweis ?? T("{0} aus {1} gibt es nicht.", Bauteil.ArtName(art), Katalog[materialId].Name));
        if (!Raster.ImBaugelaende(a) || !Raster.ImBaugelaende(b) || Math.Max(a.X, b.X) > Grundstueck.BreiteMeter * Punkt.ViertelJeMeter)
            return Pruefergebnis.Nein(T("Außerhalb des Baugeländes."));
        if (art == BauteilArt.Windverband) return PruefeWindverband(materialId, a, b, auflagerPruefen);
        bool senkrecht = Bauteil.IstSenkrechteArt(art);
        if (senkrecht && a.X != b.X)
            return Pruefergebnis.Nein(T("Eine {0} steht senkrecht.", Bauteil.ArtName(art)));
        if (!senkrecht && a.Y != b.Y)
            return Pruefergebnis.Nein(T("Ein {0} liegt waagerecht.", Bauteil.ArtName(art)));
        if (a == b)
            return Pruefergebnis.Nein(T("Zu kurz."));
        int schritt = Raster.Schritt(art);
        if (a.X % schritt != 0 || a.Y % schritt != 0 || b.X % schritt != 0 || b.Y % schritt != 0)
            return Pruefergebnis.Nein(T("Liegt nicht auf dem Raster."));

        var (start, ende) = Ordnen(a, b);
        var neu = new Bauteil(0, art, materialId, start, ende, tiefeMeter);
        foreach (var vorhanden in _bauteile.Values)
        {
            if (Ueberlappt(neu, vorhanden))
                return Pruefergebnis.Nein(T("Überlappt mit {0} Nr. {1}.", Bauteil.ArtName(vorhanden.Art), vorhanden.Id));
        }
        if (auflagerPruefen && DurchDecke(neu) is { } decke)
            return Pruefergebnis.Nein(T("Eine {0} endet an {1} Nr. {2} – darüber eine neue setzen, sonst trägt sie die Decke nicht.",
                Bauteil.ArtName(art), Bauteil.ArtName(decke.Art), decke.Id));
        if (auflagerPruefen)
        {
            var liste = _bauteile.Values.ToList();
            if (Tragpruefung.ZuKurz(neu, liste))
                return Pruefergebnis.Nein(T("Zu kurz: Eine {0} ist mindestens {1} m hoch. Kürzer geht nur genau zwischen zwei Trägern oder Decken.",
                    Bauteil.ArtName(art), Tragpruefung.MindesthoeheMeter));
            var stehend = Tragpruefung.StehendeBauteile(liste);
            if (!Tragpruefung.Steht(neu, liste, stehend, out var grund))
                return Pruefergebnis.Nein(T("Hängt in der Luft: {0}", grund));
            int ueberstand = Tragpruefung.UeberstandViertel(neu, liste, stehend);
            if (ueberstand > Tragpruefung.KragarmViertel)
                return PruefeUeberstand(neu with { Id = NaechsteId }, liste, ueberstand / (double)Punkt.ViertelJeMeter);
        }
        return Pruefergebnis.Ja;
    }

    /// <summary>Breitestes Feld für einen Windverband (Meter); längere Streben wären zu schlank.</summary>
    public const int WindverbandHoechstbreiteM = 12;

    /// <summary>Windverband (Paket Hochbau): ein Kreuz je Feld zwischen zwei Stützen, höchstens ein Stockwerk hoch.</summary>
    private Pruefergebnis PruefeWindverband(string materialId, Punkt a, Punkt b, bool auflagerPruefen)
    {
        if (a.X >= b.X || a.Y >= b.Y) return Pruefergebnis.Nein(T("Zu kurz."));
        if (b.Y - a.Y > Raster.StockwerkMeter * Punkt.ViertelJeMeter)
            return Pruefergebnis.Nein(T("Ein Windverband geht über ein Stockwerk."));
        if (b.X - a.X > WindverbandHoechstbreiteM * Punkt.ViertelJeMeter)
            return Pruefergebnis.Nein(T("Zu breit: Ein Windverband überspannt höchstens {0} m. Eine Stütze dazwischen hilft.", WindverbandHoechstbreiteM));
        var neu = new Bauteil(0, BauteilArt.Windverband, materialId, a, b);
        if (_bauteile.Values.FirstOrDefault(v => Ueberlappt(neu, v)) is { } da)
            return Pruefergebnis.Nein(T("Hier ist schon ein Windverband (Nr. {0}).", da.Id));
        if (!auflagerPruefen) return Pruefergebnis.Ja;
        var liste = _bauteile.Values.ToList();
        return Tragpruefung.Steht(neu, liste, Tragpruefung.StehendeBauteile(liste), out var grund) ? Pruefergebnis.Ja : Pruefergebnis.Nein(grund!);
    }

    /// <summary>
    /// Stütze oder Wand, die durch eine Decke oder einen Träger hindurch weiterläuft (Normans Test 0.8, T-182): Sie wäre nur
    /// an ihren Enden verbunden und trüge die Decke nicht. Darum endet sie an der Decke.
    /// </summary>
    private Bauteil? DurchDecke(Bauteil neu)
    {
        if (neu.Art is not (BauteilArt.Stuetze or BauteilArt.Wand)) return null;
        return _bauteile.Values.FirstOrDefault(d => d.IstWaagerecht && !d.IstFundament
            && d.Start.Y > neu.Start.Y && d.Start.Y < neu.Ende.Y && neu.Start.X >= d.Start.X && neu.Start.X <= d.Ende.X);
    }

    /// <summary>
    /// Neue Decke (T-183): Stützen und Wände, die schon knapp darunter enden (an der sichtbaren Unterkante, weil beim Bau
    /// noch keine Decke da war), reichen jetzt bis an die Deckenlinie und tragen sie – wie beim Laden.
    /// </summary>
    private void UnterDeckeAnschliessen(Bauteil decke)
    {
        var nurDecke = new[] { decke };
        foreach (var t in _bauteile.Values.Where(t => t.IstSenkrecht).ToList())
        {
            var neu = Deckenanschluss.Anschliessen(t, nurDecke);
            if (neu != t) _bauteile[t.Id] = neu;
        }
    }

    /// <summary>Laengerer Ueberstand: erlaubt, solange die Statik ihn haelt (F2, Norman 08.12.2026).</summary>
    private Pruefergebnis PruefeUeberstand(Bauteil neu, List<Bauteil> liste, double meter)
    {
        liste.Add(neu);
        var ergebnis = StatikMit(liste);
        var teil = ergebnis.Fuer(neu.Id);
        if (teil is not null && teil.Auslastung <= 1.0) return Pruefergebnis.Ja;
        string auslastung = teil is null ? "" : T(" (Auslastung {0:0} %)", teil.Auslastung * 100);
        return Pruefergebnis.Nein(
            T("Der Überstand von {0:0.##} m hält nicht{1}. Kürzer bauen oder eine Stütze darunter setzen.", meter, auslastung));
    }

    /// <summary>Eine Testlast darf auf jedem stehenden Traeger, jeder stehenden Decke ueber dem Boden und auf jedem Stuetzenkopf stehen.</summary>
    public Pruefergebnis PruefeTestlast(Punkt ort, double tonnen)
    {
        if (tonnen <= 0) return Pruefergebnis.Nein(T("Die Testlast braucht ein Gewicht."));
        if (_testlasten.Values.Any(t => t.Ort == ort)) return Pruefergebnis.Nein(T("Hier steht schon eine Testlast."));
        var liste = _bauteile.Values.ToList();
        var stehend = Tragpruefung.StehendeBauteile(liste);
        bool getragen = liste.Any(b => stehend.Contains(b.Id) && (b.IstSenkrecht
            ? b.Ende == ort
            : b.Start.Y > 0 && b.Enthaelt(ort)));
        return getragen ? Pruefergebnis.Ja : Pruefergebnis.Nein(T("Testlasten kommen auf einen Träger, eine Decke oder einen Stützenkopf."));
    }

    /// <summary>Steht die Testlast noch auf einem stehenden Teil? (Nach einem Einsturz faellt sie sonst mit.)</summary>
    public bool TestlastGetragen(Testlast last, IReadOnlySet<int> stehend) =>
        last.Ort.Y == 0 || _bauteile.Values.Any(b => !b.IstFundament && stehend.Contains(b.Id) && (b.IstSenkrecht
            ? b.Ende == last.Ort
            : b.Start.Y > 0 && b.Enthaelt(last.Ort)));

    public Testlast? TestlastSetzen(Punkt ort, double tonnen, out string? grund)
    {
        var pruefung = PruefeTestlast(ort, tonnen);
        grund = pruefung.Grund;
        if (!pruefung.Erlaubt) return null;
        var last = new Testlast(NaechsteLastId++, ort, tonnen);
        _testlasten.Add(last.Id, last);
        Geaendert?.Invoke();
        return last;
    }

    /// <summary>Setzt eine Testlast mit ihrer ID wieder ein (Laden); ohne Pruefung, ob sie getragen wird.</summary>
    public void TestlastEinsetzen(Testlast last)
    {
        if (_testlasten.ContainsKey(last.Id)) throw new InvalidOperationException(T("Testlast Nr. {0} gibt es schon.", last.Id));
        if (last.Tonnen <= 0) throw new InvalidOperationException(T("Testlast Nr. {0} hat kein Gewicht.", last.Id));
        _testlasten.Add(last.Id, last);
        NaechsteLastId = Math.Max(NaechsteLastId, last.Id + 1);
        Geaendert?.Invoke();
    }

    public bool TestlastEntfernen(int id)
    {
        if (!_testlasten.Remove(id)) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Die Testlast am naechsten zum Punkt (Meter), hoechstens im Abstand.</summary>
    public Testlast? TestlastAm(double xMeter, double yMeter, double maxAbstandMeter) =>
        _testlasten.Values
            .Select(t => (t, d: Math.Sqrt(Math.Pow(t.Ort.XMeter - xMeter, 2) + Math.Pow(t.Ort.YMeter + 0.5 - yMeter, 2))))
            .Where(x => x.d <= maxAbstandMeter)
            .OrderBy(x => x.d)
            .Select(x => x.t)
            .FirstOrDefault();

    /// <summary>Setzt ein neues Bauteil. Gibt null zurueck, wenn es nicht erlaubt ist.</summary>
    public const int MinFundamentTiefe = 1;
    public const int MaxFundamentTiefe = 3;

    /// <param name="tiefeMeter">Nur beim Fundament: 1 bis 3 m (ohne Angabe 1 m).</param>
    public Bauteil? Hinzufuegen(BauteilArt art, string materialId, Punkt a, Punkt b, out string? grund, int tiefeMeter = 0)
    {
        if (art == BauteilArt.Fundament && tiefeMeter == 0) tiefeMeter = MinFundamentTiefe;
        if (art != BauteilArt.Fundament) tiefeMeter = 0;
        var pruefung = Pruefe(art, materialId, a, b, tiefeMeter: tiefeMeter);
        grund = pruefung.Grund;
        if (!pruefung.Erlaubt) return null;
        var (start, ende) = Ordnen(a, b);
        var bauteil = new Bauteil(NaechsteId++, art, materialId, start, ende, tiefeMeter);
        _bauteile.Add(bauteil.Id, bauteil);
        if (art == BauteilArt.Decke) UnterDeckeAnschliessen(bauteil);
        Geaendert?.Invoke();
        return bauteil;
    }

    /// <summary>Setzt ein Bauteil mit seiner bisherigen ID wieder ein (Rueckgaengig, Laden).</summary>
    public void Einsetzen(Bauteil bauteil)
    {
        var pruefung = Pruefe(bauteil.Art, bauteil.MaterialId, bauteil.Start, bauteil.Ende, auflagerPruefen: false, tiefeMeter: bauteil.TiefeMeter);
        if (!pruefung.Erlaubt)
            throw new InvalidOperationException(T("Bauteil Nr. {0} passt nicht: {1}", bauteil.Id, pruefung.Grund));
        if (_bauteile.ContainsKey(bauteil.Id))
            throw new InvalidOperationException(T("Bauteil Nr. {0} gibt es schon.", bauteil.Id));
        _bauteile.Add(bauteil.Id, bauteil);
        NaechsteId = Math.Max(NaechsteId, bauteil.Id + 1);
        Geaendert?.Invoke();
    }

    /// <summary>
    /// Darf das Teil abgerissen werden? Ab Stufe 0.3 immer (Abriss-Sperre aufgehoben, Designreferenz 5.5); was dabei mit
    /// einstuerzt, sagt <see cref="MitEinsturz"/>.
    /// </summary>
    public Pruefergebnis PruefeAbriss(int id) =>
        _bauteile.ContainsKey(id) ? Pruefergebnis.Ja : Pruefergebnis.Nein(T("Dieses Bauteil gibt es nicht."));

    /// <summary>Teile, die nur auf diesem Teil aufliegen und beim Abriss mit einstuerzen wuerden (fuer die Rueckfrage).</summary>
    public IReadOnlyList<Bauteil> MitEinsturz(int id) =>
        _bauteile.ContainsKey(id) ? Tragpruefung.GetragenVon(id, _bauteile.Values.ToList()) : Array.Empty<Bauteil>();

    /// <summary>Kurztext fuer die Rueckfrage, z. B. „Träger Nr. 4, Decke/Boden Nr. 7 und 3 weitere“.</summary>
    public static string Aufzaehlen(IReadOnlyList<Bauteil> teile) =>
        string.Join(", ", teile.Take(4).Select(b => T("{0} Nr. {1}", Bauteil.ArtName(b.Art), b.Id)))
        + (teile.Count > 4 ? T(" und {0} weitere", teile.Count - 4) : "");

    public bool Entfernen(int id)
    {
        if (!_bauteile.Remove(id)) return false;
        _schaden.Remove(id);
        _zustand.Remove(id);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>
    /// Ein stehendes Teil in einem anderen Material neu bauen (Upgrade-Werkzeug, T-195): gleiche Stelle und ID, damit Leitungen
    /// darin und Räume darauf bleiben. Das neue Teil ist unbeschädigt.
    /// </summary>
    public bool MaterialTauschen(int id, string materialId)
    {
        if (!_bauteile.TryGetValue(id, out var alt) || !Katalog.Gibt(materialId)) return false;
        _bauteile[id] = alt with { MaterialId = materialId };
        _schaden.Remove(id);
        _zustand.Remove(id);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Leert das Bauwerk; die ID-Zaehlung beginnt neu (nur beim Laden).</summary>
    public void Leeren(int naechsteId = 1, int naechsteLastId = 1, int naechsteTruemmerId = 1)
    {
        _bauteile.Clear();
        _testlasten.Clear();
        _schaden.Clear();
        _zustand.Clear();
        Grundstueck.Leeren(naechsteTruemmerId);
        NaechsteId = naechsteId;
        NaechsteLastId = naechsteLastId;
        Geaendert?.Invoke();
    }

    /// <summary>Summe aus Preis, Gewicht und Bauzeit aller Bauteile (nur Anzeige).</summary>
    public Kennzahlen Summe() =>
        _bauteile.Values.Aggregate(new Kennzahlen(), (s, b) => s + Katalog.Berechne(b));

    /// <summary>Das Bauteil, das dem Punkt (in Metern) am naechsten liegt, hoechstens im Abstand.</summary>
    public Bauteil? AmPunkt(double xMeter, double yMeter, double maxAbstandMeter)
    {
        Bauteil? bestes = null;
        double besterAbstand = maxAbstandMeter;
        foreach (var b in _bauteile.Values)
        {
            double abstand = Abstand(b, xMeter, yMeter);
            if (abstand <= besterAbstand)
            {
                besterAbstand = abstand;
                bestes = b;
            }
        }
        return bestes;
    }

    private static double Abstand(Bauteil b, double x, double y)
    {
        if (b.IstWindverband) return b.AbstandZuStreben(x, y);
        double cx = Math.Clamp(x, b.Start.XMeter, b.Ende.XMeter);
        double cy = Math.Clamp(y, b.Start.YMeter, b.Ende.YMeter);
        return Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
    }

    /// <summary>Zwei Bauteile auf derselben Linie, die sich ueber eine Strecke decken (Beruehren am Ende ist erlaubt).</summary>
    public static bool Ueberlappt(Bauteil a, Bauteil b)
    {
        if (a.IstFundament != b.IstFundament) return false; // Fundament liegt im Boden, darauf darf gebaut werden
        if (a.IstWindverband || b.IstWindverband)
            return a.IstWindverband && b.IstWindverband && Math.Min(a.Ende.X, b.Ende.X) > Math.Max(a.Start.X, b.Start.X)
                && Math.Min(a.Ende.Y, b.Ende.Y) > Math.Max(a.Start.Y, b.Start.Y);
        if (a.IstSenkrecht != b.IstSenkrecht) return false;
        if (a.IstSenkrecht)
            return a.Start.X == b.Start.X && Math.Min(a.Ende.Y, b.Ende.Y) > Math.Max(a.Start.Y, b.Start.Y);
        return a.Start.Y == b.Start.Y && Math.Min(a.Ende.X, b.Ende.X) > Math.Max(a.Start.X, b.Start.X);
    }
}
