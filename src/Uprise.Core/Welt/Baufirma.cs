using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>
/// Die externe Baufirma (Bauplan 0.4, Abschnitt 8): arbeitet die Bauauftraege der Reihe nach ab. Mit einem zweiten Bautrupp
/// laeuft der naechste Auftrag gleichzeitig, wenn er nicht an derselben Stelle baut wie ein Auftrag vor ihm (Annahme H-A2).
/// Ein Teil zaehlt fuer die Statik erst, wenn es fertig ist. Im Sandkasten (<see cref="Sofort"/>) steht alles sofort,
/// dann mit Rueckgaengig ueber den <see cref="Verlauf"/>.
/// </summary>
public sealed class Baufirma : ISpielsystem
{
    /// <summary>Beim Abbrechen kommt fuer schon gebaute Teile die Haelfte zurueck (Annahme A4).</summary>
    public const double ErstattungGebaut = 0.5;

    private const double Genauigkeit = 1e-6;

    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;
    private readonly Verlauf _verlauf;
    private readonly List<Bauauftrag> _auftraege = new();
    private readonly Kasse _kasse;
    private readonly Leitungsplan _leitungen;

    /// <param name="kasse">Bezahlt wird beim Auftrag (Bauplan 0.4, Abschnitt 8); im Sandkasten ist die Kasse unbegrenzt.</param>
    public Baufirma(Bauwerk bauwerk, Raumplan plan, Verlauf verlauf, Kasse kasse, Leitungsplan leitungen)
    {
        _bw = bauwerk;
        _plan = plan;
        _verlauf = verlauf;
        _kasse = kasse;
        _leitungen = leitungen;
        _leitungen.Zerstoert += LeitungenErstatten;
    }

    /// <summary>Läuft gerade ein Abbruch? Dann gibt es für Leitungen, die damit ihren Halt verlieren, das Geld zurück.</summary>
    private bool _abbruch;

    /// <summary>
    /// T-162 (Normans Test 0.8): Leitungen dürfen schon in Baustellen geplant werden. Wird die Baustelle abgebrochen, fallen sie
    /// mit weg; ihr Preis kommt voll zurück (noch nicht verlegte über ihren eigenen Auftrag).
    /// </summary>
    private void LeitungenErstatten(IReadOnlyList<Leitung> weg)
    {
        if (!_abbruch) return;
        foreach (var l in weg)
        {
            var eigener = _auftraege.FirstOrDefault(a => a.Schritte.Any(s => s.LeitungId == l.Id));
            if (eigener is not null) Abbrechen(eigener.Id);
            else if (l.Fertig) _kasse.Buchen(Buchungsgruppe.Bau, T("Erstattung {0}", _leitungen.Regeln[l.MaterialId].Name), _leitungen.Preis(l));
        }
    }

    /// <summary>Wie viele Bautrupps arbeiten (1 oder 2; der zweite kostet am Tag, Zahlenpaket N3).</summary>
    public int Trupps { get; private set; } = 1;

    public const int HoechstensTrupps = 2;

    public void TruppsSetzen(int anzahl)
    {
        Trupps = Math.Clamp(anzahl, 1, HoechstensTrupps);
        Geaendert?.Invoke();
    }

    /// <summary>Auftraege, an denen gerade gearbeitet wird: der erste, mit zweitem Trupp auch der naechste, der keinem
    /// frueheren Auftrag in die Quere kommt (Abstand mindestens 1 m, damit Stuetzen nicht geteilt werden).</summary>
    public IReadOnlyList<Bauauftrag> InArbeit
    {
        get
        {
            var aktiv = new List<Bauauftrag>();
            for (int i = 0; i < _auftraege.Count && aktiv.Count < Trupps; i++)
            {
                if (Ruht(_auftraege[i])) continue; // Blindgänger: dieser Auftrag wartet (Norman 22.12.2026)
                var (von, bis) = Bereich(_auftraege[i]);
                bool frei = _auftraege.Take(i).All(f => Bereich(f) is var (v, b) && (bis + 1 <= v || von >= b + 1));
                if (i == 0 || frei) aktiv.Add(_auftraege[i]);
                else break;
            }
            return aktiv;
        }
    }

