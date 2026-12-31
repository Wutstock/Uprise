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
public sealed partial class Baufirma : ISpielsystem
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
        Bauzeit = new Bauzeit(plan.Katalog);
        _leitungen.Zerstoert += LeitungenErstatten;
    }

    /// <summary>Wie lange Aufträge dauern (Höhe, Keller, Baukran).</summary>
    public Bauzeit Bauzeit { get; }

    /// <summary>Läuft gerade ein Abbruch? Dann gibt es für Leitungen, die damit ihren Halt verlieren, das Geld zurück.</summary>
    private bool _abbruch;

    /// <summary>Wie viele Bautrupps arbeiten (1 oder 2; der zweite kostet am Tag, Zahlenpaket N3).</summary>
    public int Trupps { get; private set; } = 1;

    public const int HoechstensTrupps = 2;

    public void TruppsSetzen(int anzahl)
    {
        Trupps = Math.Clamp(anzahl, 1, HoechstensTrupps);
        Geaendert?.Invoke();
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
        schritte.Add(new Bauschritt(null, art.AusbauStunden * Bauzeit.Raumfaktor(angebot.Stockwerk), angebot.AusbauEuro));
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
}
