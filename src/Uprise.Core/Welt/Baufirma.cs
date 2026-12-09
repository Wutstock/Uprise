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

    /// <param name="kasse">Bezahlt wird beim Auftrag (Bauplan 0.4, Abschnitt 8); im Sandkasten ist die Kasse unbegrenzt.</param>
    public Baufirma(Bauwerk bauwerk, Raumplan plan, Verlauf verlauf, Kasse kasse)
    {
        _bw = bauwerk;
        _plan = plan;
        _verlauf = verlauf;
        _kasse = kasse;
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
                var (von, bis) = Bereich(_auftraege[i]);
                bool frei = _auftraege.Take(i).All(f => Bereich(f) is var (v, b) && (bis + 1 <= v || von >= b + 1));
                if (i == 0 || frei) aktiv.Add(_auftraege[i]);
                else break;
            }
            return aktiv;
        }
    }

    /// <summary>Wo ein Auftrag baut (Meter, links bis rechts).</summary>
    private (double Von, double Bis) Bereich(Bauauftrag a)
    {
        var xs = a.Schritte.Where(s => s.Teil is not null).SelectMany(s => new[] { s.Teil!.Start.XMeter, s.Teil.Ende.XMeter }).ToList();
        if (a.RaumId is { } id && _plan.Finde(id) is { } r) xs.AddRange(new double[] { r.VonM, r.BisM });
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
        schritte.Add(new Bauschritt(null, art.AusbauStunden * Raumbau.Hoehenfaktor(angebot.Stockwerk), angebot.AusbauEuro));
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
    /// Reihenfolge aendern (Norman 09.12.2026, T-46): Auftrag an <paramref name="platz"/> ziehen, Fortschritt bleibt im Auftrag.
    /// Auftraege am selben Platz (Bereiche naeher als 1 m, wie bei <see cref="InArbeit"/>) bauen aufeinander auf und
    /// behalten ihre Reihenfolge.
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
            if (gemeinsam && vorher != neu.IndexOf(anderer) < neu.IndexOf(auftrag))
            {
                grund = T("Geht nicht: „{0}“ baut an derselben Stelle wie „{1}“. Was darunter oder daneben steht, muss zuerst fertig sein.",
                    auftrag.Titel, anderer.Titel);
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
        _auftraege.Remove(auftrag);
        if (auftrag.RaumId is { } raumId) _plan.Entfernen(raumId);
        double zurueck = auftrag.PreisEuro - auftrag.GebautEuro + ErstattungGebaut * auftrag.GebautEuro;
        _kasse.Buchen(Buchungsgruppe.Bau, T("Erstattung {0}", auftrag.Titel), zurueck);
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
            return aktiv.Count == 0 ? double.PositiveInfinity : aktiv.Min(Noetig);
        }
    }

    private static double Noetig(Bauauftrag a) => Math.Max(0, a.Aktuell!.Stunden - a.StundenImSchritt);

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        double rest = stunden;
        while (_auftraege.Count > 0 && rest > Genauigkeit)
        {
            var aktiv = InArbeit;
            double schritt = Math.Min(rest, aktiv.Min(Noetig));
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
        else if (a.RaumId is { } raumId) _plan.Fertigstellen(raumId);
        a.Index++;
        a.StundenImSchritt = 0;
        return true;
    }

    private void Fertig(Bauauftrag a, List<Meldung> meldungen)
    {
        _auftraege.Remove(a);
        var r = a.RaumId is { } id ? _plan.Finde(id) : null;
        meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Fertig gebaut: {0}.", a.Titel),
            r is null ? null : (r.VonM + r.BisM) / 2.0, r is null ? null : r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
    }
}