    /// <summary>
    /// Baut <paramref name="oben"/> auf <paramref name="unten"/> auf, so dass <paramref name="oben"/> nicht zuerst gebaut
    /// werden darf? Raum-, Zwischendecken-, Ofen- und Einbau-Aufträge vorsichtshalber immer ja. Bauteile: ja, wenn ein
    /// senkrechtes Teil auf einem waagrechten steht oder ein waagrechtes auf einem senkrechten liegt. Leitungen: ja, wenn
    /// sie in einer geplanten Decke, Wand oder Installationswand von „unten“ liegen (T-179); Bauteile brauchen keine Leitung.
    /// </summary>
    private bool Haengt(Bauauftrag oben, Bauauftrag unten)
    {
        static bool NurTeile(Bauauftrag a) => a.RaumId is null && a.Schritte.All(s => s.Teil is not null);
        static bool NurLeitungen(Bauauftrag a) => a.RaumId is null && a.Schritte.All(s => s.LeitungId is not null);
        if (NurTeile(oben) && NurTeile(unten)) return oben.OffeneTeile.Any(a => unten.OffeneTeile.Any(b => SitztAuf(a, b)));
        if (NurTeile(oben) && NurLeitungen(unten)) return false;
        if (NurLeitungen(oben) && NurLeitungen(unten)) return false;
        if (NurLeitungen(oben) && NurTeile(unten))
            return oben.Schritte.Select(s => _leitungen.Finde(s.LeitungId!.Value)).OfType<Leitung>()
                .Any(l => unten.OffeneTeile.Any(t => LiegtIn(l, t)));
        return true;
    }

    /// <summary>Liegt die Leitung (ein Stück weit) in diesem Bauteil?</summary>
    private static bool LiegtIn(Leitung l, Bauteil t)
    {
        if (l.IstSenkrecht != t.IstSenkrecht || t.IstFundament) return false;
        return l.IstSenkrecht
            ? l.Start.X == t.Start.X && Math.Min(l.Ende.Y, t.Ende.Y) > Math.Max(l.Start.Y, t.Start.Y)
            : l.Start.Y == t.Start.Y && Math.Min(l.Ende.X, t.Ende.X) > Math.Max(l.Start.X, t.Start.X);
    }

    /// <summary>Liegt oder steht <paramref name="oben"/> auf <paramref name="unten"/>?</summary>
    private static bool SitztAuf(Bauteil oben, Bauteil unten)
    {
        static bool Zwischen(int x, int a, int b) => x >= Math.Min(a, b) && x <= Math.Max(a, b);
        if (oben.IstSenkrecht && !unten.IstSenkrecht)
            return Math.Min(oben.Start.Y, oben.Ende.Y) == unten.Start.Y && Zwischen(oben.Start.X, unten.Start.X, unten.Ende.X);
        if (!oben.IstSenkrecht && unten.IstSenkrecht)
            return Math.Abs(Math.Max(unten.Start.Y, unten.Ende.Y) - oben.Start.Y) <= Punkt.ViertelJeMeter / 2 // Stütze endet unter der Decke
                && Zwischen(unten.Start.X, oben.Start.X, oben.Ende.X);
        return Bauwerk.Ueberlappt(oben, unten);
    }

    /// <summary>Wo ein Auftrag baut (Meter, links bis rechts).</summary>
    private (double Von, double Bis) Bereich(Bauauftrag a)
    {
        var xs = a.Schritte.Where(s => s.Teil is not null).SelectMany(s => new[] { s.Teil!.Start.XMeter, s.Teil.Ende.XMeter }).ToList();
        if (a.RaumId is { } id && _plan.Finde(id) is { } r) xs.AddRange(new double[] { r.VonM, r.BisM });
        foreach (var s in a.Schritte)
        {
            if (s.LeitungId is { } lid && _leitungen.Finde(lid) is { } l) xs.AddRange(new[] { l.Start.XMeter, l.Ende.XMeter });
            if (s.AufwertenTeilId is { } tid && _bw.Finde(tid) is { } at) xs.AddRange(new[] { at.Start.XMeter, at.Ende.XMeter });
            if ((s.ZwischendeckeRaumId ?? s.OfenRaumId) is { } zid && _plan.Finde(zid) is { } z) xs.AddRange(new double[] { z.VonM, z.BisM });
        }
        return xs.Count == 0 ? (0, 0) : (xs.Min(), xs.Max());
    }

    /// <summary>Sandkasten: alles steht sofort.</summary>
    public bool Sofort { get; set; } = true;

    public IReadOnlyList<Bauauftrag> Auftraege => _auftraege;

    public int NaechsteAuftragId { get; private set; } = 1;

