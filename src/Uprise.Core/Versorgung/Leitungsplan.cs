using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Alle verlegten und geplanten Leitungen (Bauplan 0.5, Abschnitt 4.3). Prueft neue Leitungen (Material, Forschung, Platz),
/// stellt sie fertig, reisst sie ab (30 % zurueck) und raeumt Leitungen weg, deren Bauteil abgerissen wurde oder eingestuerzt ist.
/// Bezahlt wird ueber die Baufirma (PruefFall 48).
/// </summary>
public sealed class Leitungsplan
{
    private readonly List<Leitung> _leitungen = new();

    public Leitungsplan(Leitungsregeln regeln, Leitungsplatz platz)
    {
        Regeln = regeln;
        Platz = platz;
    }

    public Leitungsregeln Regeln { get; }

    public Leitungsplatz Platz { get; }

    /// <summary>Ist die Forschung fuer dieses Material da? (Setzt die Spielwelt; ohne Angabe: ja.)</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    public IReadOnlyList<Leitung> Alle => _leitungen;

    public int NaechsteId { get; private set; } = 1;

    public event Action? Geaendert;

    /// <summary>Leitungen, die mit ihrem Bauteil verschwunden sind (Abriss oder Einsturz), fuer eine Meldung.</summary>
    public event Action<IReadOnlyList<Leitung>>? Zerstoert;

    public IEnumerable<Leitung> Fertige(Medium medium) => _leitungen.Where(l => l.Fertig && l.Medium == medium);

    public Leitung? Finde(int id) => _leitungen.FirstOrDefault(l => l.Id == id);

    /// <summary>Die Leitung, die dem Punkt (Meter) am naechsten liegt, hoechstens <paramref name="abstand"/> entfernt.</summary>
    public Leitung? Am(double xM, double yM, double abstand)
    {
        Leitung? beste = null;
        double best = abstand;
        foreach (var l in _leitungen)
        {
            double ax = l.Start.XMeter, ay = l.Start.YMeter, ex = l.Ende.XMeter, ey = l.Ende.YMeter;
            double px = Math.Clamp(xM, ax, ex), py = Math.Clamp(yM, ay, ey);
            double d = Math.Sqrt((xM - px) * (xM - px) + (yM - py) * (yM - py));
            if (d <= best)
            {
                best = d;
                beste = l;
            }
        }
        return beste;
    }

    /// <summary>Preis einer Leitung: Meter × Satz (PruefFall 48).</summary>
    public double Preis(Leitung l) => l.LaengeMeter * Regeln[l.MaterialId].PreisJeMeter;

    /// <summary>
    /// Prueft eine neue Leitung von a nach b. Rueckgabe: die Leitung (noch ohne ID, nicht fertig) oder null mit Grund.
    /// </summary>
    public Leitung? Pruefen(string materialId, Punkt a, Punkt b, out string? grund)
    {
        grund = null;
        if (Regeln.Materialien.FirstOrDefault(m => m.Id == materialId) is not { } m)
        {
            grund = T("Leitungsmaterial „{0}“ gibt es nicht.", materialId);
            return null;
        }
        if (!m.Kaufbar)
        {
            grund = T("{0} gibt es nicht mehr zu kaufen.", m.Name);
            return null;
        }
        if (m.Forschung is { } f && !Erforscht(f))
        {
            grund = T("{0} ist noch nicht erforscht.", m.Name);
            return null;
        }
        if (a == b)
        {
            grund = T("Die Leitung ist zu kurz.");
            return null;
        }
        if (a.X != b.X && a.Y != b.Y)
        {
            grund = T("Leitungen laufen nur waagrecht oder senkrecht.");
            return null;
        }
        var neu = Leitung.Gerade(0, m.Medium, materialId, a, b, fertig: false);
        grund = Platz.Grund(neu, _leitungen);
        return grund is null ? neu : null;
    }

    /// <summary>Nimmt eine gepruefte Leitung auf und gibt ihr eine ID.</summary>
    public Leitung Hinzufuegen(Leitung l)
    {
        var neu = l with { Id = NaechsteId++ };
        _leitungen.Add(neu);
        Geaendert?.Invoke();
        return neu;
    }

    /// <summary>Setzt eine Leitung mit ihrer ID wieder ein (Laden, Startmotel), ohne Pruefung.</summary>
    public void Einsetzen(Leitung l)
    {
        _leitungen.RemoveAll(x => x.Id == l.Id);
        _leitungen.Add(l);
        NaechsteId = Math.Max(NaechsteId, l.Id + 1);
        Geaendert?.Invoke();
    }

    /// <summary>Die Baufirma ist fertig: Die Leitung zaehlt ab jetzt. false = gibt es nicht mehr.</summary>
    public bool Fertigstellen(int id)
    {
        int i = _leitungen.FindIndex(l => l.Id == id);
        if (i < 0) return false;
        _leitungen[i] = _leitungen[i] with { Fertig = true };
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Entfernt eine Leitung ohne Erstattung (abgebrochene Baustelle).</summary>
    public bool Entfernen(int id)
    {
        if (_leitungen.RemoveAll(l => l.Id == id) == 0) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Reisst eine fertige Leitung ab. Gibt die Erstattung zurueck (30 %), -1 = gibt es nicht oder ist noch Baustelle.</summary>
    public double Abreissen(int id)
    {
        var l = Finde(id);
        if (l is null || !l.Fertig) return -1;
        _leitungen.Remove(l);
        Geaendert?.Invoke();
        return Preis(l) * Regeln.AbrissErstattung;
    }

    /// <summary>Die Leitungen, die durch dieses Bauteil laufen (fuer die Abriss-Rueckfrage, Bauplan 4.3).</summary>
    public IReadOnlyList<Leitung> Im(Bauteil teil)
    {
        var karte = Platz.Karte();
        return _leitungen.Where(l => Platz.TraegerVon(l, karte).Contains(teil.Id)).ToList();
    }

    /// <summary>
    /// Entfernt Leitungen, die nicht mehr ganz in einem Bauteil liegen (Abriss, Einsturz, Raum ohne Zwischendecke).
    /// Meldet sie ueber <see cref="Zerstoert"/>.
    /// </summary>
    public IReadOnlyList<Leitung> Aufraeumen()
    {
        if (_leitungen.Count == 0) return Array.Empty<Leitung>();
        var karte = Platz.Karte();
        var weg = _leitungen.Where(l => !Platz.Liegt(l, karte)).ToList();
        if (weg.Count == 0) return weg;
        _leitungen.RemoveAll(weg.Contains);
        Geaendert?.Invoke();
        Zerstoert?.Invoke(weg);
        return weg;
    }

    public void Leeren(int naechsteId = 1)
    {
        _leitungen.Clear();
        NaechsteId = naechsteId;
        Geaendert?.Invoke();
    }
}