    /// <summary>Naechste ID fuer ein geplantes Teil (negativ, damit sie nie mit echten IDs zusammenfaellt).</summary>
    public int NaechsteGeplanteId { get; private set; } = -1;

    public event Action? Geaendert;

    /// <summary>Alle geplanten, noch nicht gebauten Teile.</summary>
    public IEnumerable<Bauteil> GeplanteTeile => _auftraege.SelectMany(a => a.OffeneTeile);

    // ---------- Auftraege annehmen ----------

    /// <summary>
    /// Ein einzelnes Tragwerksteil. Im Sandkasten wird es sofort gesetzt (Rueckgabe: das echte Teil), sonst eingereiht
    /// (Rueckgabe: das geplante Teil mit negativer ID). null mit Grund, wenn es so nicht geht.
    /// </summary>
    public Bauteil? Teil(BauteilArt art, string materialId, Punkt a, Punkt b, out string? grund, int tiefeMeter = 0)
    {
        if (Sofort) return _verlauf.Setzen(art, materialId, a, b, out grund, tiefeMeter);
        var pruefung = _bw.Pruefe(art, materialId, a, b, tiefeMeter: tiefeMeter);
        grund = pruefung.Grund;
        if (!pruefung.Erlaubt) return null;
        var (start, ende) = Bauwerk.Ordnen(a, b);
        var teil = new Bauteil(NaechsteGeplanteId, art, materialId, start, ende, tiefeMeter);
        if (Kollision(teil) is { } k)
        {
            grund = k;
            return null;
        }
        var schritt = Schritt(teil);
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", Bauteil.ArtName(art)), schritt.PreisEuro, out grund)) return null;
        NaechsteGeplanteId--;
        Einreihen(new Bauauftrag(NaechsteAuftragId++, Bauteil.ArtName(art), new[] { schritt }));
        return teil;
    }

    /// <summary>Ein Raum mit seinem Standard-Tragwerk; der Raum ist sofort als Baustelle belegt. Im Sandkasten sofort fertig.</summary>
    public Raum? Raum(Raumangebot angebot, out string? grund)
    {
        grund = angebot.Grund;
        if (!angebot.Moeglich) return null;
        if (angebot.NeueTeile.Select(t => Kollision(t)).FirstOrDefault(k => k is not null) is { } k)
        {
            grund = k;
            return null;
        }
        if (_kasse.Grund(angebot.GesamtEuro) is { } geld)
        {
            grund = geld;
            return null;
        }
        var raum = _plan.Einrichten(angebot.ArtId, angebot.VonM, angebot.BisM, angebot.Stockwerk, out grund, imBau: true);
        if (raum is null) return null;
        _kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", _plan.Katalog[angebot.ArtId].Name), angebot.GesamtEuro, out _, raum.Id);
        var schritte = angebot.NeueTeile.Select(t => Schritt(t with { Id = NaechsteGeplanteId-- })).ToList();
        var art = _plan.Katalog[angebot.ArtId];
        schritte.Add(new Bauschritt(null, art.AusbauStunden * _plan.Katalog.Zeitfaktor(angebot.Stockwerk), angebot.AusbauEuro));
        var auftrag = new Bauauftrag(NaechsteAuftragId++, T("{0} bei {1}–{2} m", art.Name, raum.VonM, raum.BisM), schritte, raum.Id);
        if (Sofort)
        {
            while (!auftrag.Fertig && SchrittAusfuehren(auftrag, new List<Meldung>())) { }
            Geaendert?.Invoke();
            return _plan.Finde(raum.Id);
        }
        Einreihen(auftrag);
        return raum;
    }

    /// <summary>
    /// Eine Leitung verlegen (Bauplan 0.5, 4.3): Preis = Meter × Satz, gleich bezahlt; 1 Stunde je 4 m mit Hoehenaufschlag.
    /// Im Sandkasten sofort fertig. null mit Grund, wenn es so nicht geht (Platz, Material, Forschung, Geld).
    /// </summary>
    public Leitung? Leitung(string materialId, Punkt a, Punkt b, out string? grund)
    {
        var neu = _leitungen.Pruefen(materialId, a, b, out grund);
        if (neu is null) return null;
        double preis = _leitungen.Preis(neu);
        string name = _leitungen.Regeln[materialId].Name;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", name), preis, out grund)) return null;
        var l = _leitungen.Hinzufuegen(neu);
        if (Sofort)
        {
            _leitungen.Fertigstellen(l.Id);
            return _leitungen.Finde(l.Id);
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("{0} ({1} m)", name, l.LaengeMeter),
            new[] { new Bauschritt(null, Stunden(l), preis, LeitungId: l.Id) }));
        return l;
    }

    /// <summary>
    /// Eine Leitung von a nach b verlegen, notfalls um Ecken (T-177): alle Stuecke in einem Auftrag, zusammen bezahlt.
    /// </summary>
    public IReadOnlyList<Leitung>? LeitungsWeg(string materialId, Punkt a, Punkt b, out string? grund)
    {
        var stuecke = _leitungen.Weg(materialId, a, b, out grund);
        if (stuecke is null) return null;
        double preis = stuecke.Sum(_leitungen.Preis);
        string name = _leitungen.Regeln[materialId].Name;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", name), preis, out grund)) return null;
        if (Sofort)
            return stuecke.Select(_leitungen.Hinzufuegen).Select(l => _leitungen.Fertigstellen(l.Id) ? _leitungen.Finde(l.Id)! : l).ToList();
        // T-185 (Normans Test 0.8): Meter für Meter bauen, vom Netz her – was fertig ist, versorgt schon.
        var neu = Meterweise(stuecke).Select(_leitungen.Hinzufuegen).ToList();
        double meter = neu.Sum(l => l.LaengeMeter);
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("{0} ({1} m)", name, meter),
            neu.Select(l => new Bauschritt(null, Stunden(l), _leitungen.Preis(l), LeitungId: l.Id)).ToArray()));
        return neu;
    }

    /// <summary>
    /// Teilt einen Leitungsweg in Stücke von 1 m, in Bau-Reihenfolge: vom Ende her, das schon an einer fertigen Leitung
    /// derselben Art hängt (sonst vom Anfang des Wegs). So kommt Strom oder Wasser Stück für Stück weiter (T-185).
    /// </summary>
    private IReadOnlyList<Leitung> Meterweise(IReadOnlyList<Leitung> weg)
    {
        var punkte = Wegpunkte(weg);
        var medium = weg[0].Medium;
        bool AmNetz(Punkt p) => _leitungen.Fertige(medium).Any(l => l.Enthaelt(p));
        if (!AmNetz(punkte[0]) && AmNetz(punkte[^1])) punkte.Reverse();
        var stuecke = new List<Leitung>();
        int schritt = Punkt.ViertelJeMeter;
        for (int i = 1; i < punkte.Count; i++)
        {
            var (a, b) = (punkte[i - 1], punkte[i]);
            int lang = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y), dx = Math.Sign(b.X - a.X), dy = Math.Sign(b.Y - a.Y);
            for (int von = 0; von < lang; von += schritt)
            {
                int bis = Math.Min(lang, von + schritt);
                stuecke.Add(Versorgung.Leitung.Gerade(0, medium, weg[0].MaterialId, new Punkt(a.X + dx * von, a.Y + dy * von),
                    new Punkt(a.X + dx * bis, a.Y + dy * bis), fertig: false));
            }
        }
        return stuecke;
    }

    /// <summary>Die Eckpunkte eines Wegs aus aneinanderhängenden geraden Stücken, vom Anfang zum Ende.</summary>
    private static List<Punkt> Wegpunkte(IReadOnlyList<Leitung> weg)
    {
        if (weg.Count == 1) return new List<Punkt> { weg[0].Start, weg[0].Ende };
        var anfang = weg[1].Enthaelt(weg[0].Start) ? weg[0].Ende : weg[0].Start;
        var punkte = new List<Punkt> { anfang };
        foreach (var l in weg) punkte.Add(l.Start == punkte[^1] ? l.Ende : l.Start);
        return punkte;
    }

    /// <summary>Bauzeit einer Leitung: Meter × Stunden je Meter × Hoehenaufschlag.</summary>
    public double Stunden(Leitung l)
    {
        int stockwerk = Math.Max(0, l.Start.Y) / (_plan.Katalog.RaumhoeheM * Punkt.ViertelJeMeter);
        return l.LaengeMeter * _leitungen.Regeln.StundenJeMeter * Raumbau.Hoehenfaktor(stockwerk);
    }

    /// <summary>Preis einer Zwischendecke fuer diesen Raum (Meter Raumbreite × Satz).</summary>
    public double ZwischendeckePreis(Raum r) => r.BreiteM * _leitungen.Regeln.ZwischendeckeJeMeter;

    /// <summary>Eine Zwischendecke in einen fertigen Raum einbauen (Bauplan 0.5, 4.2). Im Sandkasten sofort.</summary>
    public bool Zwischendecke(int raumId, out string? grund)
    {
        grund = null;
        var r = _plan.Finde(raumId);
        if (r is null) return false;
        if (r.ImBau)
            grund = T("Der Raum ist noch Baustelle.");
        else if (r.Zwischendecke || _auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.ZwischendeckeRaumId == raumId)))
            grund = T("Der Raum hat schon eine Zwischendecke.");
        if (grund is not null) return false;
        double preis = ZwischendeckePreis(r);
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", T("Zwischendecke")), preis, out grund, r.Id)) return false;
        if (Sofort)
        {
            _plan.ZwischendeckeSetzen(raumId, true);
            Geaendert?.Invoke();
            return true;
        }
        double stunden = r.BreiteM * _leitungen.Regeln.ZwischendeckeStundenJeMeter * Raumbau.Hoehenfaktor(r.Stockwerk);
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("Zwischendecke bei {0}–{1} m", r.VonM, r.BisM),
            new[] { new Bauschritt(null, stunden, preis, ZwischendeckeRaumId: raumId) }));
        return true;
    }

    /// <summary>Einen Holzofen in einen Raum einbauen (Bauplan 0.5, Abschnitt 7): 80 €, 1 Stunde. Im Sandkasten sofort.</summary>
    public bool Ofen(int raumId, Heizregeln regeln, out string? grund)
    {
        grund = null;
        var r = _plan.Finde(raumId);
        if (r is null) return false;
        if (!regeln.WaermePflicht.Contains(r.ArtId))
            grund = T("Dieser Raum braucht keinen Ofen.");
        else if (r.Ofen || _auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.OfenRaumId == raumId)))
            grund = T("Der Raum hat schon einen Ofen.");
        if (grund is not null) return false;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", T("Holzofen")), regeln.EinbauEuro, out grund, r.Id)) return false;
        if (Sofort)
        {
            _plan.Aendern(r with { Ofen = true });
            Geaendert?.Invoke();
            return true;
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("Holzofen bei {0}–{1} m", r.VonM, r.BisM),
            new[] { new Bauschritt(null, regeln.EinbauStunden * Raumbau.Hoehenfaktor(r.Stockwerk), regeln.EinbauEuro, OfenRaumId: raumId) }));
        return true;
    }

    /// <summary>
    /// Was es kostet, ein stehendes Teil in einem anderen Material neu zu bauen (Upgrade-Werkzeug, Normans Test 0.9, T-195),
    /// und ob die Statik danach hält. Preis = neues Teil minus Erstattung für das alte (wie beim Abbruch: 50 %).
    /// </summary>
    public Aufwertungsangebot Aufwertung(int teilId, string materialId)
    {
        var alt = _bw.Finde(teilId);
        if (alt is null) return new Aufwertungsangebot(null, materialId, 0, 0, 0, 0, T("Hier steht kein fertiges Bauteil."));
        var neu = alt with { MaterialId = materialId };
        double vorher = _bw.Statik.Teile.TryGetValue(teilId, out var v) ? v.Auslastung : 0;
        string? grund = null;
        if (!_bw.Katalog.Gibt(materialId)) grund = T("Unbekanntes Material „{0}“.", materialId);
        else if (alt.MaterialId == materialId)
            grund = T("{0} Nr. {1} ist schon aus {2}.", Bauteil.ArtName(alt.Art), alt.Id, _bw.Katalog[materialId].Name);
        else if (!_bw.Katalog.Erlaubt(alt.Art, materialId))
            grund = _bw.Katalog[materialId].Hinweis ?? T("{0} aus {1} gibt es nicht.", Bauteil.ArtName(alt.Art), _bw.Katalog[materialId].Name);
        else if (_auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.AufwertenTeilId == teilId)))
            grund = T("Für {0} Nr. {1} gibt es schon einen Auftrag.", Bauteil.ArtName(alt.Art), alt.Id);
        if (grund is not null) return new Aufwertungsangebot(alt, materialId, 0, 0, vorher, vorher, grund);

        double preis = Math.Max(0, _bw.Katalog.Berechne(neu).PreisEuro - ErstattungGebaut * _bw.Katalog.Berechne(alt).PreisEuro);
        var statik = _bw.StatikMit(_bw.Bauteile.Select(b => b.Id == teilId ? neu : b).ToList());
        double nachher = statik.Teile.TryGetValue(teilId, out var n) ? n.Auslastung : 0;
        if (!statik.Berechnet) grund = statik.Fehler;
        else if (statik.Teile.Values
                     .Where(t => t.Auslastung > 1 && (!_bw.Statik.Teile.TryGetValue(t.Id, out var a) || a.Auslastung <= 1))
                     .MaxBy(t => t.Auslastung) is { } zuviel && _bw.Finde(zuviel.Id) is { } teil)
            grund = T("Danach wäre {0} Nr. {1} überlastet ({2:0} %). Erst darunter verstärken.", Bauteil.ArtName(teil.Art), teil.Id, zuviel.Auslastung * 100);
        return new Aufwertungsangebot(alt, materialId, preis, Stunden(neu), vorher, nachher, grund);
    }

    /// <summary>Ein Teil aufwerten (T-195): bezahlen und als Auftrag einreihen; im Sandkasten sofort.</summary>
    public bool Aufwerten(Aufwertungsangebot angebot, out string? grund)
    {
        grund = angebot.Grund;
        if (!angebot.Erlaubt || angebot.Teil is not { } alt) return false;
        string titel = T("{0} Nr. {1} → {2}", Bauteil.ArtName(alt.Art), alt.Id, _bw.Katalog[angebot.MaterialId].Name);
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", titel), angebot.PreisEuro, out grund)) return false;
        if (Sofort)
        {
            _bw.MaterialTauschen(alt.Id, angebot.MaterialId);
            Geaendert?.Invoke();
            return true;
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, titel,
            new[] { new Bauschritt(null, angebot.Stunden, angebot.PreisEuro, AufwertenTeilId: alt.Id, AufwertenMaterial: angebot.MaterialId) }));
        return true;
    }

    /// <summary>
    /// Reihenfolge aendern (Norman 09.12.2026, T-46): Auftrag an <paramref name="platz"/> ziehen, Fortschritt bleibt im Auftrag.
    /// Auftraege am selben Platz (Bereiche naeher als 1 m, wie bei <see cref="InArbeit"/>) behalten ihre Reihenfolge,
    /// wenn einer auf dem anderen aufbaut. Reine Bauteil-Auftraege duerfen sich ueberholen, solange keiner auf dem anderen
    /// steht (Normans Test 0.8, T-178: Stütze vor die Decke ziehen, die auf ihr liegt).
    /// </summary>
    public bool Verschieben(int auftragId, int platz, out string? grund)
    {
        grund = null;
        var auftrag = _auftraege.FirstOrDefault(a => a.Id == auftragId);
        if (auftrag is null) return false;
        var neu = _auftraege.Where(a => a != auftrag).ToList();
        neu.Insert(Math.Clamp(platz, 0, neu.Count), auftrag);
        if (neu.SequenceEqual(_auftraege)) return true;
        var (von, bis) = Bereich(auftrag);
        foreach (var anderer in _auftraege.Where(a => a != auftrag))
        {
            var (v, b) = Bereich(anderer);
            bool gemeinsam = !(bis + 1 <= v || von >= b + 1);
            bool vorher = _auftraege.IndexOf(anderer) < _auftraege.IndexOf(auftrag);
            bool nachher = neu.IndexOf(anderer) < neu.IndexOf(auftrag);
            var (zuerst, danach) = nachher ? (anderer, auftrag) : (auftrag, anderer);
            if (gemeinsam && vorher != nachher && Haengt(zuerst, danach))
            {
                grund = T("Geht nicht: „{0}“ braucht „{1}“ – das muss zuerst fertig sein.", zuerst.Titel, danach.Titel);
                return false;
            }
        }
        _auftraege.Clear();
        _auftraege.AddRange(neu);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>
    /// Bricht einen Auftrag ab. Was schon steht, bleibt stehen. Gibt die Erstattung zurueck: nicht Gebautes voll, Gebautes zur Haelfte.
    /// </summary>
    public double Abbrechen(int auftragId)
    {
        var auftrag = _auftraege.FirstOrDefault(a => a.Id == auftragId);
        if (auftrag is null) return 0;
        bool aussen = !_abbruch;
        _abbruch = true;
        _auftraege.Remove(auftrag);
        double zurueck = auftrag.PreisEuro - auftrag.GebautEuro + ErstattungGebaut * auftrag.GebautEuro;
        _kasse.Buchen(Buchungsgruppe.Bau, T("Erstattung {0}", auftrag.Titel), zurueck);
        foreach (var s in auftrag.Schritte.Skip(auftrag.Index))
            if (s.LeitungId is { } lid) _leitungen.Entfernen(lid);
        if (auftrag.RaumId is { } raumId) _plan.Entfernen(raumId);
        _leitungen.Aufraeumen(); // Leitungen, die in der abgebrochenen Baustelle geplant waren (T-162)
        if (aussen) _abbruch = false;
        Geaendert?.Invoke();
        return zurueck;
    }

    /// <summary>Ueberschneidet sich ein neues Teil mit einem geplanten? Dann den Grund.</summary>
    public string? Kollision(Bauteil teil) =>
        GeplanteTeile.FirstOrDefault(g => Bauwerk.Ueberlappt(g, teil)) is { } g
            ? T("Hier ist schon eine Baustelle ({0}).", Bauteil.ArtName(g.Art))
            : null;

    // ---------- Zeit ----------

    public double StundenBisZumNaechstenTermin
    {
        get
        {
            var aktiv = InArbeit;
            double tempo = Tempo();
            // In echten Stunden: bei Tempo unter 1 (Regen, Schnee) dauert ein Schritt länger.
            return aktiv.Count == 0 || tempo <= 0 ? double.PositiveInfinity : aktiv.Min(Noetig) / tempo;
        }
    }

    private static double Noetig(Bauauftrag a) => Math.Max(0, a.Aktuell!.Stunden - a.StundenImSchritt);

    /// <summary>Aufträge, die gerade ruhen müssen (Blindgänger im Keller); setzt die Spielwelt.</summary>
    public Func<Bauauftrag, bool> Ruht { get; set; } = _ => false;

    /// <summary>Liegt der Auftrag unter der Erde (Kellerraum oder Bauteil unter der Bodenlinie)?</summary>
    public bool ImKeller(Bauauftrag a) =>
        (a.RaumId is int id && _plan.Finde(id) is { Stockwerk: < 0 }) || a.Aktuell?.Teil is { } t && Math.Min(t.Start.Y, t.Ende.Y) < 0;

    /// <summary>Arbeitet der Auftrag gerade an einem Bauteil über der Erde (bei Sturm ruht das, Paket Wetter Teil E)?</summary>
    public bool AmTragwerkDraussen(Bauauftrag a) => a.Aktuell?.Teil is { } t && Math.Min(t.Start.Y, t.Ende.Y) >= 0;

    /// <summary>Bautempo aus Mini-Techs (R17-1), 1 = normal; setzt die Spielwelt.</summary>
    public Func<double> Tempo { get; set; } = () => 1;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        double rest = stunden * Tempo();
        while (_auftraege.Count > 0 && rest > Genauigkeit)
        {
            var aktiv = InArbeit;
            if (aktiv.Count == 0) break; // alles ruht (Blindgänger im Keller)
            double noetig = aktiv.Min(Noetig);
            // Fehlt nur noch ein Rundungsrest, gilt der Schritt als fertig (sonst kleben Uhr und Baufirma an winzigen Schritten).
            double schritt = noetig - rest <= Genauigkeit ? noetig : rest;
            foreach (var a in aktiv) a.StundenImSchritt += schritt;
            rest -= schritt;
            bool etwas = false;
            foreach (var a in aktiv.Where(a => Noetig(a) <= Genauigkeit))
            {
                etwas = true;
                if (!SchrittAusfuehren(a, meldungen)) _auftraege.Remove(a);
                else if (a.Fertig) Fertig(a, meldungen);
            }
            if (etwas) Geaendert?.Invoke();
        }
        // Schritte ohne Dauer (sollte es nicht geben) gleich erledigen.
        while (_auftraege.Count > 0 && _auftraege[0].Aktuell is { Stunden: <= Genauigkeit })
        {
            var a = _auftraege[0];
            if (!SchrittAusfuehren(a, meldungen)) _auftraege.Remove(a);
            else if (a.Fertig) Fertig(a, meldungen);
        }
    }

    /// <summary>Alle Auftraege vergessen (neues Spiel). Die Baustellen-Raeume leert der Raumplan selbst.</summary>
    public void Leeren(int naechsteAuftragId = 1, int naechsteGeplanteId = -1)
    {
        _auftraege.Clear();
        Trupps = 1;
        NaechsteAuftragId = naechsteAuftragId;
        NaechsteGeplanteId = naechsteGeplanteId;
        Geaendert?.Invoke();
    }

    /// <summary>Setzt einen gespeicherten Auftrag wieder ein (Laden).</summary>
    public void Einsetzen(Bauauftrag auftrag, int index, double stundenImSchritt)
    {
        auftrag.Index = Math.Clamp(index, 0, auftrag.Schritte.Count);
        auftrag.StundenImSchritt = Math.Max(0, stundenImSchritt);
        if (!auftrag.Fertig) _auftraege.Add(auftrag);
        NaechsteAuftragId = Math.Max(NaechsteAuftragId, auftrag.Id + 1);
        foreach (var t in auftrag.OffeneTeile) NaechsteGeplanteId = Math.Min(NaechsteGeplanteId, t.Id - 1);
        Geaendert?.Invoke();
    }

    /// <summary>Bauzeit eines Teils: nach Material, mit Aushaerten und Hoehenaufschlag.</summary>
    public double Stunden(Bauteil teil)
    {
        var k = _bw.Katalog.Berechne(teil);
        int stockwerk = Math.Min(teil.Start.Y, teil.Ende.Y) / (_plan.Katalog.RaumhoeheM * Punkt.ViertelJeMeter);
        return (k.BauzeitStunden + k.AushaertenTage * 24) * Raumbau.Hoehenfaktor(stockwerk);
    }

    private Bauschritt Schritt(Bauteil teil) => new(teil, Stunden(teil), _bw.Katalog.Berechne(teil).PreisEuro);

    private void Einreihen(Bauauftrag auftrag)
    {
        _auftraege.Add(auftrag);
        Geaendert?.Invoke();
    }

    /// <summary>Fuehrt den aktuellen Schritt aus; false = ging nicht mehr (Auftrag wird abgebrochen, Meldung).</summary>
    private bool SchrittAusfuehren(Bauauftrag a, List<Meldung> meldungen)
    {
        var schritt = a.Aktuell!;
        if (schritt.Teil is { } t)
        {
            var neu = Sofort
                ? _verlauf.Setzen(t.Art, t.MaterialId, t.Start, t.Ende, out var grund, t.TiefeMeter)
                : _bw.Hinzufuegen(t.Art, t.MaterialId, t.Start, t.Ende, out grund, t.TiefeMeter);
            if (neu is null)
            {
                if (a.RaumId is { } raumId) _plan.Entfernen(raumId);
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: {1}", a.Titel, grund ?? ""),
                    t.Start.XMeter, t.Start.YMeter));
                return false;
            }
        }
        else if (schritt.LeitungId is { } lid)
        {
            // T-185: Fehlt nur ein Stück einer mehrteiligen Leitung (Decke eingestürzt), baut die Firma den Rest weiter.
            // Geld gibt es dafür nicht zurück – ein Einsturz ist Fehlplanung (Norman 16.12.2026); erstattet wird nur
            // beim aktiven Abbruch.
            if (!_leitungen.Fertigstellen(lid) && a.Schritte.Count(s => s.LeitungId is not null) <= 1)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Das Bauteil für die Leitung gibt es nicht mehr.", a.Titel)));
                return false;
            }
        }
        else if (schritt.ZwischendeckeRaumId is { } zid)
        {
            if (_plan.Finde(zid) is null)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Den Raum gibt es nicht mehr.", a.Titel)));
                return false;
            }
            _plan.ZwischendeckeSetzen(zid, true);
        }
        else if (schritt.AufwertenTeilId is { } aid)
        {
            if (!_bw.MaterialTauschen(aid, schritt.AufwertenMaterial ?? ""))
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Das Bauteil gibt es nicht mehr.", a.Titel)));
                return false;
            }
        }
        else if (schritt.OfenRaumId is { } oid)
        {
            if (_plan.Finde(oid) is not { } raum)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Den Raum gibt es nicht mehr.", a.Titel)));
                return false;
            }
            _plan.Aendern(raum with { Ofen = true });
        }
        else if (a.RaumId is { } raumId) _plan.Fertigstellen(raumId);
        a.Index++;
        a.StundenImSchritt = 0;
        return true;
    }

    private void Fertig(Bauauftrag a, List<Meldung> meldungen)
    {
        _auftraege.Remove(a);
        var leitungen = a.Schritte.Where(s => s.LeitungId is not null).Select(s => s.LeitungId!.Value).ToList();
        if (leitungen.Count > 1) _leitungen.Zusammenfassen(leitungen); // die Meterstücke wieder zu geraden Leitungen
        var r = a.RaumId is { } id ? _plan.Finde(id) : null;
        meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Fertig gebaut: {0}.", a.Titel),
            r is null ? null : (r.VonM + r.BisM) / 2.0, r is null ? null : r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
    }
}
